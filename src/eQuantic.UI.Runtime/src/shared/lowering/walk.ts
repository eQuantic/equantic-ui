/**
 * The walk: what belongs to the walk and to no node kind. `lowerVisualNode` and `relowerBuilt` are its two doors,
 * `lowerNode` the funnel every node passes through (`decorate`, the lowered records, the naming walk's settle), and
 * `walkState` the ambient state a parent sets around its children. It imports no family: the strategy of a kind is
 * found through the registry.
 */

import { adoptServerStateFor, carriesServerData, componentIdentity, nextTree, runLoweringWalk } from '../../core/component';
import { componentName } from '../../core/component-identity';
import { assertNever } from '../../utils/assert-never';
import { Dictionary, plainBag } from '../../utils/dictionary';
import type { HtmlNode, RenderContext } from '../../core/types';
import { describeComponentFailure, reportComponentFailure, setFailureRenderer } from '../component-boundary';
import { forgetShortcutsSince, shortcutMark } from '../../dom/shortcuts';
import { getActivePass, setRootLowering, setRootRelowering, type ElementRoots, type Relowered, type SubtreePatch } from '../element-roots';
import { ElementFrame } from '../element-frame';
import type { BuildOwner } from '../components/BuildOwner';
import type { GlobalKey } from '../components/GlobalKey';
import { KEY_MARKER, wordOf } from '../key-marks';
import type { Element as Position } from '../components/Element';
import { liveOwner as makeLiveOwner, structuralOwner as makeStructuralOwner } from '../element-engine';
import { adaptiveWindowWidth, documentHoldsEveryArm } from '../adaptive-window';
import type { VisualNode } from '../vocabulary';
import { ambientLoweringContext, faceNames, getPhotonTheme, photonComponentContext, sameFaces, sectionInEffect, setSection, spaceScaleOf, type Section } from '../photon-context';
import { sameColors } from '../theme-colors';
import { beginParts, controlsLeft, inPartsWalk, leaveAgain, leftOpen, otherLowered } from '../naming-parts';
import { passInvalidator, setPassInvalidator } from '../pass-invalidator';
import { adaptiveGateOpen, hashDeclaration } from '../style-atomizer';
import { bookmarkRoom } from '../bookmark-target';
import type { VisualNodeValue } from '../nodes';
import { collectBuilds, declarerAmong, doesNotStand, lowerRecorded, lowerWithin, openRecord, patchableAt, recordOf, replay, standing, writeByRule, type LoweredRecord } from '../lowered-records';
import { strategyOf, type LoweringContext } from './registry';
import { holdsServerData, takeServerData } from './server-data';
import { givenItsWidth, handingItsWidth, isGivenItsWidth } from './given-width';
import { inSlot, leaveInSlotAgain, leftInSlot, lowerSlotted, outgrows, standsInSlot, type DrawnInSlot } from './slot';

/**
 * The contained failure as DOM — for the seams that own a whole tree rather than a node inside one:
 * a PAGE whose own build throws has no parent to contain it, and without this the mount throws and
 * the root is never written, which is the white screen itself.
 */
export function renderContainedFailure(componentName: string, error: unknown): HtmlNode {
  reportComponentFailure(componentName, error);
  const theme = getPhotonTheme();
  return lowerVisualNode(describeComponentFailure(componentName, error, theme), {
    textPrimary: theme.textPrimary,
  });
}

/**
 * The context a component builds with: the one the lowering was handed, or the ambient one when it was
 * handed none. A component with or without state builds here, and the stateless one used to render
 * itself with the ambient context, so a lowering called with a bare context still builds it as before.
 */
function componentContextOf(context: LoweringContext): unknown {
  return context.componentContext ?? photonComponentContext();
}

/**
 * The frame the lowering reads positions from. Every lowering of a vocabulary tree builds one
 * (`lowerVisualNode`), so a node that reaches here without one was handed to the lowering some other
 * way, and nothing can say what it built.
 */
export function frameOf(context: LoweringContext): ElementFrame {
  const frame = context.frame;
  if (!frame) throw new Error('A component was lowered outside a frame of the tree that built it.');
  return frame;
}

/**
 * Shows `layer` in the deferred slot of `holder`'s position, so the owner builds what it holds now
 * (C# `ElementFrame.Show`). The web shows a layer whenever it lowers one: a layer kept mounted while
 * closed, for its motion, is shown too.
 */
export function showLayer(holder: VisualNodeValue, layer: VisualNodeValue, context: LoweringContext): VisualNodeValue {
  return (frameOf(context).show(holder, layer as unknown as VisualNode) as unknown as VisualNodeValue);
}

/**
 * How many components may stand inside one another before the walk is taken for one that never
 * ends: the C# boundary's bound (`ComponentBoundary.MaxDepth`), read from the element tree's depth as
 * it is there. A cycle is infinite, so it exceeds any bound, and sixty-four is several times the
 * deepest thing anybody composes.
 */
const MAX_COMPONENT_DEPTH = 64;

/** The path the first tree of a render starts at (C# twin: `LoweringPath.Root`). */
const FIRST_TREE = 'r0';

/**
 * The tree each owner builds, as the walk in flight counted it (`r0`, `r1`, …, `nextTree`): the order
 * the render lowers its trees in, which is the order the server draws them in too.
 */
const treeOfOwner = new WeakMap<BuildOwner, string>();

/**
 * The key the server names a component's data by (the C# `ElementFrame.KeyOf`): the tree it stands
 * in, its type, and the slots from that tree's root down to its position (`Element.slotsBelow`). Null
 * for an owner no lowering counted, which builds nothing the server drew.
 */
function serverDataKey(component: object, owner: BuildOwner): string | null {
  const tree = treeOfOwner.get(owner);
  const position = owner.building;
  if (tree === undefined || position === null) return null;
  return `${tree}/${componentIdentity(component)}@${position.slotsBelow(0)}`;
}

/**
 * Hands a component about to build what the server loaded for it. In a tree the page keeps, the element
 * it stands at decides whose data that is (`server-data.ts`); a tree laid out once never changes, so
 * there the place alone does.
 */
function adoptServerData(component: object, owner: BuildOwner): void {
  const element = owner.building;
  if (element === null || !(carriesServerData() || holdsServerData(element))) return;
  const name = serverDataKey(component, owner);
  if (name === null) return;
  if (owner.live) takeServerData(component, element, name, owner);
  else adoptServerStateFor(component, name);
}

/**
 * How a component builds in the browser: the callback every owner the lowering makes is handed (the
 * C# `ComponentBoundary.BuildAtDepth` twin, with the browser's server data in front of it).
 *
 * THE SERVER'S DATA FIRST: what the server loaded for the component arrives keyed by where it stands
 * (`serverDataKey`), and has to land before `build` reads the field defaults. Both sides read that key
 * off the position, so the order either side built in does not enter it, nor which arm of an adaptive
 * node a window resolves. The position answers for the first build alone: the element that took the
 * data keeps it from then on (#2677). Every build of a fresh instance asks, a stateless one handed anew
 * at a kept position included; a kept instance took what it was owed when it mounted (`wasServed`).
 *
 * THEN THE BOUNDARY: a component's throw costs its own subtree, which draws the failure, and nothing
 * else. A chain of components that never reaches an ordinary node is contained the same way.
 */
function buildComponent(
  component: UiComponentLike,
  context: unknown,
  depth: number,
  owner: BuildOwner,
): VisualNodeValue {
  adoptServerData(component, owner);
  const name = componentName(component);
  try {
    if (depth >= MAX_COMPONENT_DEPTH) {
      throw new Error(
        `${name} was still building components after ${MAX_COMPONENT_DEPTH} expansions, so what it ` +
          'builds was never reached: a component that builds itself, a cycle of components, or a ' +
          'tree nested deeper than this boundary allows.',
      );
    }
    return component.build(context) as VisualNodeValue;
  } catch (error) {
    reportComponentFailure(name, error);
    return describeComponentFailure(name, error, getPhotonTheme());
  }
}

/** A component as the build callback reads it: what the engine hands it is any `UiComponent`. */
interface UiComponentLike {
  readonly constructor?: { readonly name?: string };
  build(context: unknown): unknown;
}

/** An owner of a tree the browser keeps across renders: it mounts and unmounts what it holds. */
function liveOwner(): BuildOwner {
  return makeLiveOwner(buildComponent as never);
}

/** An owner of a tree laid out once, which nothing draws again: it calls no lifecycle hook. */
function structuralOwner(): BuildOwner {
  return makeStructuralOwner(buildComponent as never);
}

/**
 * Builds `node` through `owner` for this lowering, with the context the lowering builds its components
 * with, and answers the root of what it built. Every position builds when the page built itself, and
 * only the marked ones in a render the page's owners asked for.
 */
function buildTree(owner: BuildOwner, node: VisualNodeValue, context: LoweringContext): Position {
  // A tree the page keeps holds what the document holds: every arm of an adaptive node until the page has
  // hydrated, the one the window resolves after (#1783). A tree laid out once keeps every arm behind its
  // gate, since nothing renders it again when the window changes.
  if (owner.live) owner.holdsEveryArm = documentHoldsEveryArm();
  return owner.build(
    node as unknown as VisualNode,
    componentContextOf(context) as RenderContext,
    // Read only where one arm is held: an owner that holds every arm resolves none.
    owner.holdsEveryArm ? Number.POSITIVE_INFINITY : adaptiveWindowWidth(),
    getActivePass()?.rebuildAll ?? true,
  );
}

/**
 * Lowers an abstract node tree to an HtmlNode the reconciler renders.
 *
 * THROUGH THE ELEMENT ENGINE: the tree is built by an owner first, and then lowered from what each
 * position built (the C# `WebRealizer.LowerFrame`). Inside a page's pass the owner is the page's, kept
 * across its renders, one per root the render lowers; outside one, nothing draws the tree again, so it
 * is built by a structural owner that calls no lifecycle hook and is discarded, as a tree drawn once.
 */
export function lowerVisualNode(node: VisualNodeValue, context: LoweringContext): HtmlNode {
  const pass = getActivePass();
  // Each root of a pass takes the owner of the next slot, so a bridge keeps its own across renders.
  const kept = pass ? pass.roots.nextRoot(liveOwner) : null;
  // THE SERVER-DATA WALK, around the whole tree: inside a page render this joins the one the root
  // opened, and standing alone — a Core page's bridge to a write-once subtree reaches here with no
  // root render of its own — it opens one, so the components below are named from `#0` on every
  // render rather than counting on from the last.
  return runLoweringWalk(() => inPartsWalk(() => {
    // A web component handed in as the root renders itself (the mixing seam): there is no tree of
    // the vocabulary to build, and the engine holds none of it, as in C#.
    // Which tree of the walk this is, counted as the server counts its trees: after the walk's
    // restart, so a page's own tree and an escape-hatch page's first bridge are both `r0`. Its paths start
    // there, so what is scoped by one is told from the same place of another tree of the page (`pathScope`).
    const tree = nextTree();
    let framed: LoweringContext = context;
    if ((node as { nodeKind?: string }).nodeKind !== undefined) {
      const owner = kept ?? structuralOwner();
      treeOfOwner.set(owner, tree);
      framed = { ...context, frame: new ElementFrame(buildTree(owner, node, context)) };
    }
    return (
      lowerNode(node, framed, null, tree) ?? {
        tag: 'span',
        attributes: {},
        events: {},
        children: [],
      }
    );
  }));
}

/**
 * A render the page's owners asked for, LOWERED BY WHAT THEY BUILT (E3b-3, #1455): `node`, the tree
 * the page built last, is built again through its owner, which builds the marked positions and
 * nothing else, and each component that built is lowered alone, with what it was lowered with and
 * what its parents did to its root done again (lowered-records.ts). What the page drew elsewhere is
 * not lowered. A position that asked to be lowered with what stands above it (`lowerFromAbove`) counts
 * among what built, though nothing did.
 *
 * Null when the render cannot be answered so: no pass, a component no record can stand for alone
 * (one a parent read or walked into, up to the page), a parent's change the replay cannot say, or a
 * component that now leaves another label or another control to the nodes above it.
 * The page then lowers whole, as before, and its owner builds nothing twice.
 */
export function relowerBuilt(node: VisualNodeValue, context: LoweringContext): Relowered | null {
  const pass = getActivePass();
  if (!pass) return null;
  const owner = pass.roots.nextRoot(liveOwner);
  // The frame this render ends draws only the components lowered again, and the owner judges only the
  // layers among them (`DrewOnly`): an open overlay elsewhere on the page stays as the page shows it.
  // A render that falls back drew nothing here, and the whole render that follows draws the rest
  // (#1575).
  const drewNothing = (): null => {
    owner.drewOnly([]);
    return null;
  };
  return runLoweringWalk(() => inPartsWalk(() => {
    const tree = nextTree();
    treeOfOwner.set(owner, tree);
    const { result: built, positions } = collectBuilds(() => buildTree(owner, node, context));
    const records: LoweredRecord[] = [];
    for (const position of [...positions, ...pass.roots.askedFromAbove]) {
      const record = patchableAt(position);
      if (!record) return drewNothing();
      if (!records.includes(record)) records.push(record);
    }
    const topmost = records.filter((record) => !records.some((other) => other !== record && isBelow(record, other)));
    const frame = new ElementFrame(built);
    const patches: SubtreePatch[] = [];
    for (const record of topmost) {
      const drawn = record.root!;
      const next = relowerRecord(record, frame);
      if (next === undefined || recordOf(record.position)?.leaves !== record.leaves) return drewNothing();
      patches.push({ drawn, next });
    }
    // A position marked inside a layer this render did not draw builds only when its layer is shown,
    // which a whole render does.
    if (owner.waitsForALayer) return drewNothing();
    owner.drewOnly(topmost.map((record) => record.position));
    return { patches, declaredBy: (binding) => declarerAmong(topmost, binding.within) };
  }));
}

/** Whether `record` stands below `above`. */
function isBelow(record: LoweredRecord, above: LoweredRecord): boolean {
  for (let at = record.parent; at; at = at.parent) if (at === above) return true;
  return false;
}

/**
 * Lowers `record`'s component again, with what it was lowered with, and does again what its parents
 * did to its root. Undefined when what they did cannot be said exactly.
 */
function relowerRecord(record: LoweredRecord, frame: ElementFrame): HtmlNode | null | undefined {
  const was = record.inputs as LoweringInputs;
  const inputs: LoweringInputs = { ...was, path: pathNow(record), under: record.parent && pathNow(record.parent) };
  const node = record.position.configuration as unknown as VisualNodeValue;
  const drawn = { root: record.root, snapshot: record.snapshot, rules: record.rules };
  return lowerAlone(inputs.ambients, () => {
    const context: LoweringContext = { ...inputs.context, frame };
    // From the component position above the record's, where a lowering from the root stands when it
    // reaches it, so the record's own position is the one found (#1544).
    const fresh = frame.withinParentOf(record.position, () =>
      lowerAtPosition(
        record.position,
        inputs,
        () => decorate(node, lowerNodeKind(node, context, inputs.horizontalAxis, inputs.path)),
        record.parent,
      ),
    );
    return replay(drawn, fresh);
  });
}

/** Runs `lower` where `ambients` say it stands, for what is lowered alone, and puts the walk back. */
function lowerAlone<T>(ambients: WalkAmbients, lower: () => T): T {
  const outer = walkAmbients();
  setWalkAmbients(ambients);
  try {
    return givenItsWidth(() => lowerSlotted(lower, ambients.inSlot), ambients.givenItsWidth);
  } finally {
    setWalkAmbients(outer);
  }
}

/**
 * What a node was lowered with, kept by a node that lowers something of its own again between renders, and the page it
 * was lowered for, which no pass says then: how it builds again (`passInvalidator`), and the trees it renders.
 */
export interface LoweringStand extends LoweringInputs {
  readonly renderPage: (() => void) | null;
  readonly roots: ElementRoots | null;
}

/** The stand the walk is at now, for `lowerAgain`: the context (without its frame), the axis, the path, the ambients and
 * the page. */
export function standAt(context: LoweringContext, horizontalAxis: boolean | null, path: string): LoweringStand {
  const roots = getActivePass()?.roots ?? rootsOfStand;
  return { ...inputsOf(context, horizontalAxis, path), renderPage: passInvalidator(), roots };
}

/** The trees of the page `lowerAgain` is lowering for, with no pass in flight: what a node inside it that stands for
 * frames of its own, a builder in a builder, asks the page through. */
let rootsOfStand: ElementRoots | null = null;

/** What a node lowered to alone, and what it leaves to the nodes above it (`LoweredRecord.leaves`). */
export interface LoweredAgain {
  readonly node: HtmlNode | null;
  readonly leaves: string;
  /** A wrapper around it was sized by what it drew before, and what it drew now sizes it another way (`outgrows`, slot.ts). */
  readonly outgrew: boolean;
}

/**
 * Lowers `node` again where `stand` was, in `frame`, outside any render: a node that moves a subtree of its own on a
 * frame of the browser's, without a build of the component above it, lowers what it built so, inside its own `record`,
 * and the caller reconciles the result (the C# twin has no such door: the server draws once). `drawn` is what it drew in
 * the `Flexible`'s slot it stands in, when it stands in one.
 */
export function lowerAgain(
  stand: LoweringStand,
  record: LoweredRecord,
  drawn: DrawnInSlot | null,
  frame: ElementFrame,
  node: VisualNodeValue,
  path: string,
): LoweredAgain {
  const context: LoweringContext = { ...stand.context, frame };
  return walkUnder(context, stand.ambients, stand, () => {
    const mark = beginParts();
    return lowerWithin(record, () => {
      const lowered = lowerNode(node, context, stand.horizontalAxis, path);
      return { node: lowered, leaves: leftOpen(mark), outgrew: outgrows(drawn) };
    });
  });
}

/**
 * Runs `lower` as a walk of its own, outside any render, under `ambients`, for `page`. Nobody works a tree that is only
 * drawn (`context.apart`), so a chord declared in one is no chord of the page's.
 */
function walkUnder<T>(
  context: LoweringContext,
  ambients: WalkAmbients,
  page: Pick<LoweringStand, 'renderPage' | 'roots'>,
  lower: () => T,
): T {
  const outerPage = passInvalidator();
  const outerRoots = rootsOfStand;
  const chords = shortcutMark();
  setPassInvalidator(page.renderPage);
  rootsOfStand = page.roots;
  try {
    return lowerAlone(ambients, () => runLoweringWalk(() => inPartsWalk(lower)));
  } finally {
    if (context.apart) forgetShortcutsSince(chords);
    rootsOfStand = outerRoots;
    setPassInvalidator(outerPage);
  }
}

/** Where a tree the page does not hold is drawn: what is handed down there, and the section it stands in. */
export interface LoweringPlace {
  readonly context: LoweringContext;
  readonly section: Section;
}

/** Builds and lowers a tree under one owner, each time it is called. */
export interface ApartLowering {
  readonly owner: BuildOwner;
  lower(node: VisualNodeValue): HtmlNode | null;
}

/**
 * The lowering of a tree the page does not hold (`tree-apart.ts`, #1561), under an owner of its own: its components keep
 * their state from one call to the next, mount and unmount as a page's do, and no render of the page reaches them. It is
 * lowered as the root of a tree is, in the section and with the look `place` has, and what in it asks its page to build
 * asks the owner.
 */
export function apartLowering({ context, section }: LoweringPlace, path: string): ApartLowering {
  const owner = liveOwner();
  const page = { renderPage: () => owner.buildRequested?.(), roots: null };
  return {
    owner,
    lower: (node) => {
      const apart = { ...context, apart: true };
      return walkUnder(apart, { ...ROOT_AMBIENTS, section }, page, () => {
        const frame = new ElementFrame(buildTree(owner, node, context));
        const lowered = lowerNode(node, { ...apart, frame }, null, path);
        owner.endFrame();
        return lowered;
      });
    },
  };
}

// Registered here rather than imported by the page bases: see `setRootLowering`.
setRootLowering((node) => lowerVisualNode(node, ambientLoweringContext()));

setRootRelowering((node) => relowerBuilt(node, ambientLoweringContext()));

// ---- node lowering --------------------------------------------------------------------------------

/**
 * The single dispatch every node passes through — and therefore the one place the design-mode origin
 * can be attached, once, instead of in each of the thirty branches below.
 *
 * `origin` is set only by a DESIGN-MODE compilation, so in every shipped build this is one undefined
 * check per node and the DOM is byte-identical. That matters more than it looks: SSR emits this same
 * attribute from C# (`WebRealizer`), and if the two producers disagreed by so much as one attribute,
 * hydration would diverge.
 */
export function lowerNode(
  node: VisualNodeValue,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  // A component's position keeps what it lowered to, and with what (lowered-records.ts), so a render
  // its owner asks for can lower it alone (#1455). So does an animated builder's, which draws its own frames (#2751).
  const recorded = node.nodeKind === 'component' || node.nodeKind === 'animatedBuilder';
  const position = recorded ? context.frame?.elementAt(node) : null;
  const mark = beginParts();
  // A component nothing built in since it was lowered comes to the same markup again (`standing`, #2288).
  const stood = position && node.nodeKind === 'component' ? standsAt(node, position, context, path) : null;
  const lowered = stood
    ? stood.root
    : !position
    ? handingItsWidth(node, horizontalAxis, () =>
        inSlot(node, () => decorate(node, lowerNodeKind(node, context, horizontalAxis, path))),
      )
    : lowerAtPosition(position, { ...inputsOf(context, horizontalAxis, path), node }, () =>
        decorate(node, lowerNodeKind(node, context, horizontalAxis, path)),
      );
  if (lowered) {
    // What the node is to the parts lowered under it (#1916): its strategy says, and a node that says nothing
    // hands them on (`otherLowered`). A foreign node has no kind, so no strategy.
    const settle = node.nodeKind === undefined ? undefined : strategyOf(node.nodeKind)?.settle;
    if (settle) settle(node as never, lowered, mark, path);
    else otherLowered(mark, node.nodeKind);
  }
  return lowered;
}

/**
 * The record of a component that stands where the walk is now, with what it left to the nodes above it left again. None
 * does in a render that builds every position, asked for when something no build is told of changed (the theme, the
 * density, the language, the window), since every one built.
 */
function standsAt(node: VisualNodeValue, position: Position, context: LoweringContext, path: string): LoweredRecord | null {
  const record = standing(position, (was) => loweredWith(was, node, context));
  if (!record) return null;
  // Where it moved to is where it would be lowered alone, and what it holds with it (`pathNow`).
  const inputs = record.inputs as LoweringInputs;
  const under = pathAround();
  if (inputs.path !== path || inputs.under !== under) record.inputs = { ...inputs, path, under };
  leaveAgain(record);
  leaveInSlotAgain(record);
  return record;
}

/** The path of the component the walk is lowering, which what it lowers now stands under. Null: none. */
function pathAround(): string | null {
  return (openRecord()?.inputs as LoweringInputs | undefined)?.path ?? null;
}

/**
 * The path `record` stands at now. A component that stood in another place among its siblings took what it holds along,
 * and nothing walked in there to say so: each record says the path it was lowered at and the one above it then, and it is
 * the way from that one to it that lasts.
 */
function pathNow(record: LoweredRecord): string {
  const { path, under } = record.inputs as LoweringInputs;
  if (!record.parent || under === null || !path.startsWith(under)) return path;
  return pathNow(record.parent) + path.slice(under.length);
}

/**
 * Whether `record` was lowered with what the walk holds now. The path is read by the nodes that write ids of their own,
 * which never stand, so a component is the same wherever it moved among its siblings. What is not asked cannot differ: the
 * axis, being in a control, in which sort of one and in how many come from the kind of the nodes above, which is the same
 * while the position is (a global key that carries a component to other nodes builds it), and only nodes that never stand
 * read the arms around, or whether a layer shows. Whether a text inherits its type is asked: a box above says it by its style, not by its kind
 * (#3010). The section around it is asked: every colour is written by the name it has there (#2310), whether or not a
 * build read the theme. A component that built the node it had built before stands under a new configuration, so what
 * `decorate` writes of that one is asked too.
 */
function loweredWith(record: LoweredRecord, node: VisualNodeValue, context: LoweringContext): boolean {
  const was = record.inputs as LoweringInputs;
  return (
    decoratedAlike(was.node, node) &&
    sameContent(was.context.content, context.content) &&
    was.ambients.simulatedState === walkState.simulatedState &&
    was.ambients.inDisabledControl === walkState.inDisabledControl &&
    was.ambients.inEnabledControl === walkState.inEnabledControl &&
    was.ambients.typeInherited === walkState.typeInherited &&
    was.ambients.inSlot === standsInSlot() &&
    was.ambients.givenItsWidth === isGivenItsWidth() &&
    !was.context.underForeground === !context.underForeground &&
    sameSection(was.ambients.section, sectionInEffect())
  );
}

/**
 * Whether two sections say the same to what is lowered in them: the colours, the faces and the spacing, which is all a
 * `Theme` scopes. A list that makes a theme anew for each row at every build has the same section every time.
 */
function sameSection(a: Section, b: Section): boolean {
  if (a.theme === b.theme && a.colors === b.colors) return true;
  return (
    sameFaces(faceNames(a.theme), faceNames(b.theme)) &&
    spaceScaleOf(a.theme).equals(spaceScaleOf(b.theme)) &&
    sameColors(a.colors, b.colors)
  );
}

/** Whether `decorate` writes the same of both, the key aside: a position whose key changed is another position. */
function decoratedAlike(was: VisualNodeValue | undefined, node: VisualNodeValue): boolean {
  if (was === node) return true;
  const a = (was ?? {}) as { bookmark?: string; origin?: string; originLabel?: string };
  const b = node as typeof a;
  return a.bookmark === b.bookmark && a.origin === b.origin && a.originLabel === b.originLabel;
}

/** Whether two content looks say the same: a box lays its own over the one around it and makes a new one every time. */
function sameContent(a: LoweringContext['content'], b: LoweringContext['content']): boolean {
  if (a === b) return true;
  if (!a || !b) return false;
  const left = a as unknown as Record<string, unknown>;
  const right = b as unknown as Record<string, unknown>;
  const names = Object.keys(left);
  return names.length === Object.keys(right).length && names.every((name) => left[name] === right[name]);
}

/** Lowers what stands at `position` in a record of its own, which keeps what it leaves to the nodes above it too. */
function lowerAtPosition(
  position: Position,
  inputs: LoweringInputs,
  lower: () => HtmlNode | null,
  parent?: LoweredRecord | null,
): HtmlNode | null {
  const mark = beginParts();
  const lowered = lowerRecorded(position, inputs, lower, parent);
  const record = recordOf(position)!;
  record.leaves = leftOpen(mark);
  record.controls = controlsLeft(mark);
  record.slot = leftInSlot(record);
  return lowered;
}

/**
 * What a component was lowered with, so it can be lowered again exactly so: its context (without the
 * frame, which the next render makes anew and which holds the whole tree), the axis it was laid on,
 * its path, and the walk's ambients its parents had set.
 */
interface LoweringInputs {
  readonly context: LoweringContext;
  readonly horizontalAxis: boolean | null;
  readonly path: string;
  /** The path of the component around it then. Null: none. */
  readonly under: string | null;
  readonly ambients: WalkAmbients;
  /** The component as its parent handed it. None where a node lowers a subtree of its own. */
  readonly node?: VisualNodeValue;
}

/** The state a walk carries down to what it lowers, set by a parent around its children. */
interface WalkAmbients {
  readonly placing: PlaceRule | null;
  readonly simulatedState: number;
  readonly inDisabledControl: boolean;
  readonly inControl: boolean;
  readonly inEnabledControl: boolean;
  readonly inControlNode: boolean;
  readonly controlDepth: number;
  readonly typeInherited: boolean;
  readonly enclosingGates: readonly string[];
  readonly section: Section;
  /** Whether it stands in a `Flexible`'s slot (slot.ts). */
  readonly inSlot: boolean;
  /** Whether what holds it gives it a width (given-width.ts). */
  readonly givenItsWidth: boolean;
}

/**
 * Everything the walk carries down to what it lowers, in ONE object: a parent sets a field around its
 * children and puts it back after (a module `let` could not be assigned from another module, and the
 * strategies of one family are not in the module of the walk). `walkAmbients`/`setWalkAmbients` read and
 * write every one of them, and the section it stands in (`photon-context.ts`), since a component re-lowered on its own
 * stands where it stood.
 */
interface WalkState {
  /** The rule of the container a component stands in, while it builds (C# `_placing`). */
  placing: PlaceRule | null;
  /** What the subtree being lowered right now is being DRAWN as (the C# WebRealizer ambient twin). */
  simulatedState: number;
  /** True while the nearest control is DISABLED (C# `_inDisabledControl`, #508, #2602). */
  inDisabledControl: boolean;
  /** True while an enabled control's subtree is lowered under a Simulated node (C# `_inControl`, #616). */
  inControl: boolean;
  /** True while the nearest control is ENABLED, whose hover its boxes then take (C# `_inEnabledControl`, #614). */
  inEnabledControl: boolean;
  /** True while the nearest control is a `Control`, a control of several nodes (C# `_inControlNode`, #2602). */
  inControlNode: boolean;
  /** How many `Control`s stand above the node being lowered, pressables not counted (C# `_controlDepth`, #3010). */
  controlDepth: number;
  /** True under a box whose states change the type it hands down, which a text that states none inherits (C#
   * `_typeInherited`, #3010). */
  typeInherited: boolean;
  /**
   * The gates around the subtree being lowered, outermost first — empty outside every AdaptiveNode
   * arm. Ambient for the reason InFlow is: a Shortcut can sit any number of components below the arm
   * that hides it, and all of them lower inside this one walk.
   */
  enclosingGates: readonly string[];
}

/** What the walk carries at the root of a tree, where nothing above has said anything. */
const ROOT_AMBIENTS: Omit<WalkAmbients, 'section'> = {
  placing: null,
  simulatedState: 0,
  inDisabledControl: false,
  inControl: false,
  inEnabledControl: false,
  inControlNode: false,
  controlDepth: 0,
  typeInherited: false,
  enclosingGates: [],
  inSlot: false,
  givenItsWidth: false,
};

export const walkState: WalkState = { ...ROOT_AMBIENTS };

function inputsOf(context: LoweringContext, horizontalAxis: boolean | null, path: string): LoweringInputs {
  return { context: { ...context, frame: undefined }, horizontalAxis, path, under: pathAround(), ambients: walkAmbients() };
}

function walkAmbients(): WalkAmbients {
  const { placing, simulatedState, inDisabledControl, inControl, inEnabledControl, inControlNode, controlDepth,
    typeInherited, enclosingGates } = walkState;
  const inSlot = standsInSlot();
  const section = sectionInEffect();
  return { placing, simulatedState, inDisabledControl, inControl, inEnabledControl, inControlNode, controlDepth,
    typeInherited, enclosingGates, inSlot, givenItsWidth: isGivenItsWidth(), section };
}

function setWalkAmbients(ambients: WalkAmbients): void {
  walkState.placing = ambients.placing;
  walkState.simulatedState = ambients.simulatedState;
  walkState.inDisabledControl = ambients.inDisabledControl;
  walkState.inControl = ambients.inControl;
  walkState.inEnabledControl = ambients.inEnabledControl;
  walkState.inControlNode = ambients.inControlNode;
  walkState.controlDepth = ambients.controlDepth;
  walkState.typeInherited = ambients.typeInherited;
  walkState.enclosingGates = ambients.enclosingGates;
  setSection(ambients.section);
}

/**
 * Writes `node`'s Key on `element`, where the reconciler matches it among its siblings (C# twin: `CarryKey`). A
 * container that lowers a child inside an element of its own writes the CHILD's key on that element with it, never the
 * key it finds on what the child lowered to: a component's build may key its own root, and that key names it to nobody
 * outside, repeats in every instance, and changes when the component is lowered alone (#2566).
 */
export function carryKey(node: VisualNodeValue, element: HtmlNode): void {
  const { key } = node as { key?: string | null };
  if (key) element.key = key;
}

/**
 * What the funnel writes on the element a node lowered to (the C# `WebLoweringVisitor.Decorate`
 * twin). A function of its own, apart from the dispatch, for the one place that builds a node's
 * element without dispatching the node: a container placing an AdaptiveNode's arms itself
 * (`placeChild`), whose wrapper is still that node's element and carries its key, bookmark, origin.
 */
export function decorate(node: VisualNodeValue, lowered: HtmlNode | null): HtmlNode | null {
  // A node's Key is its identity among siblings — the same one property the element engine both
  // targets share matches a list's children by (NodeElement.updateKeyed) — and here it becomes the
  // reconciler's key, so a keyed row that moved from the third position to the first is a MOVED
  // row, not a rewritten one, and the focus, the hover and the scroll state on its element move
  // with it (the reconciler's moveKept, #2500). The C# twin (WebLoweringVisitor.Decorate) writes
  // the same field; SSR emits no attribute for it.
  if (lowered) carryKey(node, lowered);

  // Where a key's node is, for what is asked of the key (#676). Behind the words the element has, by a rule, as the
  // bookmark's class below: a component and the node its build returned are one element, and each can carry a key.
  const { globalKey } = node as { globalKey?: GlobalKey | null };
  if (lowered && globalKey) {
    writeByRule(lowered, (root) => {
      const others = root.attributes[KEY_MARKER];
      root.attributes[KEY_MARKER] = others ? `${others} ${wordOf(globalKey)}` : wordOf(globalKey);
    });
  }

  // The C# twin writes exactly this (WebRealizer.LowerNode), because an in-page link may point at
  // ANY node — and because SSR and hydration disagreeing by one attribute is a diverged tree.
  const bookmarked = node as { bookmark?: string };
  if (lowered && bookmarked.bookmark) {
    lowered.attributes['id'] = bookmarked.bookmark;
    // Room to land under a pinned header — the variable the pinned itself publishes, never a
    // number the author repeats. See the C# side for the reasoning.
    // An ATOMIC CLASS, not an inline declaration. Under the style sink the C# realizer atomises
    // every declaration and leaves inline only the custom-property tail — so writing this one
    // inline here would put SSR and hydration one attribute apart on every bookmarked element,
    // and the reconciler would patch it on every hydrate. The hash is the same on both sides
    // (that cross-pin is what the atomiser exists for), so the class list stays byte-identical.
    const room = bookmarkRoom();
    // Behind whatever classes the element has, so a rule for a component whose root it is: the difference alone does
    // not say whether the class was appended or sorted among them.
    if (room) {
      writeByRule(lowered, (root) => {
        const existing = root.attributes['class'];
        root.attributes['class'] = existing ? `${existing} ${room}` : room;
      });
    }
  }

  const stamped = node as { origin?: string; originLabel?: string };
  if (lowered && stamped.origin) {
    lowered.attributes['data-eq-origin'] = stamped.origin;
    if (stamped.originLabel) lowered.attributes['data-eq-component'] = stamped.originLabel;
  }
  return lowered;
}

/**
 * A node a component rendered for itself, its own bags as plain objects. A consumer's `HtmlElement`
 * builds its node in C#, whose attributes and events are the runtime's `Dictionary`, and every pass
 * after this one reads or writes the node's attributes by name: a bookmark's id, the origin stamp, a
 * drag handle, a child's alignment. The node the realizer builds passes through untouched.
 */
function plainNode(node: HtmlNode): HtmlNode {
  if (!(node.attributes instanceof Dictionary) && !(node.events instanceof Dictionary)) return node;
  return { ...node, attributes: plainBag(node.attributes), events: plainBag(node.events) };
}

function lowerNodeKind(
  node: VisualNodeValue,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  // MIXING SEAM, and it is ahead of the switch rather than in a default arm because the switch no
  // longer HAS one: a WEB component (the low-level HtmlElement, the DOM escape hatch) composed inside
  // an abstract tree is typed as a VisualNodeValue at the call site and is not one: as in C#, where
  // `HtmlElement` is an `IComponent` and no node, it carries no nodeKind at all, and renders itself.
  // So the test is for the discriminator's ABSENCE, which is the truth about these objects, rather
  // than for a case the union does not have.
  const foreign = node as { nodeKind?: string; render?: () => HtmlNode };

  // A container's rule waiting for what a component builds (C# `Lower`, #738): anything but another component
  // ends the wait. An AdaptiveNode takes the rule itself (its strategy), and is placed like one written in the
  // container.
  if (walkState.placing && foreign.nodeKind !== 'adaptive' && !buildsItsOwnNode(node)) walkState.placing = null;

  if (foreign.nodeKind === undefined) {
    // NOTHING TO SAY ABOUT THE WALK: the realizer does not enter an HtmlElement either. A component
    // with or without state is a `UiComponent`, a node of kind `component`, and takes the arm below.
    return typeof foreign.render === 'function' ? plainNode(foreign.render()) : null;
  }

  const strategy = strategyOf(node.nodeKind);
  // THE DOOR CLOSED, at run time. `nodeKind` is the generated NodeKind union and STRATEGIES has a key for
  // every member of it, so this is reached only by a value that lied about its type (a node from a bundle
  // this one has never heard of). The compile-time half is the table's own type.
  if (!strategy) return assertNever(node.nodeKind as never, 'node kind');
  if (!strategy.stands) doesNotStand();
  return strategy.lower(node as never, context, horizontalAxis, path);
}

/**
 * The scope an element's ids are unique in (a table's cells', a panel's): its path, past the steps into what a
 * component builds (`~`), hashed with the atomizer's FNV, the same on both sides whether a component was mounted as a
 * root or met inside the tree (C# twin: LoweringPath.Scope). The label was the scope, so two grids of one label, two
 * spreadsheets or two unlabelled tables shared their cells' ids (#1115). A page's first tree is hashed by its steps
 * alone, and any other with its root before them: the bridges of an escape-hatch page hold the same places (#2913).
 */
export function pathScope(path: string): string {
  const [root, ...steps] = path.split('/');
  return hashDeclaration(
    (root === FIRST_TREE ? '' : root) + steps
      .filter((step) => step !== '~')
      .map((step) => '/' + step)
      .join(''),
  );
}

/**
 * A container's DIRECT child, placed by the container's own `rule` for one — the C# `Place` twin,
 * and the one door that sees through an AdaptiveNode. Its gates are display:contents, so to the
 * browser every ARM is the container's child and is owed the same rule: a flex's axis and
 * align-self, a grid's span, a stack's anchor or cell (#670, #671). The wrapper is still the
 * node's element, so it carries the node's own key, bookmark and origin.
 */
export type PlaceRule = (child: VisualNodeValue, path: string) => HtmlNode | null;

/**
 * A component the walk can go THROUGH: one that builds its own node.
 *
 * Every `UiComponent`, with or without state, carries `nodeKind === 'component'`. The build is
 * tested too because it is the thing this walk needs, the offsets living in the node a component
 * BUILDS, and a value that only declares one still answers it.
 */
export function buildsItsOwnNode(node: unknown): boolean {
  const candidate = node as { nodeKind?: string; build?: unknown } | null | undefined;
  return candidate?.nodeKind === 'component' || typeof candidate?.build === 'function';
}

/**
 * The `live` a binding declared at this point of the walk carries: none outside an arm, and
 * inside one the question "is every arm around it on screen", over the gates as they are HERE —
 * the walk moves on long before any key is pressed.
 */
export function liveInEnclosingArms(): (() => boolean) | undefined {
  const gates = walkState.enclosingGates;
  return gates.length === 0 ? undefined : () => gates.every(adaptiveGateOpen);
}

// The page-level seam lives in core/component.ts, which cannot import this module (components →
// runtime exports → component base = a cycle, and a cycle means an undefined base class). So the
// lowering hands its renderer DOWN to the leaf module instead. See component-boundary.ts.
setFailureRenderer(renderContainedFailure);
