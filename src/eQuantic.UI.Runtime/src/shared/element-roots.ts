/**
 * The element trees a PAGE keeps, and the pass a render runs them in (docs/ELEMENT-TREE-PLAN.md 3.7,
 * the browser's line): every component a page composes is built through the transpiled engine's
 * `BuildOwner`, which keeps a stateful instance at its position across renders, and a nested
 * `setState` marks that position and nothing else.
 *
 * ONE OWNER PER ROOT the page's render lowers, not one for the page. The roots are found while the
 * render walks a Core tree (`HtmlElement`s, which the engine does not hold), so they are not known
 * before the walk: each `lowerVisualNode` inside a pass takes the next slot, as the store this replaces kept one identity space per root. E3c's shell moves
 * the owner above the page, where one owner per document belongs.
 *
 * Each owner of a page answers its `BuildRequested` to the page, which renders again lowering the
 * tree it built last (`takeReuse`), so the owners build only what was marked.
 *
 * A LEAF as far as values go: the component base imports this, and the engine reaches the runtime's
 * export barrel, which reaches every component class, which extends that base. The lowering makes
 * the owners, through the one factory beside the engine's seam (`element-engine.ts`), and hands them
 * in here.
 */

import type { BuildOwner } from './components/BuildOwner';
import type { Element as Position } from './components/Element';
import type { HtmlNode } from '../core/types';
import type { VisualNodeValue } from './nodes';
import { askReveals } from '../dom/reveal-commit';
import { commitShortcuts, type ShortcutDeclarer } from '../dom/shortcuts';
import { aboutToWrite } from './before-write';
import { setPassInvalidator } from './pass-invalidator';
import { settleAfterWrite } from './settle-after-write';

/** What a page asked of its next render: nothing, only what its owners marked, or a build of itself. */
type Wanted = 'nothing' | 'marked' | 'own' | 'build';

export class ElementRoots {
  /** The owner of each root slot, by the order this page's render reaches them. */
  private readonly slots: (BuildOwner | undefined)[] = [];
  private slotCount = 0;
  private wanted: Wanted = 'nothing';
  private reuse = false;
  /** Whether the next render builds every position (`takeRebuildAll`). */
  private all = true;
  /** What the page's own build returned last, which a render its owners asked for lowers again. */
  private lastBuilt: { readonly tree: unknown } | null = null;
  /** The positions the next render lowers again with what stands above them, though nothing there built. */
  private asked: Position[] = [];
  /** Whether the page's own build read the app's mode, which it does with no position to be registered (#2613). */
  private pageReadsAppMode = false;

  /**
   * @param onBuildRequested How the page hears that one of its owners has a marked position: the
   *   page's render scheduler. Null for an island rendered outside a page, which nothing renders
   *   again but its own parent, as before.
   */
  constructor(private readonly onBuildRequested: (() => void) | null) {}

  /** Starts a pass: the slots restart, so the bridge N of a render maps to the same owner every render. */
  beginPass(): void {
    this.slotCount = 0;
  }

  /** The owner that builds the next root of this pass, made on first use. */
  nextRoot(create: () => BuildOwner): BuildOwner {
    return (this.slots[this.slotCount++] ??= this.made(create));
  }

  /**
   * Ends the pass. A root the render did not reach left the page, so its owner is taken down first,
   * then each root it reached ends its frame in slot order: what leaves an owner unmounts before what
   * arrives in it mounts (`BuildOwner.EndFrame`), and a tree that left whole has unmounted before any
   * of them. Across two roots that both changed, the earlier root's arrivals mount before the later
   * root's departures unmount: the engine orders one tree, and the browser does not reorder it.
   */
  endPass(): void {
    for (let slot = this.slots.length - 1; slot >= this.slotCount; slot--) this.slots[slot]?.unmountAll();
    this.slots.length = Math.min(this.slots.length, this.slotCount);
    for (const owner of this.slots) owner?.endFrame();
    // Lowered by this render, alone or with everything else.
    this.asked = [];
  }

  /** Takes every tree down: each component still in one hears, once, that it left. A page leaving. */
  unmountAll(): void {
    for (const owner of this.slots) owner?.unmountAll();
    this.slots.length = 0;
    this.asked = [];
    this.lastBuilt = null;
    this.wanted = 'nothing';
  }

  /** An owner marked a position: the page renders again, lowering what it built last. */
  requestBuild(): void {
    if (this.wanted === 'nothing') this.wanted = 'marked';
    this.onBuildRequested?.();
  }

  /**
   * A position that draws between renders cannot draw this time without the nodes above it: the page renders again,
   * building nothing, and lowers what stands above the position with it. False when no page renders this tree again.
   */
  lowerFromAbove(position: Position): boolean {
    if (!this.onBuildRequested) return false;
    this.asked.push(position);
    this.requestBuild();
    return true;
  }

  /**
   * Whether `position`, or one it stands in, asked for a render that has not come. What was lowered for it since is on
   * no page: the document still shows the drawing before, and the render asked for writes over that one.
   */
  awaitsRender(position: Position): boolean {
    for (let at: Position | null = position; at; at = at.parent)
      if (this.asked.includes(at)) return true;
    return false;
  }

  /** The positions that asked since the last render and are still in the tree. */
  get askedFromAbove(): readonly Position[] {
    return this.asked.filter((position) => position.isActive);
  }

  /**
   * The page's own state changed: the page builds, and of what it holds, each component it made anew or whose position is
   * marked. One it hands back as it was is not built again, as the engine has it on every target.
   */
  requestOwnBuild(): void {
    if (this.wanted !== 'build') this.wanted = 'own';
  }

  /** Something other than an owner asked for the render (the page's own state, a theme, a face). */
  requestPageBuild(): void {
    this.wanted = 'build';
  }

  /**
   * Called when the render the page scheduled is about to run: whether only its owners asked, so the
   * render may lower the tree the page built last instead of building the page again. Read once,
   * by `takeReuse`, in the render that follows.
   */
  beginScheduledRender(): void {
    this.reuse = this.wanted === 'marked' && this.lastBuilt !== null;
    this.all = this.wanted === 'build' || this.lastBuilt === null;
    this.wanted = 'nothing';
  }

  /** Whether the render about to run lowers the page's last tree again, without taking the answer. */
  get willReuse(): boolean {
    return this.reuse;
  }

  /** How many roots the page's last render lowered: a render lowered by what its owners built answers
   *  a page of one root alone, since a bridge's root is found only by walking the page (#1455). */
  get rootCount(): number {
    return this.slots.length;
  }

  /** Whether this render builds every position, whatever built it or not. A render nothing scheduled does. */
  takeRebuildAll(): boolean {
    const all = this.all;
    this.all = true;
    return all;
  }

  /** Whether this render lowers the page's last tree again. Any render not scheduled builds the page. */
  takeReuse(): boolean {
    const reuse = this.reuse;
    this.reuse = false;
    return reuse;
  }

  /** The page is about to build: what its last build read is forgotten. */
  beginPageBuild(): void {
    this.pageReadsAppMode = false;
  }

  /** The page's own build read the app's mode. */
  notePageReadsAppMode(): void {
    this.pageReadsAppMode = true;
  }

  /**
   * The app's mode changed. A page that read it itself builds. Where it did not, the owners mark the positions that
   * did, which asks for a render of those alone, and of nothing where none did.
   */
  appModeChanged(): void {
    if (this.pageReadsAppMode) {
      this.requestPageBuild();
      this.onBuildRequested?.();
      return;
    }
    for (const owner of this.slots) owner?.markAppModeReaders();
  }

  /** The tree the page built last, for a render its owners asked for. */
  get last(): unknown {
    return this.lastBuilt?.tree;
  }

  /** What the page's build returned, kept for the next render its owners ask for (null: nothing to keep). */
  remember(tree: unknown): void {
    this.lastBuilt = tree === undefined ? null : { tree };
  }

  private made(create: () => BuildOwner): BuildOwner {
    const owner = create();
    owner.buildRequested = () => this.requestBuild();
    owner.revealAsked = () => askReveals(owner);
    return owner;
  }
}

// ---- ambient pass ---------------------------------------------------------------------------------

export interface ActivePass {
  readonly roots: ElementRoots;
  readonly invalidator: (() => void) | null;
  /** Whether every position builds (the page built itself), or only the marked ones. */
  readonly rebuildAll: boolean;
  depth: number;
}

let activePass: ActivePass | null = null;

/**
 * Opens a pass owned by `roots` (a page's, or an island's outside a page), or JOINS the pass already
 * in flight: the outermost owner's roots, invalidator and mode stay in charge, so bridges and
 * components rendering inside a page all build into the page's trees. Pair with `exitPass` in a
 * try/finally.
 */
export function enterPass(
  roots: ElementRoots,
  invalidator: (() => void) | null,
  rebuildAll: boolean,
): void {
  if (activePass) {
    activePass.depth++;
    return;
  }
  roots.beginPass();
  activePass = { roots, invalidator, rebuildAll, depth: 1 };
  setPassInvalidator(invalidator);
}

export function exitPass(shortcutsDeclaredBy?: ShortcutDeclarer): void {
  if (!activePass) return;
  activePass.depth--;
  if (activePass.depth > 0) return;
  activePass.roots.endPass();
  aboutToWrite();
  // Spec S8: the pass's Shortcut declarations become the live set — bindings whose subtree was not
  // re-lowered drop out, which is how unmounting unsubscribes. A pass that lowered some components
  // alone replaces only the bindings they declared (#1455).
  commitShortcuts(shortcutsDeclaredBy);
  // What the pass's nodes are owed once the page writes it.
  settleAfterWrite('render');
  activePass = null;
  setPassInvalidator(null);
}

/** The pass in flight, if any: the lowering builds each root it lowers through the pass's owners. */
export function getActivePass(): ActivePass | null {
  return activePass;
}

/**
 * How a page lowers a vocabulary node its build returned AS ITS ROOT: through `lowerVisualNode`, so
 * a component there is held at the root of an owner like any other, and keeps its state across the
 * render its own `setState` asks for. Registered by the lowering rather than imported from it, for
 * the reason the failure renderer is (`component-boundary.ts`): the lowering reaches the engine,
 * which reaches the component base this module is imported by.
 */
type RootLowering = (node: VisualNodeValue) => HtmlNode;
let rootLowering: RootLowering | null = null;

export function setRootLowering(lowering: RootLowering): void {
  rootLowering = lowering;
}

export function lowerRoot(node: VisualNodeValue): HtmlNode {
  if (!rootLowering) throw new Error('A page lowered a vocabulary node before the lowering loaded.');
  return rootLowering(node);
}

/** One component lowered again: the root the page drew, and the one that takes its place. */
export interface SubtreePatch {
  readonly drawn: HtmlNode;
  readonly next: HtmlNode | null;
}

/** A render answered by what the page's owners built (#1455): what to patch, and which of the
 *  components lowered again declared a shortcut, if one did. */
export interface Relowered {
  readonly patches: readonly SubtreePatch[];
  readonly declaredBy: ShortcutDeclarer;
}

/**
 * How a page answers a render its owners asked for by what they built (`relowerBuilt`), registered by
 * the lowering for the reason `setRootLowering` is. Null: the page lowers whole.
 */
type RootRelowering = (node: VisualNodeValue) => Relowered | null;
let rootRelowering: RootRelowering | null = null;

export function setRootRelowering(relowering: RootRelowering): void {
  rootRelowering = relowering;
}

export function relowerRoot(node: VisualNodeValue): Relowered | null {
  return rootRelowering ? rootRelowering(node) : null;
}
