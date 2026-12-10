/**
 * Client-side lowering of the shared abstract vocabulary to `HtmlNode` — the EXACT mirror of the C#
 * `WebRealizer` (SSR path). Hydration correctness depends on the two producing identical DOM, so
 * every rule here is normative and cross-pinned by tests on both sides:
 * - colors lower as `light-dark(#light, #dark)` straight from tokens (mode-free DOM);
 * - Box → div with `box-sizing: border-box` (Photon's inside border = the CSS parity contract);
 * - Row/Column → flex with the spec alignment defaults; Flexible → `flex: n s basis` + `min-size: 0`;
 * - Text → role-classed span with single-line ellipsis; Pressable → neutralized <button>;
 * - styles lower to ATOMIC CLASSES (style-atomizer.ts twin of the C# StyleAtomizer): identical
 *   declarations hash to identical class names on both sides, so hydration compares one sorted
 *   class string per element; only custom-property tails stay inline.
 */

import { adoptServerStateFor, awaitsServerState, componentIdentity, nextTree, runLoweringWalk } from '../core/component';
import { assertNever } from '../utils/assert-never';
import { round as dotnetRound } from '../utils/dotnet-math';
import { Dictionary, plainBag } from '../utils/dictionary';
import { PINNED_MARKER } from './markers';
import type { EventHandler, HtmlNode, RenderContext } from '../core/types';
import { CanvasPointer } from './canvas-pointer';
import { browserPastesOn, ClipboardRefused, CodeSurfaceClipboard } from './code-surface-clipboard';
// Leaf helpers — see css-values for why they are not defined here.
import { floatText, hex, modifiersOf, num, tokenValue } from './css-values';
import { cssUrl, drawingInherits, drawingRuns, drawingShapes, gradientElement, svgDataUrl, tileArtwork } from './tile-artwork';
export { gradientId } from './tile-artwork';
export { num, tokenValue };
import { DomCanvasPainter } from './canvas-painter';
import { declareCanvas } from './canvas-surface';
import { declareLayoutBuilder } from './layout-builders';
import { declareCustomLayout } from './custom-layouts';
import type { MultiChildLayoutDelegate } from './layout-delegates';
import { installDraggableController } from '../dom/draggable';
import { installSortableController } from '../dom/sortable';
import { installDropZoneController } from '../dom/drop-zone';
import { dropHandlers, installDropGuard } from '../dom/file-drop';
import { installContextController } from '../dom/context-request';
import { installPointerListener } from '../dom/pointer-listener';
import { installGestureArena, type GestureRequest } from '../dom/gesture-arena';
import type { GestureRecognizerFactory } from './components/GestureRecognizerFactory';
import { MOUNTED_HOOK, clickWithEvent } from '../dom/reconciler';
import { installDragDismissController } from '../dom/drag-dismiss';
import {
  describeComponentFailure,
  reportComponentFailure,
  setFailureRenderer,
} from './component-boundary';
import { getActivePass, setRootLowering, setRootRelowering, type Relowered, type SubtreePatch } from './element-roots';
import { ElementFrame, type ComponentPosition } from './element-frame';
// The engine's types through the barrel its own modules import from, for the reason
// `element-frame.ts` gives; its classes through the seam the barrel registers them in.
import type { BuildOwner, Element as Position } from './runtime-exports';
import { liveOwner as makeLiveOwner, structuralOwner as makeStructuralOwner } from './element-engine';
import { adaptiveWindowWidth, documentHoldsEveryArm, noteThreshold } from './adaptive-window';
import type { LinearOpacityGradient, RadialExtent, RadialOpacityGradient, VisualNode } from './vocabulary';
import {
  ambientLoweringContext,
  directionSetBy,
  getPhotonTheme,
  photonComponentContext,
} from './photon-context';
import { declareInView } from './in-view';
import {
  beginParts,
  boundaryLowered,
  containerLowered,
  controlLowered,
  inPartsWalk,
  otherLowered,
  partLowered,
  type PartsMark,
} from './naming-parts';
import { artworkAspect, cssFontWeight, isWellFormedFace } from './value-types';
import {
  adaptiveGateOpen,
  atomicDeclaration,
  atomizeEntries,
  atomizePseudo,
  atomizeScrolled,
  CONTROL_FOCUS,
  CONTROL_HOVER,
  CONTROL_PRESSED,
  HEADER_SCROLLED,
  ensureAdaptiveGate,
  gateCompactUntil,
  gateExpandedFrom,
  gateMediumFrom,
  hashDeclaration,
  isAdaptiveGate,
  mergeAtomicDeclaration,
  replaceAtomicDeclaration,
} from './style-atomizer';
import type {
  BoxNode,
  BoxStyleValue,
  ComponentNode,
  ContentStyleValue,
  ColorTokenValue,
  ColorValue,
  CanvasNodeValue,
  LayoutBuilderValue,
  CustomMultiChildLayoutValue,
  CustomSingleChildLayoutValue,
  LayoutIdValue,
  DrawingNode,
  VectorPaintValue,
  VectorShapeValue,
  CornerRadiiValue,
  CurveValue,
  EdgeInsetsValue,
  FlexNodeValue,
  FlexibleNode,
  IconGlyphValue,
  IconNode,
  AdjustableNode,
  ProgressNode,
  LiveRegionNode,
  GroupNode,
  MergeSemanticsNode,
  ExcludeSemanticsNode,
  SemanticsNode,
  LabelPartNode,
  DescriptionPartNode,
  NavigableNode,
  NavigableMoveValue,
  CameraPreviewNode,
  WebFrameNode,
  CodeSurfaceModelLike,
  TextReadingLike,
  CodeSurfaceNode,
  ImageNode,
  DrawingPatternValue,
  ImagePatternValue,
  PatternValue,
  TileLengthValue,
  LinearGradientValue,
  RadialGradientValue,
  DragDismissNode,
  DraggableNode,
  LinkNode,
  LoopMotionNode,
  OverlayNode,
  PresenceNode,
  SpinnerNode,
  PositionedNode,
  PressableNode,
  HoverableNode,
  DropTargetNode,
  ContextTargetNode,
  ListenerNode,
  RawGestureDetectorNode,
  SortableItemNode,
  SortDropValue,
  SortableNode,
  DropZoneNode,
  DragItemNode,
  ZoneDropValue,
  InFlowNode,
  InheritedNode,
  InViewNode,
  SimulatedNode,
  OpacityMaskNode,
  ScrollViewNode,
  SizeValueValue,
  StackNode,
  SpacerNode,
  VectorNode,
  AdaptiveNodeValue,
  GridNode,
  AnchoredNode,
  SafeAreaNode,
  PinnedNode,
  ShadowSpecValue,
  StyleDiffValue,
  TextEntryNode,
  TextNode,
  TypeStyleValue,
  TransformValue,
  TransitionSpecValue,
  ShortcutNode,
  KeyChordValue,
  SheetSurfaceNode,
  TableViewCellNode,
  TableViewportNode,
  VisualNodeValue,
} from './nodes';
import type { NodeKind } from './node-kinds.generated';
import type { BoxAreaValue, KeyboardConventionValue, TextDirectionValue, TextEntryKindValue, TileRepeatValue } from './enums.generated';
import { readsRightToLeft } from '../dom/reading-direction';
import { declareShortcut, shortcutMark, TAKES_KEY_FIRST } from '../dom/shortcuts';
import { installScrolledController } from './scrolled-pinned';
import { declareScrollViewport, scrollOffsetOf } from './scroll-viewports';
import { declareFrameChannel, releaseFrameChannel } from './frame-channels';
import { declareTableViewport, tableCellPlace } from './table-viewports';
import { Curve, Motion } from './design-system.generated';
import { StyleChannels } from './value-types';
import type { ContextRequest, PointerEvent as HeardPointer } from './value-types';
import { writtenDestination } from '../utils/link-scheme';
import { declareFamily } from './face-declarations';
import { ContentStyle } from './content-style';
import { DISPOSABLE, nodeStateFor, positionOf, type NodeState } from './node-states';
import { collectBuilds, declarerAmong, lowerRecorded, patchableAt, reachedInto, replay, type LoweredRecord } from './lowered-records';

/** The C# `Anchored.MotionLiftDp` twin — the open/close nudge toward the anchor. */
const ANCHOR_MOTION_LIFT = 8;

export interface LoweringContext {
  /** The theme's TextPrimary token — the default Text color (mirrors `theme.TextPrimary`). */
  textPrimary: ColorTokenValue;
  /** Passed verbatim to `component.build(...)` when expanding shared components. */
  componentContext?: unknown;
  /**
   * The frame of the live element tree this lowering walks, when one built it: a component is then
   * lowered from what its position built, and a layer is shown to the owner before it lowers (the
   * C# visitor's `ElementFrame` field). Absent for a subtree the tree does not hold.
   */
  frame?: ElementFrame;
  /**
   * The look the boxes above hand the text and icons they hold (C# `WebLoweringVisitor`'s content
   * look, #1577): each box lays its `content` over this one, and a text or an icon that names none
   * takes what is here. Part of what a lowered record keeps, so a component lowered again alone is
   * lowered under the look it first was.
   */
  content?: ContentStyleValue | null;
}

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
function frameOf(context: LoweringContext): ElementFrame {
  const frame = context.frame;
  if (!frame) throw new Error('A component was lowered outside a frame of the tree that built it.');
  return frame;
}

/**
 * Shows `layer` in the deferred slot of `holder`'s position, so the owner builds what it holds now
 * (C# `ElementFrame.Show`). The web shows a layer whenever it lowers one: a layer kept mounted while
 * closed, for its motion, is shown too.
 */
function showLayer(holder: VisualNodeValue, layer: VisualNodeValue, context: LoweringContext): VisualNodeValue {
  return (frameOf(context).show(holder, layer as unknown as VisualNode) as unknown as VisualNodeValue);
}

/**
 * How many components may stand inside one another before the walk is taken for one that never
 * ends: the C# boundary's bound (`ComponentBoundary.MaxDepth`), read from the element tree's depth as
 * it is there. A cycle is infinite, so it exceeds any bound, and sixty-four is several times the
 * deepest thing anybody composes.
 */
const MAX_COMPONENT_DEPTH = 64;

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
 * How a component builds in the browser: the callback every owner the lowering makes is handed (the
 * C# `ComponentBoundary.BuildAtDepth` twin, with the browser's server data in front of it).
 *
 * THE SERVER'S DATA FIRST: what the server loaded for the component arrives keyed by where it stands
 * (`serverDataKey`), and has to land before `build` reads the field defaults. Both sides read that key
 * off the position, so the order either side built in does not enter it, nor which arm of an adaptive
 * node a window resolves. Every build of a fresh instance asks, a stateless one handed anew at a kept
 * position included; a kept instance took what it was owed when it mounted (`adoptServerStateFor`).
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
  if (awaitsServerState(component)) {
    const key = serverDataKey(component, owner);
    if (key !== null) adoptServerStateFor(component, key);
  }
  const name = component.constructor?.name ?? 'Component';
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
  // Each root of a pass takes a unique, order-stable prefix so several bridges on one page cannot
  // collide on identity paths, and the owner of that slot; outside a pass paths are inert.
  const root = pass ? pass.roots.nextRoot(liveOwner) : null;
  const rootPath = root?.path ?? 'r';
  // THE SERVER-DATA WALK, around the whole tree: inside a page render this joins the one the root
  // opened, and standing alone — a Core page's bridge to a write-once subtree reaches here with no
  // root render of its own — it opens one, so the components below are named from `#0` on every
  // render rather than counting on from the last.
  return runLoweringWalk(() => inPartsWalk(() => {
    // A web component handed in as the root renders itself (the mixing seam): there is no tree of
    // the vocabulary to build, and the engine holds none of it, as in C#.
    // Which tree of the walk this is, counted as the server counts its trees: after the walk's
    // restart, so a page's own tree and an escape-hatch page's first bridge are both `r0`.
    const tree = nextTree();
    let framed: LoweringContext = context;
    if ((node as { nodeKind?: string }).nodeKind !== undefined) {
      const owner = root?.owner ?? structuralOwner();
      treeOfOwner.set(owner, tree);
      framed = { ...context, frame: new ElementFrame(buildTree(owner, node, context)) };
    }
    return (
      lowerNode(node, framed, null, rootPath) ?? {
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
 * not lowered.
 *
 * Null when the render cannot be answered so: no pass, a component no record can stand for alone
 * (one a parent read or walked into, up to the page), or a parent's change the replay cannot say.
 * The page then lowers whole, as before, and its owner builds nothing twice.
 */
export function relowerBuilt(node: VisualNodeValue, context: LoweringContext): Relowered | null {
  const pass = getActivePass();
  if (!pass) return null;
  const root = pass.roots.nextRoot(liveOwner);
  // The frame this render ends draws only the components lowered again, and the owner judges only the
  // layers among them (`DrewOnly`): an open overlay elsewhere on the page stays as the page shows it.
  // A render that falls back drew nothing here, and the whole render that follows draws the rest
  // (#1575).
  const drewNothing = (): null => {
    root.owner.drewOnly([]);
    return null;
  };
  return runLoweringWalk(() => inPartsWalk(() => {
    const tree = nextTree();
    treeOfOwner.set(root.owner, tree);
    const { result: built, positions } = collectBuilds(() => buildTree(root.owner, node, context));
    const records: LoweredRecord[] = [];
    for (const position of positions) {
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
      if (next === undefined) return drewNothing();
      patches.push({ drawn, next });
    }
    // A position marked inside a layer this render did not draw builds only when its layer is shown,
    // which a whole render does.
    if (root.owner.waitsForALayer) return drewNothing();
    root.owner.drewOnly(topmost.map((record) => record.position));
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
  const inputs = record.inputs as LoweringInputs;
  const node = record.position.configuration as unknown as VisualNodeValue;
  const drawn = { root: record.root, snapshot: record.snapshot };
  const outer = walkAmbients();
  setWalkAmbients(inputs.ambients);
  try {
    const context: LoweringContext = { ...inputs.context, frame };
    // From the component position above the record's, where a lowering from the root stands when it
    // reaches it, so the record's own position is the one found (#1544).
    const fresh = frame.withinParentOf(record.position, () =>
      lowerRecorded(
        record.position,
        inputs,
        () => decorate(node, lowerNodeKind(node, context, inputs.horizontalAxis, inputs.path)),
        record.parent,
      ),
    );
    return replay(drawn, fresh);
  } finally {
    setWalkAmbients(outer);
  }
}

// Registered here rather than imported by the page bases: see `setRootLowering`.
setRootLowering((node) => lowerVisualNode(node, ambientLoweringContext()));
setRootRelowering((node) => relowerBuilt(node, ambientLoweringContext()));

// ---- token → CSS value formatting (mirrors C# TokenCss) ------------------------------------------

/**
 * The C# `BorderSides` flags, by value: Top 1, End 2, Bottom 4, Start 8, All 15. They cross as
 * numbers because that is what a [Flags] enum transpiles to, and both sides read the same bits.
 */
const BORDER_ALL = 15;

function sidesAreAll(style: { borderSides?: number }): boolean {
  return (style.borderSides ?? BORDER_ALL) === BORDER_ALL;
}

function partialBorder(style: { borderWidth?: number; borderSides?: number }): boolean {
  const sides = style.borderSides ?? BORDER_ALL;
  return (style.borderWidth ?? 0) > 0 && sides !== BORDER_ALL && sides !== 0;
}

/**
 * Whether a box draws its start or its end and not both (C# `DrawsOneInlineSide`): then its widths are
 * `border-block-width` and `border-inline-width`, which mirror under `rtl`, and otherwise the physical
 * `border-width`, which reads the same either way (#1568). End is bit 2 and Start bit 8.
 */
function drawsOneInlineSide(sides: number): boolean {
  return ((sides & 8) !== 0) !== ((sides & 2) !== 0);
}

/** One side's width: the box's, or 0 where it draws none. */
function sideWidth(width: number, sides: number, bit: number): string {
  return (sides & bit) !== 0 ? px(width) : '0';
}

/** `border-width` in CSS's own order — top, right, bottom, left — from the logical sides, for a box
 * whose start and end draw alike. */
function sideWidths(width: number, sides: number): string {
  return `${sideWidth(width, sides, 1)} ${sideWidth(width, sides, 2)} ${sideWidth(width, sides, 4)} ${sideWidth(width, sides, 8)}`;
}

/** The two sides of one axis as a logical shorthand writes them (C# `TokenCss.Pair`): one length when equal. */
function pair(first: string, second: string): string {
  return first === second ? first : `${first} ${second}`;
}

/** A partial border's widths in the shape that mirrors (C# twin: the base's three width members and
 * `DiffDeclarations`): the physical shorthand, or the block and inline pairs when one inline side draws alone. */
function borderWidthEntries(width: number, sides: number): Record<string, string> {
  return drawsOneInlineSide(sides)
    ? {
        'border-block-width': pair(sideWidth(width, sides, 1), sideWidth(width, sides, 4)),
        'border-inline-width': pair(sideWidth(width, sides, 8), sideWidth(width, sides, 2)),
      }
    : { 'border-width': sideWidths(width, sides) };
}

export function px(dp: number): string {
  if (dp === 0) return '0';
  return `${floatText(Math.fround(dp), 2)}px`;
}

/** Mirrors C# TokenCss.Transform: translate → rotate → scale, only non-neutral parts. */
function transformValue(t: TransformValue): string | undefined {
  const tx = t.translateX ?? 0;
  const ty = t.translateY ?? 0;
  const fx = t.translateFractionX ?? 0;
  const fy = t.translateFractionY ?? 0;
  const rot = t.rotationDegrees ?? 0;
  const sx = t.scaleX ?? 1;
  const sy = t.scaleY ?? 1;
  const parts: string[] = [];
  if (tx !== 0 || ty !== 0 || fx !== 0 || fy !== 0)
    parts.push(`translate(${offsetValue(tx, fx)}, ${offsetValue(ty, fy)})`);
  if (rot !== 0) parts.push(`rotate(${num(rot)}deg)`);
  if (sx !== 1 || sy !== 1)
    parts.push(sx === sy ? `scale(${num(sx)})` : `scale(${num(sx)}, ${num(sy)})`);
  return parts.length > 0 ? parts.join(' ') : undefined;
}

/** One axis of a translation (C# `TokenCss.Offset`): units, a percentage of the element's own size,
 * or their sum. */
function offsetValue(units: number, fraction: number): string {
  if (fraction === 0) return px(units);
  const percent = `${num(Math.fround(fraction * 100))}%`;
  return units === 0 ? percent : `calc(${percent} + ${px(units)})`;
}

function radiusValue(radii: CornerRadiiValue): string {
  const { topLeft, topRight, bottomRight, bottomLeft } = radii;
  return topLeft === topRight && topRight === bottomRight && bottomRight === bottomLeft
    ? px(topLeft)
    : `${px(topLeft)} ${px(topRight)} ${px(bottomRight)} ${px(bottomLeft)}`;
}

/**
 * A padding's declarations (C# `TokenCss.Padding`, `PaddingBlock`, `PaddingInline`): the physical
 * shorthand when its start and end are equal, so it reads the same in both directions and the classes of
 * a symmetric padding never move; `padding-block` and `padding-inline` when they differ, so it mirrors
 * under `rtl` (#1568); nothing for none.
 */
function paddingEntries(insets: EdgeInsetsValue | null | undefined): Record<string, string | undefined> {
  if (!insets || isZeroInsets(insets)) return {};
  if (insets.start === insets.end) {
    return { padding: `${px(insets.top)} ${px(insets.end)} ${px(insets.bottom)} ${px(insets.start)}` };
  }
  return {
    'padding-block': pair(px(insets.top), px(insets.bottom)),
    'padding-inline': pair(px(insets.start), px(insets.end)),
  };
}

/**
 * A FIXED size does not shrink — the C# `WebRealizer.Rigid` twin. CSS disagrees by default: a flex
 * item's `flex-shrink` is 1, so a box with `width: 68px` beside an overflowing sibling is quietly
 * squeezed and everything inside it moves. Photon never does that, so neither does the web.
 * (The code editor's gutter was the symptom: line numbers slid left on exactly the lines whose code
 * ran past the viewport, and slid back when a scroll took those lines out of the window.)
 */
function rigid(
  width: SizeValueValue | undefined,
  height: SizeValueValue | undefined,
): string | undefined {
  return width?.kind === 'fixed' || height?.kind === 'fixed' ? '0' : undefined;
}

/**
 * A size on ONE axis — the C# `Size` twin. The axis matters for exactly one kind: the window is
 * `100vh` down and `100vw` across, and every other kind reads the same either way.
 */
/** A cap as a SizeValue, whichever shape the payload used. */
function asSize(cap: SizeValueValue | number | undefined): SizeValueValue | undefined {
  if (cap === undefined || cap === null) return undefined;
  if (typeof cap === 'number') return cap > 0 ? ({ kind: 'fixed', value: cap } as SizeValueValue) : undefined;
  return cap;
}

function sizeValue(size: SizeValueValue | undefined, vertical = false): string | undefined {
  if (!size) return undefined;
  switch (size.kind) {
    case 'fixed':
      return px(size.value);
    case 'fill':
      return '100%';
    // The window, less an inset. `calc` rather than a bare `vh` because the inset is the point:
    // "as tall as the window allows, minus the bar above me" is a cap no constant can express.
    case 'windowMinus':
      return size.value > 0
        ? `calc(100${vertical ? 'vh' : 'vw'} - ${px(size.value)})`
        : `100${vertical ? 'vh' : 'vw'}`;
    default:
      return undefined; // hug = auto
  }
}

// ---- style string assembly — the C# HtmlStyle.ToCssString property ORDER, subset used -------------

type StyleEntries = Partial<Record<string, string | undefined>>;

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
function lowerNode(
  node: VisualNodeValue,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  // A component's position keeps what it lowered to, and with what (lowered-records.ts), so a render
  // its owner asks for can lower it alone (#1455).
  const position = node.nodeKind === 'component' ? context.frame?.elementAt(node) : null;
  const mark = beginParts();
  const lowered = !position
    ? decorate(node, lowerNodeKind(node, context, horizontalAxis, path))
    : lowerRecorded(position, inputsOf(context, horizontalAxis, path), () =>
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
 * What a component was lowered with, so it can be lowered again exactly so: its context (without the
 * frame, which the next render makes anew and which holds the whole tree), the axis it was laid on,
 * its path, and the walk's ambients its parents had set.
 */
interface LoweringInputs {
  readonly context: LoweringContext;
  readonly horizontalAxis: boolean | null;
  readonly path: string;
  readonly ambients: WalkAmbients;
}

/** The state a walk carries down to what it lowers, set by a parent around its children. */
interface WalkAmbients {
  readonly placing: PlaceRule | null;
  readonly simulatedState: number;
  readonly inDisabledControl: boolean;
  readonly inControl: boolean;
  readonly enclosingGates: readonly string[];
}

/**
 * Everything the walk carries down to what it lowers, in ONE object: a parent sets a field around its
 * children and puts it back after (a module `let` could not be assigned from another module, and the
 * strategies of one family are not in the module of the walk). `walkAmbients`/`setWalkAmbients` read and
 * write the five a component's re-lowering has to restore; `inEnabledControl` is set and read inside one
 * control's subtree only.
 */
interface WalkState {
  /** The rule of the container a component stands in, while it builds (C# `_placing`). */
  placing: PlaceRule | null;
  /** What the subtree being lowered right now is being DRAWN as (the C# WebRealizer ambient twin). */
  simulatedState: number;
  /** True while a DISABLED control's subtree is lowered (C# `_inDisabledControl`, #508). */
  inDisabledControl: boolean;
  /** True while an enabled control's subtree is lowered under a Simulated node (C# `_inControl`, #616). */
  inControl: boolean;
  /** True while the nearest control is ENABLED, whose hover its boxes then take (C# `_inEnabledControl`, #614). */
  inEnabledControl: boolean;
  /**
   * The gates around the subtree being lowered, outermost first — empty outside every AdaptiveNode
   * arm. Ambient for the reason InFlow is: a Shortcut can sit any number of components below the arm
   * that hides it, and all of them lower inside this one walk.
   */
  enclosingGates: readonly string[];
}

const walkState: WalkState = {
  placing: null,
  simulatedState: 0,
  inDisabledControl: false,
  inControl: false,
  inEnabledControl: false,
  enclosingGates: [],
};

function inputsOf(context: LoweringContext, horizontalAxis: boolean | null, path: string): LoweringInputs {
  return { context: { ...context, frame: undefined }, horizontalAxis, path, ambients: walkAmbients() };
}

function walkAmbients(): WalkAmbients {
  const { placing, simulatedState, inDisabledControl, inControl, enclosingGates } = walkState;
  return { placing, simulatedState, inDisabledControl, inControl, enclosingGates };
}

function setWalkAmbients(ambients: WalkAmbients): void {
  walkState.placing = ambients.placing;
  walkState.simulatedState = ambients.simulatedState;
  walkState.inDisabledControl = ambients.inDisabledControl;
  walkState.inControl = ambients.inControl;
  walkState.enclosingGates = ambients.enclosingGates;
}

/**
 * What the funnel writes on the element a node lowered to (the C# `WebLoweringVisitor.Decorate`
 * twin). A function of its own, apart from the dispatch, for the one place that builds a node's
 * element without dispatching the node: a container placing an AdaptiveNode's arms itself
 * (`placeChild`), whose wrapper is still that node's element and carries its key, bookmark, origin.
 */
function decorate(node: VisualNodeValue, lowered: HtmlNode | null): HtmlNode | null {
  // A node's Key is its identity among siblings — the same one property Photon reads into a
  // keyed path segment — and here it becomes the reconciler's key, so a keyed row that moved
  // from the third position to the first is a MOVED row, not a rewritten one, and the focus,
  // the hover and the scroll state on its element move with it. The C# twin
  // (WebRealizer.LowerNode) writes the same field; SSR emits no attribute for it.
  const keyed = node as { key?: string | null };
  if (lowered && keyed.key) lowered.key = keyed.key;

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
    const room = atomizeEntries({ 'scroll-margin-top': 'var(--eq-anchor-offset, 0px)' });
    if (room.class) {
      const existing = lowered.attributes['class'];
      lowered.attributes['class'] = existing ? `${existing} ${room.class}` : room.class;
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
  return strategy.lower(node as never, context, horizontalAxis, path);
}

// ---- the table: one strategy per node kind ----------------------------------------------------------

/**
 * Each node kind's interface in `nodes.ts`. A kind with no key is a type error where `NodeOfKind` indexes it, and
 * one whose interface names another kind is one in `NodeKindsAgree`, so the table below is typed over the very
 * kinds the vocabulary declares.
 */
interface NodeOfKindMap {
  adaptive: AdaptiveNodeValue;
  adjustable: AdjustableNode;
  anchored: AnchoredNode;
  box: BoxNode;
  cameraPreview: CameraPreviewNode;
  canvas: CanvasNodeValue;
  codeSurface: CodeSurfaceNode;
  column: FlexNodeValue;
  component: ComponentNode;
  contextTarget: ContextTargetNode;
  customMultiChildLayout: CustomMultiChildLayoutValue;
  customSingleChildLayout: CustomSingleChildLayoutValue;
  descriptionPart: DescriptionPartNode;
  dragDismiss: DragDismissNode;
  dragItem: DragItemNode;
  draggable: DraggableNode;
  drawing: DrawingNode;
  dropTarget: DropTargetNode;
  dropZone: DropZoneNode;
  excludeSemantics: ExcludeSemanticsNode;
  flexible: FlexibleNode;
  grid: GridNode;
  group: GroupNode;
  hoverable: HoverableNode;
  icon: IconNode;
  image: ImageNode;
  inFlow: InFlowNode;
  inView: InViewNode;
  inherited: InheritedNode;
  labelPart: LabelPartNode;
  layoutBuilder: LayoutBuilderValue;
  layoutId: LayoutIdValue;
  link: LinkNode;
  listener: ListenerNode;
  liveRegion: LiveRegionNode;
  loopMotion: LoopMotionNode;
  mergeSemantics: MergeSemanticsNode;
  navigable: NavigableNode;
  opacityMask: OpacityMaskNode;
  overlay: OverlayNode;
  pinned: PinnedNode;
  positioned: PositionedNode;
  presence: PresenceNode;
  pressable: PressableNode;
  progress: ProgressNode;
  rawGestureDetector: RawGestureDetectorNode;
  row: FlexNodeValue;
  safeArea: SafeAreaNode;
  scrollView: ScrollViewNode;
  semantics: SemanticsNode;
  sheetSurface: SheetSurfaceNode;
  shortcut: ShortcutNode;
  simulated: SimulatedNode;
  sortable: SortableNode;
  sortableItem: SortableItemNode;
  spacer: SpacerNode;
  spinner: SpinnerNode;
  stack: StackNode;
  tableViewCell: TableViewCellNode;
  tableViewport: TableViewportNode;
  text: TextNode;
  textEntry: TextEntryNode;
  vector: VectorNode;
  webFrame: WebFrameNode;
}

/** The node a kind's strategy lowers. */
type NodeOfKind<K extends NodeKind> = NodeOfKindMap[K];

type MustBeTrue<T extends true> = T;

/** True only while every kind's interface in `NodeOfKindMap` declares that kind (`nodeKind: 'box'`). */
export type NodeKindsAgree = MustBeTrue<{ [K in NodeKind]: K extends NodeOfKind<K>['nodeKind'] ? true : false }[NodeKind]>;

/**
 * How one kind of node is lowered (C# twin: the kind's `Visit` of `WebLoweringVisitor`). `lower` writes the node's
 * element, and `settle`, for the kinds the naming walk (#1916) has something to say about, says what the node is to
 * the parts lowered under it: a part waits for the nameable it reaches; a container that names itself, or a nameable
 * control, takes the parts inside it; a layer that is no dialog drops them. A kind with no `settle` hands them the one
 * candidate control it holds, or leaves them to the node above (`otherLowered`).
 */
interface LoweringStrategy<K extends NodeKind> {
  lower: (node: NodeOfKind<K>, context: LoweringContext, horizontalAxis: boolean | null, path: string) => HtmlNode | null;
  settle?: (node: NodeOfKind<K>, lowered: HtmlNode, mark: PartsMark, path: string) => void;
}

const flexStrategy: LoweringStrategy<'row' | 'column'> = {
  lower: (node, context, _horizontalAxis, path) => lowerFlex(node, context, path),
};

const partStrategy = (own: boolean): LoweringStrategy<'labelPart' | 'descriptionPart'> => ({
  lower: (node, context, _horizontalAxis, path) => lowerPart(node, context, path),
  settle: (node, lowered, mark, path) =>
    own
      ? partLowered(mark, false, lowered, `eq-label-${pathScope(path)}`, (node as LabelPartNode).namesContainer === true)
      : partLowered(mark, true, lowered, `eq-desc-${pathScope(path)}`, false),
});

/** A container that names itself, or a node that holds one (a group, a live region). */
const containerSettle = (_node: unknown, lowered: HtmlNode, mark: PartsMark): void => containerLowered(mark, lowered);

/**
 * Every kind the vocabulary declares, or `tsc` fails naming the one with no entry: the browser's half of "one door per
 * node", which was the `assertNever` of a switch (docs/VOCABULARY-DISPATCH-PLAN.md). The C# realizers get the same
 * guarantee from a visitor, which the client cannot have because class names do not survive bundling.
 */
const STRATEGIES = {
  box: { lower: (node, context, _horizontalAxis, path) => lowerBox(node, context, path) },
  row: flexStrategy,
  column: flexStrategy,
  text: { lower: (node, context) => lowerText(node, context) },
  textEntry: {
    lower: (node, context) => lowerTextEntry(node, context),
    settle: (node, lowered, mark) => controlLowered(mark, textControlOf(lowered) ?? lowered, !!node.label),
  },
  overlay: {
    lower: (node, context, _horizontalAxis, path) => lowerOverlay(node, context, path),
    settle: (node, lowered, mark) => {
      if (node.modal !== false && node.open !== false) containerLowered(mark, lowered);
      else boundaryLowered(mark);
    },
  },
  pressable: {
    lower: (node, context, _horizontalAxis, path) => lowerPressable(node, context, path),
    settle: (node, lowered, mark) => {
      const role = node.role;
      if (role === 'checkbox' || role === 'radio' || role === 'switch') controlLowered(mark, lowered, !!node.label);
      else otherLowered(mark, node.nodeKind);
    },
  },
  flexible: { lower: (node, context, horizontalAxis, path) => lowerFlexible(node, context, horizontalAxis, path) },
  spacer: { lower: (node, _context, horizontalAxis) => lowerSpacer(node, horizontalAxis) },
  sheetSurface: { lower: (node, context, horizontalAxis, path) => lowerSheetSurface(node, context, horizontalAxis, path) },
  scrollView: { lower: (node, context, horizontalAxis, path) => lowerScrollView(node, context, horizontalAxis, path) },
  tableViewport: { lower: (node, context, _horizontalAxis, path) => lowerTableViewport(node, context, path) },
  // Outside a viewport a cell has nothing to be placed against: it is its child (C# twin).
  tableViewCell: { lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') },
  loopMotion: { lower: (node, context, _horizontalAxis, path) => lowerLoopMotion(node, context, path) },
  presence: { lower: (node, context, horizontalAxis, path) => lowerPresence(node, context, horizontalAxis, path) },
  dragDismiss: { lower: (node, context, horizontalAxis, path) => lowerDragDismiss(node, context, horizontalAxis, path) },
  draggable: { lower: (node, context, horizontalAxis, path) => lowerDraggable(node, context, horizontalAxis, path) },
  link: { lower: (node, context, _horizontalAxis, path) => lowerLink(node, context, path) },
  cameraPreview: { lower: (node) => lowerCameraPreview(node) },
  webFrame: { lower: (node, context) => lowerWebFrame(node, context) },
  codeSurface: { lower: (node, context, _horizontalAxis, path) => lowerCodeSurface(node, context, path) },
  image: { lower: (node) => lowerImage(node) },
  icon: { lower: (node, context) => lowerIcon(node, context) },
  // C# twin: a vector IS an icon free of the §07 size whitelist, and free of the square box.
  vector: {
    lower: (node) =>
      lowerGlyph(node.glyph, node.size, node.height ?? node.size, node.color ?? null, node.label ?? null),
  },
  // C# twin (W3): the app's own shapes as inline SVG, in call order.
  canvas: { lower: (node, context) => lowerCanvas(node, context) },
  // C# twin (#1555): the builder's box, empty until the browser has measured the room it is given.
  layoutBuilder: { lower: (node, context, _horizontalAxis, path) => lowerLayoutBuilder(node, context, path) },
  // C# twin (#1556): the children in wrappers at the box's origin, placed after the pass by the app's delegate.
  customMultiChildLayout: {
    lower: (node, context, _horizontalAxis, path) =>
      lowerCustomLayout(node, node.delegate, node.children ?? [], context, path),
  },
  customSingleChildLayout: {
    lower: (node, context, _horizontalAxis, path) =>
      lowerCustomLayout(node, node.multiChildDelegate, [node.laidOutChild], context, path),
  },
  // Outside a custom layout an id says nothing, and the node is its child's.
  layoutId: { lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') },
  // C# twin: artwork stays VECTOR in the DOM — one <path> per shape, the paint the file chose.
  drawing: { lower: (node) => lowerDrawing(node) },
  spinner: { lower: (node) => lowerSpinner(node) },
  stack: { lower: (node, context, _horizontalAxis, path) => lowerStack(node, context, path) },
  grid: { lower: (node, context, _horizontalAxis, path) => lowerGrid(node, context, path) },
  adaptive: {
    // A container placing it waits for it with a rule, and it is placed like one written in the container; a
    // parent with no rule of its own for a direct child has it lowered as asked, on the same axis (a flex, a grid
    // and a stack place their children themselves).
    lower: (node, context, horizontalAxis, path) => {
      const rule = walkState.placing;
      if (rule) {
        walkState.placing = null;
        return lowerAdaptive(node, path, (arm, armPath) => placeChild(arm, armPath, context, rule), context);
      }
      return lowerAdaptive(node, path, (arm, armPath) => lowerNode(arm, context, horizontalAxis, armPath), context);
    },
  },
  shortcut: { lower: (node, context, horizontalAxis, path) => lowerShortcut(node, context, horizontalAxis, path) },
  pinned: { lower: (node, context, _horizontalAxis, path) => lowerPinned(node, context, path) },
  safeArea: { lower: (node, context, _horizontalAxis, path) => lowerSafeArea(node, context, path) },
  anchored: {
    lower: (node, context, _horizontalAxis, path) => lowerAnchored(node, context, path),
    // A combobox: the trigger a listbox hangs from, whose element took the role when the node was lowered (C# twin,
    // #2061). A text entry at the anchor is named through the entry, and is a control already.
    settle: (node, lowered, mark) => {
      const combobox = node.panelRole === 'listbox' && node.anchor.nodeKind === 'pressable' ? comboboxOf(lowered) : null;
      if (combobox) controlLowered(mark, combobox, !!(node.anchor as PressableNode).label);
      else otherLowered(mark, node.nodeKind);
    },
  },
  adjustable: {
    lower: (node, context, _horizontalAxis, path) => lowerAdjustable(node, context, path),
    // A radio group is named as a field is, by the one part beside it, its heading (#1607).
    settle: (node, lowered, mark) => {
      if (node.role === 'radiogroup') controlLowered(mark, lowered, !!node.label);
      else otherLowered(mark, node.nodeKind);
    },
  },
  progress: { lower: (node, context, _horizontalAxis, path) => lowerProgress(node, context, path) },
  liveRegion: {
    lower: (node, context, _horizontalAxis, path) => lowerLiveRegion(node, context, path),
    settle: containerSettle,
  },
  group: {
    lower: (node, context, _horizontalAxis, path) => lowerGroup(node, context, path),
    settle: containerSettle,
  },
  mergeSemantics: { lower: (node, context, _horizontalAxis, path) => lowerMergeSemantics(node, context, path) },
  excludeSemantics: { lower: (node, context, _horizontalAxis, path) => lowerExcludeSemantics(node, context, path) },
  labelPart: partStrategy(true),
  descriptionPart: partStrategy(false),
  semantics: { lower: (node, context, _horizontalAxis, path) => lowerSemantics(node, context, path) },
  navigable: { lower: (node, context, _horizontalAxis, path) => lowerNavigable(node, context, path) },
  hoverable: { lower: (node, context, _horizontalAxis, path) => lowerHoverable(node, context, path) },
  dropTarget: { lower: (node, context, _horizontalAxis, path) => lowerDropTarget(node, context, path) },
  contextTarget: { lower: (node, context, _horizontalAxis, path) => lowerContextTarget(node, context, path) },
  listener: { lower: (node, context, _horizontalAxis, path) => lowerListener(node, context, path) },
  rawGestureDetector: { lower: (node, context, _horizontalAxis, path) => lowerRawGestureDetector(node, context, path) },
  sortable: { lower: (node, context, horizontalAxis, path) => lowerSortable(node, context, horizontalAxis, path) },
  sortableItem: { lower: (node, context, horizontalAxis, path) => lowerSortableItem(node, context, horizontalAxis, path) },
  dropZone: { lower: (node, context, horizontalAxis, path) => lowerDropZone(node, context, horizontalAxis, path) },
  dragItem: { lower: (node, context, horizontalAxis, path) => lowerDragItem(node, context, horizontalAxis, path) },
  simulated: { lower: (node, context, horizontalAxis, path) => lowerSimulated(node, context, horizontalAxis, path) },
  opacityMask: { lower: (node, context, _horizontalAxis, path) => lowerOpacityMask(node, context, path) },
  inFlow: { lower: (node, context, horizontalAxis, path) => lowerInFlow(node, context, horizontalAxis, path) },
  // An inherited component holds a value for its subtree and draws nothing of its own: every pass
  // draws its child as if it were not there (the C# `WebLoweringVisitor`). Who depends on its value
  // is the element engine's to track, which drives the browser from E3b.
  inherited: { lower: (node, context, horizontalAxis, path) => lowerInherited(node, context, horizontalAxis, path) },
  inView: { lower: (node, context, horizontalAxis, path) => lowerInView(node, context, horizontalAxis, path) },
  // Outside a Stack there is no anchor frame — degrade to the child (parity with the realizers).
  positioned: { lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') },
  component: {
    lower: (node, context, horizontalAxis, path) => {
      // A FRAME OF A LIVE TREE built it already, through the owner's boundary and with the server's
      // data in front of it, with the instance its position keeps (C# `Visit(UiComponent)` with a
      // frame). What it built is lowered as it stands, one step down (path/~), a step the scope of a
      // grid's ids reads past (pathScope).
      // Inside its position, so a component found there is the one the engine placed below this
      // one, even when it is this same instance again (C# twin, #1544).
      const frame = frameOf(context);
      const { built, position } = frame.at(node);
      if (!built) return null;
      return frame.within(position, () =>
        lowerNode(built as unknown as VisualNodeValue, context, horizontalAxis, path + '/~'),
      );
    },
  },
} satisfies { [K in NodeKind]: LoweringStrategy<K> };

/**
 * A strategy as the walk calls it, once the node's kind has picked it. The table above is what proves each one takes
 * the node of its own kind; the walk holds only a kind it read off the node, so it hands the node over as `never`.
 */
interface PickedStrategy {
  lower: (node: never, context: LoweringContext, horizontalAxis: boolean | null, path: string) => HtmlNode | null;
  settle?: (node: never, lowered: HtmlNode, mark: PartsMark, path: string) => void;
}

const strategies = new Map<string, PickedStrategy>(Object.entries(STRATEGIES));

/** The strategy of a kind, or undefined for a string that is none the vocabulary declares. */
function strategyOf(kind: string): PickedStrategy | undefined {
  return strategies.get(kind);
}

function element(tag: string, style: StyleEntries, children: HtmlNode[] = []): HtmlNode {
  return {
    tag,
    attributes: atomicAttrs(style),
    events: {},
    children,
  };
}

/**
 * STYLE-SEMANTICS-PLAN §2: regular declarations become sorted atomic classes (rules memoized in the
 * registry); only the custom-property tail stays inline. `semanticClass` (eq-type-*, eq-spinner…)
 * goes FIRST — the same merge order the C# AtomizeTree uses, so hydration compares equal strings.
 */
function atomicAttrs(style: StyleEntries, semanticClass?: string): Record<string, string> {
  const atomized = atomizeEntries(style);
  const cls = semanticClass
    ? atomized.class
      ? `${semanticClass} ${atomized.class}`
      : semanticClass
    : atomized.class;
  const attributes: Record<string, string> = {};
  if (cls) attributes['class'] = cls;
  if (atomized.style) attributes['style'] = atomized.style;
  return attributes;
}

/** Prepend a semantic class to an already-atomized element (the post-element() assignment sites). */
function prependClass(node: HtmlNode, semanticClass: string): void {
  const existing = node.attributes['class'];
  node.attributes['class'] = existing ? `${semanticClass} ${existing}` : semanticClass;
}

/** Spec §06 mirror: enter motion — NO wrapper; the mount-playing animation class rides the lowered
 * child's own root (identical DOM to the C# SSR realizer, so hydration adopts it untouched). */
function lowerPresence(
  node: PresenceNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  const slide = node.enter === 'slideUp';
  prependClass(child, slide ? 'eq-presence-slideup' : 'eq-presence-fade');
  // The EXIT marker — the reconciler defers this element's removal while the reverse plays.
  child.attributes['data-eq-exit'] = slide ? 'slideup' : 'fade';
  return child;
}

/** Navigation mirror: a real <a href> (the SPA router intercepts internal clicks) with UA chrome
 * neutralized by the generated .eq-link — the child owns all visuals (the Pressable contract). */
/**
 * The editable code surface. The child renders the lines and every mark under them — the active
 * line, the matches, the selection; this wraps them, paints the one mark that blinks (the caret) on
 * top of all of it, and holds the INPUT the keyboard types into.
 * <p>
 * Nothing about what a key or a click MEANS is decided here, and no column is turned into pixels:
 * the model (`ICodeSurfaceModel`, transpiled from the same C# the native host drives) answers both.
 * This file only turns DOM events into the arguments the model takes and paints the rectangles it
 * hands back.
 * </p>
 * <p>
 * TEXT comes through a textarea at the caret, never from `keydown`. A dead key (´ then a), an input
 * method's candidates, AltGr on a European layout, a phone's soft keyboard, dictation, the emoji
 * picker: each delivers its text as INPUT, and a surface that read characters off `keydown` lost
 * every one of them. So `keydown` carries only what the keymap claims as a command, and everything
 * else is left to become the `beforeinput`, the composition or the paste it really is. The textarea
 * holds nothing: what reaches it is taken out as an edit of the document.
 * </p>
 */
function lowerCodeSurface(node: CodeSurfaceNode, context: LoweringContext, path: string): HtmlNode {
  const model = node.model;
  // ATOMISED, like every other node, with the SAME declarations the C# arm gives it (the web
  // realizer's LowerCodeSurface), so the two sides write one shape. The server builds this surface
  // on widths it cannot measure, so its component is marked and drawn again here at hydration, but
  // a client string beside a server class would still be the mismatch the atomizer exists to
  // prevent. `user-select: none` because a drag here extends the MODEL's selection, and the
  // browser's own text sweep would paint over the band the component draws.
  const surface = element(
    'div',
    {
      'pointer-events': 'auto',
      position: 'relative',
      outline: 'none',
      // pre: token runs carry REAL spaces between words — HTML would collapse them.
      'white-space': 'pre',
      'user-select': 'none',
      '-webkit-user-select': 'none',
      // The beam, as over any field: the browser shows one over text it can select, and this text
      // is no longer the browser's to select, so without it the pointer stayed an arrow.
      cursor: 'text',
    },
    [],
  );
  prependClass(surface, 'eq-code-surface');
  // Code reads left to right in every language, and its carets and its door stand at physical x (C# twin, #1568).
  surface.attributes['dir'] = 'ltr';
  // The surface's identity across rebuilds: its position's id, which it keeps while it lives and no
  // other node is ever given. Anything that has to find it AFTER the render (see revealCaret)
  // resolves by this, never by a reference.
  const position = positionOf(context.frame, node);
  const id = String(position.id);
  const state = nodeStateFor(position, CodeSurfaceState);
  state.id = id;
  surface.attributes['data-eq-code'] = id;

  // Its text is the door's value (#1333, C# twin: LowerCodeSurface), so what it draws is out of the
  // reading order: a reader heard an empty field and then the code as lines of their own.
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) {
    child.attributes['aria-hidden'] = 'true';
    // The child keeps its layers (the mark layer under the lines among them) inside a stacking
    // context of its OWN. A code block that carries a decoration draws it on a Stack whose layers
    // take a z-index, and those climbed over the caret painted after the child: the caret vanished
    // at the end of every line ending in `)`, `{` or `}`, because bracket matching decorates the pair
    // the moment the caret touches one (defect 18, docs/CODE-EDITOR-PLAN.md).
    mergeAtomicDeclaration(child, 'isolation', 'isolate');
    surface.children.push(child);
  }

  // The caret, on top of everything the child drew. Its ink comes from the NODE — an editor on an
  // inverse slab writes with an ink of its own, and the page theme's would vanish into the slab.
  const theme = getPhotonTheme();
  const caretInk = tokenValue(node.caretColor ?? theme.textPrimary);
  for (const caret of model.carets) {
    surface.children.push(
      mark(caret.x, caret.y, caret.width, caret.height, 'eq-code-caret', caretInk, 0),
    );
  }

  // THE INPUT, at the primary caret: an input method opens its candidate window where the text
  // will land, and a phone raises its keyboard for it.
  const primary = model.carets[0];
  const input: HtmlNode = {
    tag: 'textarea',
    attributes: {
      class: 'eq-code-input',
      style: primary
        ? `left:${px(primary.x)};top:${px(primary.y)};height:${px(primary.height)};`
        : 'left:0;top:0;',
      autocomplete: 'off',
      autocorrect: 'off',
      autocapitalize: 'off',
      spellcheck: 'false',
      'aria-multiline': 'true',
    },
    events: {},
    children: [],
  };
  if (node.label) input.attributes['aria-label'] = node.label;
  if (node.autofocus) {
    input.attributes['autofocus'] = '';
    // A textarea mounted after the page loaded never gets the browser's parse-time autofocus.
    input.events[MOUNTED_HOOK] = ((element: HTMLElement) =>
      element.focus({ preventScroll: true })) as unknown as EventHandler;
  }
  // Keyed, so it is always the same element whatever stands around it: matched by place among the
  // carets before it and the notes after, a press that added carets while a note appeared matched it
  // with a new caret's mark, and the input made anew in its place left the keyboard on the page (#1012).
  input.key = `${id}/input`;
  // The door holds what a reader hears the surface hold (#1333): the field and its text are one thing.
  // Written as the textarea's content, as the server writes it; the live value and the selection are
  // kept in step with the model after each render (readAfterRender).
  const reading = model.reading;
  if (reading.text.length > 0) input.children = [textLeaf(reading.text)];
  // Invalid, and why (#1078, C# twin: LowerCodeSurface): a state, and the description a text entry's twin
  // gives, hidden, named by the door's aria-describedby and present from the first paint, so a description
  // that appears changes attributes rather than the surface's shape. The component that shows the words
  // announces them itself. Keyed beside the door, as the door is.
  if (node.invalid === true) input.attributes['aria-invalid'] = 'true';
  const description = element('span', {});
  prependClass(description, 'eq-desc');
  description.attributes['hidden'] = '';
  description.key = `${id}/description`;
  if (node.description) {
    const descriptionId = `eq-desc-${hashDeclaration(node.description)}`;
    description.attributes['id'] = descriptionId;
    description.children.push(textLeaf(node.description));
    input.attributes['aria-describedby'] = descriptionId;
  }
  surface.children.push(input, description);

  // What the surface EXPLAINS (C# twin: LowerCodeSurface): each note over the code and the caret, at
  // its start and top in the surface's coordinates. A note takes the pointer: a press on it is its own,
  // never the code's under it and never the keyboard's leaving the input, and a pointer moving over it
  // reaches no model, so the card being read stays open. Its prose wraps: the surface's `pre` keeps the
  // spaces of the code's token runs, and a card's message is not one (the list's documentation below
  // neither), so a text of many lines inherited a line it could not leave.
  (node.notes ?? []).forEach((note, at) => {
    const positioned = note as PositionedNode;
    const explained = lowerNode(positioned.child, context, null, `${path}/note/${at}`);
    if (!explained) return;
    const wrapper = element(
      'div',
      {
        position: 'absolute',
        left: px(positioned.start ?? 0),
        top: px(positioned.top ?? 0),
        'white-space': 'normal',
      },
      [explained],
    );
    prependClass(wrapper, 'eq-code-note');
    const own = ((event: Event) => {
      event.stopPropagation();
      if (event.type === 'mousedown') event.preventDefault();
    }) as unknown as EventHandler;
    wrapper.events['pointerdown'] = own;
    wrapper.events['mousedown'] = own;
    wrapper.events['pointermove'] = own;
    surface.children.push(wrapper);
  });

  // What the surface OFFERS at its caret (C# twin: LowerCodeSurface): over the code and the caret, at
  // its origin in the surface's coordinates, as the input's listbox. The rows are options, numbered
  // as an Anchored listbox numbers its rows, and the input names the list and points at the one the
  // keyboard is on. A press on the list is the list's: it never reaches the code under it, which
  // would move the caret, and never takes the keyboard from the input.
  if (node.options) {
    const offered = lowerNode(node.options, context, null, path + '/1');
    if (offered) {
      const listId = `eq-options-${id}`;
      const origin = node.optionsOrigin ?? { x: 0, y: 0 };
      const list = element(
        'div',
        { position: 'absolute', left: px(origin.x), top: px(origin.y), 'white-space': 'normal' },
        [offered],
      );
      list.attributes['role'] = 'listbox';
      list.attributes['id'] = listId;
      numberItemRows(list, listId, { next: 0 });
      const keep = ((event: Event) => {
        event.stopPropagation();
        if (event.type === 'mousedown') event.preventDefault();
      }) as unknown as EventHandler;
      list.events['pointerdown'] = keep;
      list.events['mousedown'] = keep;
      // …and a pointer moving over the list is over the list, not over the code it hides.
      list.events['pointermove'] = keep;
      // No aria-expanded: ARIA allows it on a combobox and not on the textbox a textarea is, and
      // the list it controls and the option it points at already say that one is showing.
      input.attributes['aria-autocomplete'] = 'list';
      input.attributes['aria-controls'] = listId;
      const highlighted = node.highlightedOption ?? -1;
      if (highlighted >= 0) input.attributes['aria-activedescendant'] = `${listId}-${highlighted}`;
      surface.children.push(list);
    }
  }

  if (typeof document === 'undefined') return surface; // SSR: the marks are enough

  // A caret the model MOVED since the last render is brought into view — by a key, a command, a
  // find stepping to a match. The first render of a surface moves nothing: it is where it opened. A
  // surface that takes another's place is a first render too: what was revealed is its position's.
  const revealed = state.revealed;
  state.revealed = model.revealVersion;
  if (revealed !== undefined && revealed !== model.revealVersion) revealCaret(id);

  // The model ASKED for the keyboard (C# twin: PhotonHost.AdoptFocusRequests): an IDE after a file
  // opens, the editor's own find bar as it closes. Remembered per model and counted from 0, so a
  // request made before the surface was first drawn is honoured when it is, and one already honoured
  // is not honoured again when the surface is drawn once more.
  if ((focusedVersions.get(model) ?? 0) !== model.focusVersion) {
    focusedVersions.set(model, model.focusVersion);
    focusSurface(id);
  }

  readAfterRender('data-eq-code', id, model, reading);

  const changed = () => node.onChanged?.();
  // Copy and Cut run through the browser's copy event on whatever key the editor binds them to.
  openTextDoor(input, model, changed, surfaceClipboardOf(model), () => false);

  // THE POINTER AT REST, and what it holds (C# twin: PhotonHost's hover of a code surface, #1084). The pointer
  // reads its modifiers as the keys do, ⌘ and ⌃ apart on a Mac, and a modifier key pressed or released with
  // the pointer at rest, wherever the keyboard is, is a hover again at the same place on the page (see
  // watchCodeModifiers): the model hears no key released, and the link ⌘ shows over a name goes with the key.
  // The pointer looks as the model answers, after every render too, so a link that arrives with the pointer
  // still shows the hand.
  const convention = keyboardConvention();
  watchCodeModifiers(convention);
  if (resting?.model === model) showCursorAfterRender(resting);

  // The pointer's whole life goes to the model: the press, every move while it is held — which is
  // what draws a selection — and the release. CAPTURED on the press, so a drag that leaves the
  // surface keeps reporting until the button comes up, the way a selection drag does everywhere.
  const local = (event: MouseEvent) => {
    const box = (event.currentTarget as HTMLElement).getBoundingClientRect();
    return { x: event.clientX - box.left, y: event.clientY - box.top };
  };
  // The keyboard goes to the surface's input, WITHOUT the scroll `focus()` does by default: the
  // surface is taller than its viewport, so the browser scrolled the page to bring its top into
  // view on every press — measured: 78px on the first click of a double click, which put the second
  // click on another line and selected the wrong word.
  const focusInput = (event: MouseEvent) =>
    ((event.currentTarget as HTMLElement).querySelector('.eq-code-input') as HTMLElement | null)?.focus(
      { preventScroll: true },
    );
  // THE PRESS. A mouse's press is read from `mousedown`, because that is the only event that
  // carries the platform's click count: Chrome reports `detail: 0` on every `pointerdown`, measured,
  // so a surface that counted clicks there never saw a double click — the word and the line were
  // never selectable here. A finger or a pen has no click count to lose, and its compatibility
  // `mousedown` arrives only AFTER the touch ended, so for those the press is the `pointerdown`.
  // The capture is taken on the `pointerdown` either way, since it names the pointer to capture.
  let pressedBy = 'mouse';
  // A PRESSABLE drawn inside the surface takes its own press, as it does on Photon, where a press goes
  // to what is drawn on top: a diff's folded run opens on a press on its row. The surface captured
  // the pointer on every press, so the release went to the surface and the row's click never came.
  const onPressable = (event: Event) => {
    const surfaceElement = event.currentTarget as HTMLElement | null;
    const pressed = (event.target as Element | null)?.closest?.('button, [role="button"]');
    return pressed != null && pressed !== surfaceElement && surfaceElement?.contains?.(pressed) === true;
  };
  const press = (event: MouseEvent, clicks: number) => {
    // A press is no pointer at rest: ⌘ pressed during the drag it starts follows no link.
    if (resting?.model === model) resting = null;
    model.handlePointer('down', local(event), doorModifiers(event, convention), clicks);
    changed();
  };
  surface.events['pointerdown'] = ((event: PointerEvent) => {
    if (onPressable(event)) return;
    pressedBy = event.pointerType || 'mouse';
    (event.currentTarget as HTMLElement).setPointerCapture?.(event.pointerId);
    if (pressedBy !== 'mouse') {
      focusInput(event);
      press(event, 1);
    }
  }) as unknown as EventHandler;
  surface.events['mousedown'] = ((event: MouseEvent) => {
    if (onPressable(event)) return;
    // Cancelled, whoever pressed: the browser's own reaction to a press is to move the focus to what
    // was pressed — the code's text, which cannot hold it — and that took it from the input the
    // keyboard types into, the moment it had been given.
    event.preventDefault();
    if (pressedBy !== 'mouse') return;
    focusInput(event);
    // The platform counts the clicks — its double-click interval is a system setting, never ours.
    press(event, event.detail > 0 ? event.detail : 1);
  }) as unknown as EventHandler;
  surface.events['pointermove'] = ((event: PointerEvent) => {
    // Only the primary button HELD moves the selection, and only a pointer with NO button held passing
    // over the code is a hover, which the model waits on to explain what it rests on (C# twin:
    // PhotonHost.PointerMove): one dragged with another button rests on nothing. A finger has no hover:
    // it moves only while it presses.
    if (event.buttons === 0) {
      if (event.pointerType === 'touch') return;
      // Over a pressable drawn inside the surface, the pointer is the pressable's, as a press there is:
      // the code under it hears that the pointer left it (C# twin: PhotonHost.HoverCode).
      const phase = onPressable(event) ? 'exit' : 'hover';
      const at = local(event);
      const held = doorModifiers(event, convention);
      const element = event.currentTarget as HTMLElement;
      if (phase === 'hover') {
        resting = { model, element, id, clientX: event.clientX, clientY: event.clientY, modifiers: held, changed };
      } else if (resting?.model === model) resting = null;
      if (model.handlePointer(phase, at, held, 0)) changed();
      element.style.cursor = cssCursor(model.cursorAt(at));
      return;
    }
    if ((event.buttons & 1) === 0) return;
    if (model.handlePointer('move', local(event), doorModifiers(event, convention), 1)) changed();
  }) as unknown as EventHandler;
  surface.events['pointerleave'] = ((event: PointerEvent) => {
    if (resting?.model === model) resting = null;
    if (model.handlePointer('exit', local(event), doorModifiers(event, convention), 0)) changed();
  }) as unknown as EventHandler;
  surface.events['pointerup'] = ((event: PointerEvent) => {
    const element = event.currentTarget as HTMLElement;
    element.releasePointerCapture?.(event.pointerId);
    const at = local(event);
    const held = doorModifiers(event, convention);
    if (model.handlePointer('up', at, held, 1)) changed();
    // A mouse released over the code rests where it was released (C# twin: PhotonHost.PressUp): a modifier
    // changed next, with no move, is heard there, and the pointer looks as the model answers there now.
    if (event.pointerType === 'touch') return;
    const box = element.getBoundingClientRect();
    if (at.x < 0 || at.y < 0 || at.x > box.width || at.y > box.height) return;
    resting = { model, element, id, clientX: event.clientX, clientY: event.clientY, modifiers: held, changed };
    element.style.cursor = cssCursor(model.cursorAt(at));
  }) as unknown as EventHandler;

  return surface;
}

/**
 * The model a TEXT DOOR feeds (C# twins: `ICodeSurfaceModel`, `ISheetSurfaceModel`): what a key, some text,
 * a composition, the clipboard's events and focus are told, the same members on both surfaces.
 */
interface TextDoorModel {
  handleKey(key: string, modifiers: number, convention: KeyboardConventionValue, clipboard: unknown): boolean;
  handleText(text: string): boolean;
  setComposition(text: string): boolean;
  copyText(): string;
  cut(): string;
  paste(text: string): boolean;
  focusChanged(focused: boolean): void;
  claimsEscape(convention: KeyboardConventionValue): boolean;
}

/**
 * THE TEXT DOOR, one for every surface that keeps its text to itself: the code surface and the sheet
 * (D5 of docs/SPREADSHEET-PLAN.md). TEXT comes through the textarea, never from `keydown`: a dead key, an
 * input method's candidates, AltGr on a European layout, a phone's soft keyboard, dictation and the emoji
 * picker each deliver their text as INPUT, and a surface that read characters off `keydown` lost every one
 * of them. So `keydown` carries only what the model claims as a command, and everything else is left to
 * become the `beforeinput`, the composition or the paste it really is. The textarea holds nothing: what
 * reaches it is taken out as an edit of the model's document.
 * <p>
 * `clipboard` is what the model's copy keys write through (a code surface's binds Copy and Cut to keys an
 * app may move), or null to leave those keys to the browser's own copy, cut and paste events, as a sheet
 * does. `leftToBrowser` names keys the model is never handed: the browser's own, which a page must not
 * take (a sheet's F5 and reload chords). `modifiers` reads a key's modifiers, a Mac's Control apart from
 * its Command, as its shell does.
 * </p>
 */
function openTextDoor(
  input: HtmlNode,
  model: TextDoorModel,
  changed: () => void,
  clipboard: CodeSurfaceClipboard | null,
  leftToBrowser: (event: KeyboardEvent) => boolean,
  modifiers: (event: KeyboardEvent, convention: KeyboardConventionValue) => number = doorModifiers,
): void {
  const convention = keyboardConvention();
  const ime = compositionOf(model);

  input.events['keydown'] = ((event: KeyboardEvent) => {
    // An input method owns the keyboard while it composes: its keys build the composition, and
    // Enter, Escape and the arrows belong to its candidate window, not to the document.
    if (event.isComposing || event.keyCode === 229) return;
    if (leftToBrowser(event)) return;
    // Copy and Cut write through the browser's own copy event, on whatever key they are bound to; a
    // write it refused leaves the key to the browser. A paste on a key the browser pastes on waits for its
    // paste event, and on any other key reads through the Clipboard API (`CodeSurfaceClipboard`, #1028).
    // With no clipboard the copy keys are not the model's at all, and the browser's events carry them.
    if (clipboard) {
      clipboard.pasteAsked = false;
      clipboard.browserPastes = browserPastesOn(event, convention);
    }
    let claimed: boolean;
    try {
      claimed = model.handleKey(event.key, modifiers(event, convention), convention, clipboard);
    } catch (error) {
      if (!(error instanceof ClipboardRefused)) throw error;
      claimed = false;
    } finally {
      if (clipboard) clipboard.browserPastes = false;
    }
    if (claimed && clipboard?.pasteAsked) return;
    if (claimed) {
      event.preventDefault();
      changed();
    }
  }) as unknown as EventHandler;

  // What a binding of Escape around the surface asks before it fires (#1181; C# twin: PhotonHost.KeyDown,
  // which asks its code and sheet targets): the door keeps the key while its model would claim it, so a
  // dialog stays open over an open completion list or a cell being edited, and the keydown above takes it.
  // Asked of Escape alone: an app's own chord, ⌘K, answers before the door as it always has.
  input.events[TAKES_KEY_FIRST] = ((asked: CustomEvent<KeyboardEvent>) => {
    const key = asked.detail;
    if (key.key !== 'Escape' || key.shiftKey || key.altKey || key.ctrlKey || key.metaKey) return;
    if (model.claimsEscape(convention)) asked.preventDefault();
  }) as unknown as EventHandler;

  input.events['beforeinput'] = ((event: InputEvent) => {
    switch (event.inputType) {
      case 'insertText':
      case 'insertReplacementText':
        if (event.data && event.data === ime.committed) {
          // The commit, sent again as input: it is in the document already.
          ime.committed = null;
          event.preventDefault();
          return;
        }
        if (event.data) {
          model.handleText(event.data);
          // Text over an open composition REPLACES it, the platform's own rule, so this was its
          // commit, and compositionend has nothing left to do when it comes.
          if (ime.open) {
            ime.open = false;
            remember(ime, event.data);
          }
        }
        break;
      // A soft keyboard's Enter and Backspace arrive as INPUT, not as keys with names: Android
      // reports every key as "Unidentified" and says what it did here instead.
      case 'insertLineBreak':
      case 'insertParagraph':
        model.handleKey('Enter', 0, convention, null);
        break;
      case 'deleteContentBackward':
        model.handleKey('Backspace', 0, convention, null);
        break;
      case 'deleteContentForward':
        model.handleKey('Delete', 0, convention, null);
        break;
      case 'deleteWordBackward':
        model.handleKey('Backspace', wordModifier(convention), convention, null);
        break;
      case 'deleteWordForward':
        model.handleKey('Delete', wordModifier(convention), convention, null);
        break;
      // A composition's own steps cannot be cancelled and are not edits yet: the composition
      // events below turn them into the model's.
      case 'insertCompositionText':
        return;
      default:
        // Anything else — a paste the paste event already took, a drop, a format — would edit the
        // textarea into a state the document knows nothing about.
        break;
    }
    event.preventDefault();
    changed();
  }) as unknown as EventHandler;

  input.events['compositionupdate'] = ((event: CompositionEvent) => {
    ime.open = true;
    model.setComposition(event.data ?? '');
    changed();
  }) as unknown as EventHandler;
  input.events['compositionend'] = ((event: CompositionEvent) => {
    // Committed ONCE: an insertText may have committed it already (see beforeinput).
    if (ime.open) {
      ime.open = false;
      // The commit REPLACES the composition — or, with nothing to commit, it is cancelled.
      if (event.data) {
        model.handleText(event.data);
        remember(ime, event.data);
      } else model.setComposition('');
    }
    // What the input method left in the door is no part of the document: the render this asks for puts
    // the door's reading back (readAfterRender), rather than emptying it for a frame a reader would hear.
    changed();
  }) as unknown as EventHandler;

  input.events['paste'] = ((event: ClipboardEvent) => {
    event.preventDefault();
    const text = event.clipboardData?.getData('text/plain');
    // A Paste the key's command asked for waits for this event: it pastes what arrives, and tells the views.
    if (clipboard?.answer(text || null)) return;
    if (text && model.paste(text)) changed();
  }) as unknown as EventHandler;
  input.events['copy'] = ((event: ClipboardEvent) => {
    event.preventDefault();
    if (!event.clipboardData) return;
    // What a command's write was given, while one waits for this event; the selection otherwise. An
    // entry with nothing selected copies nothing, and the clipboard keeps what it held.
    const text = clipboard?.pending ?? model.copyText();
    if (!text) return;
    event.clipboardData.setData('text/plain', text);
    if (clipboard) clipboard.written = true;
  }) as unknown as EventHandler;
  input.events['cut'] = ((event: ClipboardEvent) => {
    event.preventDefault();
    // The copy reaches the clipboard before anything is deleted, the keymap's order: a write
    // that fails leaves the text where it was.
    if (!event.clipboardData) return;
    const text = model.copyText();
    if (!text) return;
    event.clipboardData.setData('text/plain', text);
    model.cut();
    changed();
  }) as unknown as EventHandler;

  input.events['focus'] = (() => {
    model.focusChanged(true);
    changed();
  }) as unknown as EventHandler;
  input.events['blur'] = (() => {
    // Leaving cancels a composition in the model, and closes it here with it.
    ime.open = false;
    model.focusChanged(false);
    changed();
  }) as unknown as EventHandler;
}

/**
 * What a code surface's position keeps between renders: the reveal version it was last rendered at
 * (see lowerCodeSurface), and its id, so that leaving lets go of a pointer resting over it.
 */
class CodeSurfaceState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  id = '';
  revealed: number | undefined = undefined;

  dispose(): void {
    if (resting?.id === this.id) resting = null;
  }
}

/**
 * Where the pointer rests over a code surface (#1084): its model, the element it rests over, the point on the
 * PAGE, and what it held. Kept on the page, not the surface, because the code scrolls under a pointer that
 * does not move: the point is read against the surface's box as it stands when a modifier changes. A press,
 * the pointer leaving or resting on something else takes it away (C# twin: PhotonHost._codeHoverAt).
 */
type CodeRest = {
  model: CodeSurfaceModelLike;
  element: HTMLElement;
  /** The surface's id, which finds it again when the render replaced its element. */
  id: string;
  clientX: number;
  clientY: number;
  modifiers: number;
  changed: () => void;
};
let resting: CodeRest | null = null;

/** Where `rest` falls on its surface now, or null when the surface is gone. */
function restingAt(rest: CodeRest): { x: number; y: number } | null {
  const element = rest.element.isConnected === false
    ? (typeof document === 'undefined' ? null : (document.querySelector(`[data-eq-code="${rest.id}"]`) as HTMLElement | null))
    : rest.element;
  if (!element) return null;
  rest.element = element;
  const box = element.getBoundingClientRect();
  return { x: rest.clientX - box.left, y: rest.clientY - box.top };
}

let watchingModifiers = false;

/**
 * ONE document-level listener for the modifier keys, installed lazily by the lowering and idempotent, as the
 * draggable controller is (C# twin: a shell's flagsChanged, which PhotonHost.ModifiersChanged hears whatever
 * holds the keyboard). A modifier pressed or released with the pointer at rest over a code surface hands its
 * model a hover again where the pointer stands; the window losing the keyboard releases them all, since the
 * key's release goes to another window.
 */
function watchCodeModifiers(convention: KeyboardConventionValue): void {
  if (watchingModifiers || typeof document === 'undefined') return;
  watchingModifiers = true;
  const heard = (held: number) => {
    const rest = resting;
    if (!rest || rest.modifiers === held) return;
    rest.modifiers = held;
    const at = restingAt(rest);
    if (!at) return;
    if (rest.model.handlePointer('hover', at, held, 0)) rest.changed();
  };
  const keyed = (event: KeyboardEvent) => {
    if (modifierKey(event.key)) heard(doorModifiers(event, convention));
  };
  // Captured, so the code's own keydown hears the key after the hover it changed.
  document.addEventListener('keydown', keyed, true);
  document.addEventListener('keyup', keyed, true);
  if (typeof window !== 'undefined') window.addEventListener('blur', () => heard(0));
}

/** Whether a key is a modifier alone, whose press or release changes what the pointer holds. */
function modifierKey(key: string): boolean {
  return key === 'Meta' || key === 'Control' || key === 'Shift' || key === 'Alt';
}

/**
 * Shows the pointer over the surface it rests on as its model answers, after the render that drew it (#1084):
 * a link that arrives with the pointer still is a hand without a move.
 */
function showCursorAfterRender(rest: CodeRest): void {
  const show = () => {
    if (resting !== rest) return;
    const at = restingAt(rest);
    if (at) rest.element.style.cursor = cssCursor(rest.model.cursorAt(at));
  };
  if (typeof requestAnimationFrame === 'function') requestAnimationFrame(show);
  if (typeof setTimeout === 'function') setTimeout(show, 48);
}

/**
 * Keeps a text door holding what a reader hears its surface hold, and its selection where the surface's
 * caret is (#1333, C# twins: the door's content in LowerCodeSurface and LowerSheetSurface). A textarea's content is only
 * its value until something edits it, and an input method does, so the value is written here as well;
 * the selection exists only on the live element. Moving it is what makes a reader say the line the caret
 * moved to, the way a native field's caret does.
 * <p>
 * After the render, as revealCaret runs, and by the surface's id, never by a captured element. Never while an input
 * method composes: moving the selection under it would cancel the composition.
 * </p>
 * <p>
 * Not under a finger: a phone's keyboard reads the text around its caret and composes, corrects and
 * replaces words in it, and the door hands the model what is typed, never which range a correction meant
 * to replace, so a door holding the text would have the keyboard rewrite words it had already written
 * (#1333). There the door holds nothing, as it always did.
 * </p>
 */
function readAfterRender(attribute: string, id: string, model: object, reading: TextReadingLike): void {
  if (typeof document === 'undefined') return;
  const read = () => {
    if (typeof document === 'undefined') return;
    const door = document.querySelector<HTMLTextAreaElement>(`[${attribute}="${id}"] textarea.eq-code-input`);
    if (!door || compositionOf(model).open) return;
    if (underAFinger()) {
      if (door.value !== '') door.value = '';
      return;
    }
    if (door.value !== reading.text) door.value = reading.text;
    const start = Math.min(reading.anchor, reading.focus);
    const end = Math.max(reading.anchor, reading.focus);
    const direction = reading.focus < reading.anchor ? 'backward' : 'forward';
    if (door.selectionStart !== start || door.selectionEnd !== end || door.selectionDirection !== direction) {
      door.setSelectionRange(start, end, direction);
    }
  };
  if (typeof requestAnimationFrame === 'function') requestAnimationFrame(() => requestAnimationFrame(read));
  if (typeof setTimeout === 'function') setTimeout(read, 48);
}

/** Whether the page's primary pointer is a finger, whose keyboard composes in the text around its caret. */
function underAFinger(): boolean {
  return typeof window !== 'undefined' && typeof window.matchMedia === 'function'
    && window.matchMedia('(pointer: coarse)').matches;
}

/** The focus request each code surface's MODEL was last given the keyboard for (see lowerCodeSurface). */
const focusedVersions = new WeakMap<object, number>();

/**
 * Where a text door's input method stands: whether a composition is open, and the text it
 * committed in this task. Kept by MODEL, because the model outlives every render and a closure
 * does not.
 * <p>
 * A composition is committed ONCE, by whichever of two signals comes first: compositionend, or an
 * insertText while it is open (text over marked text replaces it, the platform's own rule). The
 * spec sends only compositionend, and a browser that also sent the committed text as input, before
 * compositionend or right after it, had it put in twice. The commit is remembered until the next
 * task, as long as an echo of it can come: a person cannot type inside the task that committed.
 * </p>
 */
interface CompositionState {
  open: boolean;
  committed: string | null;
}

const compositions = new WeakMap<object, CompositionState>();

function compositionOf(model: object): CompositionState {
  let state = compositions.get(model);
  if (!state) compositions.set(model, (state = { open: false, committed: null }));
  return state;
}

function remember(state: CompositionState, text: string): void {
  state.committed = text;
  setTimeout(() => {
    if (state.committed === text) state.committed = null;
  }, 0);
}

/**
 * Which keyboard tradition this browser's user lives in (the C# `KeyboardConvention`): Apple's on a
 * Mac, an iPad or an iPhone, the standard one everywhere else. Asked of the platform the browser
 * reports — the one fact only the host has, and the one thing a model must never guess.
 */
function keyboardConvention(): 'apple' | 'standard' {
  if (typeof navigator === 'undefined') return 'standard';
  const platform =
    (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ??
    navigator.platform ??
    '';
  return /mac|iphone|ipad|ipod/i.test(platform) ? 'apple' : 'standard';
}

/** The clipboard each code surface's model hands its keymap, one per model, which every lowering of
 *  it shares: a write waits for the copy event the newest lowering's handler answers. */
const surfaceClipboards = new WeakMap<object, CodeSurfaceClipboard>();

function surfaceClipboardOf(model: object): CodeSurfaceClipboard {
  let clipboard = surfaceClipboards.get(model);
  if (clipboard === undefined) {
    clipboard = new CodeSurfaceClipboard();
    surfaceClipboards.set(model, clipboard);
  }
  return clipboard;
}

/** The modifier that makes a deletion take a word: ⌥ on Apple, Ctrl (Command there) elsewhere. */
function wordModifier(convention: 'apple' | 'standard'): number {
  return convention === 'apple' ? 2 : 4;
}

/**
 * Brings the caret back into the viewport after a key moved it.
 *
 * Arrowing off the bottom of a long file, or right along a line wider than the box, used to leave
 * the caret exactly where the arithmetic put it — outside the visible rectangle. You kept typing
 * into a place you could not see, and the only way back was the scrollbar.
 *
 * After the render, not during it: the key mutates the controller, the app re-renders, and only then
 * is there a caret element at the new position to scroll to. `nearest` on both axes scrolls the
 * least that works — an editor already fully in view does not drag the page with it.
 */
function revealCaret(id: string): void {
  // Scrolling is a courtesy; a keystroke is not. An environment that cannot schedule skips it.
  if (typeof document === 'undefined') return;

  const reveal = () => {
    // Checked again, HERE. The whole point of this callback is that it runs later, and later is
    // long enough for the document to be gone — a test environment torn down between files, a
    // frame delivered after teardown. A deferred callback that assumes its world outlived it
    // throws where nothing can catch it: two unhandled ReferenceErrors, in CI only.
    if (typeof document === 'undefined') return;
    // By ID, never by a captured element. The keystroke rebuilds the tree, so the surface the
    // handler ran on is a corpse by the time this runs — and scrollIntoView on a detached caret
    // succeeds silently, which is how this looked implemented and did nothing.
    const caret = document.querySelector(`[data-eq-code="${id}"] .eq-code-caret`);
    caret?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  };

  // AFTER the render, and the render is scheduled on an animation frame — so a microtask (or this
  // frame's) would look for a caret that has not moved yet, find the old one, and correctly decide
  // it is already on screen. The frame after the flush is the first one where the caret is where
  // the keystroke put it.
  //
  // BOTH routes, for the reason the render scheduler itself keeps both: a hidden or throttled tab
  // stops delivering frames, and the render still happens on the timeout backstop. Scheduling only
  // on a frame is how this was written first, and in a tab that never painted it simply never ran.
  // Revealing twice is free — the second call finds the caret already on screen.
  if (typeof requestAnimationFrame === 'function') {
    requestAnimationFrame(() => requestAnimationFrame(reveal));
  }
  if (typeof setTimeout === 'function') setTimeout(reveal, 48);
}

/**
 * Gives the surface with `id` the keyboard, after the render that draws it: the same timing and the
 * same two routes as {@link revealCaret}, and found by its id for the same reason (the element the
 * request arrived with is replaced by the render).
 *
 * Unlike a reveal, a focus given twice is not harmless. Where frames arrive, the timeout ran 16 ms
 * after the frame had honoured the request and honoured it again, so a control the user or the page
 * focused in between lost the keyboard to the code. The second route acts only when the first found
 * nothing to focus, or when nothing has the keyboard any more, which is the render taking the
 * focused element away.
 */
function focusSurface(id: string, attribute = 'data-eq-code'): void {
  if (typeof document === 'undefined') return;
  let given = false;
  const focus = () => {
    if (typeof document === 'undefined') return;
    const input = document.querySelector<HTMLElement>(`[${attribute}="${id}"] textarea.eq-code-input`);
    if (!input) return;
    if (given && document.activeElement !== null && document.activeElement !== document.body) return;
    given = true;
    input.focus({ preventScroll: true });
  };
  if (typeof requestAnimationFrame === 'function') {
    requestAnimationFrame(() => requestAnimationFrame(focus));
  }
  if (typeof setTimeout === 'function') setTimeout(focus, 48);
}

/**
 * The stacking PLANES, because CSS gives you one number and a page needs three (the C#
 * `PinnedLayer` / `FloatingChromeLayer` twins).
 *
 * CONTENT is elevation 1–5 — the design system's own scale, and the only one an author names.
 * CHROME is above all of it: a pinned header is not a raised card. Photon needs none of this, since
 * paint order IS child order there.
 *
 * Chrome is TWO bands: a floating header and a pinned rail would otherwise tie on one number and
 * let document order decide, which is how a rail painted over an open mega menu.
 */
/**
 * The paragraph as PLAIN text: its content, or the runs joined — the C# `Text.PlainContent` twin.
 * A Text built from runs carries an EMPTY content, so anything that asks the field directly gets
 * nothing and silently decides as if the paragraph were empty.
 */
function plainContent(text: TextNode): string {
  return text.spans && text.spans.length > 0
    ? text.spans.map((run) => run.content).join('')
    : text.content;
}

const PINNED_LAYER = '100';
const FLOATING_CHROME_LAYER = '110';

/**
 * One absolutely-positioned rectangle: a caret, or one line's band.
 *
 * The ink is painted HERE, from the node's own colours. It used to be left to a stylesheet class
 * that nobody ever wrote, so both marks were rendered — correct geometry, correct size — and filled
 * with nothing: the caret existed at the right place in the DOM and was invisible, which is the
 * worst of both worlds, because you cannot see where you are typing and nothing looks broken.
 */
function mark(
  left: number,
  top: number,
  width: number,
  height: number,
  className: string,
  ink: string,
  radius: number,
): HtmlNode {
  return {
    tag: 'div',
    attributes: {
      class: className,
      // px(), the spelling of every other length here (the C# TokenCss.Px twin), not a bare
      // `${n}px`: the server writes this mark with that formatter, so the two sides spell it alike.
      style:
        `position:absolute;left:${px(left)};top:${px(top)};width:${px(width)};height:${px(height)};` +
        `background-color:${ink};` +
        (radius > 0 ? `border-radius:${radius}px;` : '') +
        'pointer-events:none;',
    },
    events: {},
    children: [],
  };
}

/**
 * Whether the router warms a destination on hover: an app-internal path, rooted and not
 * protocol-relative (C# twin: `WebLoweringVisitor.WarmsOnHover`). `//cdn.example.com` starts with a
 * slash and is somebody else's server. One rule for a Link and a run that links.
 */
function warmsOnHover(destination: string): boolean {
  return destination.startsWith('/') && !destination.startsWith('//');
}

function lowerLink(node: LinkNode, context: LoweringContext, path: string): HtmlNode {
  // The active language rides the href (C# twin: RenderChannels.ResolveDestination). An author
  // writes `/pricing` once and the link is right in every language — including after a
  // client-side switch, which re-renders this node with a different active culture.
  // A destination whose scheme an href never carries is no href (C# twin, #1286).
  const destination = writtenDestination(node.destination);
  // The child's width contract, which the C# realizer has always passed through here and this
  // side never did — a Fill child inside a Link filled on the server and hugged in the browser.
  // No fixture caught it because none composed the two; agreement is only proof when something
  // actually compares.
  const linkFill = fills(node.child as VisualNodeValue);
  const linkCap = capsAt(node.child);
  const anchor: HtmlNode = {
    tag: 'a',
    attributes: destination === null ? { class: 'eq-link' } : { class: 'eq-link', href: destination },
    events: {},
    children: [],
  };
  const linkStyle = atomicAttrs({
    'pointer-events': 'auto',
    width: linkFill.width ? '100%' : undefined,
    'max-width': sizeValue(linkCap),
    height: linkFill.height ? '100%' : undefined,
  });
  if (linkStyle.class) anchor.attributes.class = `eq-link ${linkStyle.class}`;
  if (linkStyle.style) anchor.attributes.style = linkStyle.style;
  if (node.label) anchor.attributes['aria-label'] = node.label;
  // Read by the router when it decides where the new page starts (C# twin). On the anchor because
  // that is what the router's one delegated click listener meets.
  if (node.keepsPosition) anchor.attributes['data-eq-keep-position'] = '';
  // WARM ON HOVER (C# twin): app-internal destinations only — an absolute URL is somebody else's.
  if (destination !== null && warmsOnHover(destination)) anchor.attributes['data-prefetch'] = '';
  // The page you are ON (C# twin): only the current link says so.
  if (node.current === true) anchor.attributes['aria-current'] = 'page';
  // Beside the page (C# twin, #941): a new tab, cut from this one; the router leaves it to the browser.
  if (node.opensBeside === true) {
    anchor.attributes['target'] = '_blank';
    anchor.attributes['rel'] = 'noopener noreferrer';
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) anchor.children.push(child);
  return anchor;
}

/** Gestures v2 mirror: the drag marker + dismiss event ride the child's own root (no wrapper —
 * identical DOM to the C# SSR realizer). The pointer-capture controller installs lazily on the
 * first lowering: it drives the follow/glide and dispatches `eq-drag-dismiss` past the threshold,
 * which the reconciler-attached handler resolves into the component's onDismiss. */
/**
 * C# twin: the gesture's RULES travel as data and one controller does the tracking. The rest offset
 * is a plain transform, so a row that is already open renders open before any script has run.
 */
function lowerDraggable(
  node: DraggableNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;

  const horizontal = node.axis === 'horizontal';
  const rest = node.restOffset ?? 0;
  // The surface the gesture starts on declares itself a target — the C# twin, same reason as the
  // scroller: `none` inherits, and a surface that is not a target never sees the pointerdown. It
  // REPLACES what the child said: a box that paints nothing said `none`, and with both classes on it
  // the stylesheet's order decided whether a resize grip could be grabbed at all.
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-drag'] = horizontal ? 'x' : 'y';
  child.attributes['data-eq-drag-min'] = String(node.min ?? 0);
  child.attributes['data-eq-drag-max'] = String(node.max ?? 0);
  child.attributes['data-eq-drag-rest'] = String(rest);
  if (node.normalized) child.attributes['data-eq-drag-normalized'] = '1';
  if (node.follows === false) child.attributes['data-eq-drag-follows'] = '0';
  if (node.onMoved) child.attributes['data-eq-drag-moves'] = '1';

  // C# twin (#511): the offset rides the individual `translate` property, which CSS applies
  // TOGETHER with the box's `transform`, and the glide is declared at zero too and JOINED to the
  // box's own transition list. This wrote both inline, which beat every class: a client-rendered
  // open row never lifted under the pointer while the server's slid closed.
  if (node.follows !== false) {
    // A NORMALIZED rest is a fraction of the surface's own extent, which a percentage of its own box is.
    const offset = node.normalized ? `${num(rest * 100)}%` : px(rest);
    // Horizontal travel is toward the END (Draggable.Axis), so a horizontal rest is written through
    // --eq-inline and mirrors under rtl; the controller negates the finger's travel by the same
    // direction. A vertical rest is physical, as it always was (C# twin: TokenCss.TowardEnd).
    if (rest !== 0) mergeAtomicDeclaration(child, 'translate', horizontal ? towardEnd(offset) : `0 ${offset}`);
    const glide = `translate ${Motion.baseMs}ms`;
    const own = atomicDeclaration(child, 'transition');
    replaceAtomicDeclaration(child, 'transition', own ? `${own}, ${glide}` : glide);
  }

  if (node.onReleased) {
    const released = node.onReleased;
    child.events['eq-drag-released'] = ((ev: Event) => {
      released(Math.fround((ev as CustomEvent<number>).detail ?? 0));
    }) as EventHandler;
  }

  if (node.onMoved) {
    const moved = node.onMoved;
    child.events['eq-drag-moved'] = ((ev: Event) => {
      moved(Math.fround((ev as CustomEvent<number>).detail ?? 0));
    }) as EventHandler;
  }

  installDraggableController();
  return child;
}

function lowerDragDismiss(
  node: DragDismissNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  // Same rule as Draggable: the surface the gesture starts on declares itself a target.
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-drag-dismiss'] = '96'; // DragDismiss.ThresholdDp — cross-pinned
  if (node.onDismiss) {
    child.events['eq-drag-dismiss'] = node.onDismiss as EventHandler;
  }
  installDragDismissController();
  return child;
}

/** Phase C mirror: the generated fixed inset-0 stacking layer (.eq-overlay). */
function lowerOverlay(node: OverlayNode, context: LoweringContext, path: string): HtmlNode {
  const layer: HtmlNode = {
    tag: 'div',
    attributes: {
      class: node.modal === false ? 'eq-overlay eq-overlay-passthrough' : 'eq-overlay',
    },
    events: {},
    children: [],
  };
  // §10 dialog semantics + the trap marker (C# twin: LowerOverlay). A modal layer that is OPEN is
  // a dialog: aria-modal is what tells assistive tech the page behind is inert, tabindex=-1 makes
  // the container itself the initial-focus fallback, and data-eq-trap is what the client's
  // focus-trap controller discovers after each pass. A non-modal layer (toasts) is none of this,
  // and a closed one is not a dialog RIGHT NOW — it is hidden, out of hit-testing and focus.
  const modalAndOpen = node.modal !== false && node.open !== false;
  if (modalAndOpen) {
    // C# twin: alertdialog is the assertive sibling; the label is the dialog's NAME.
    layer.attributes['role'] = node.alert === true ? 'alertdialog' : 'dialog';
    layer.attributes['aria-modal'] = 'true';
    if (node.label) layer.attributes['aria-label'] = node.label;
    layer.attributes['tabindex'] = '-1';
    layer.attributes['data-eq-trap'] = '';
  }
  if (node.motion) {
    // Keep-mounted open/close (C# twin): the layer fades both ways; closed is hidden, so it leaves
    // hit-testing and the focus order.
    appendDeclarations(layer, {
      transition: motionTransition(node.motion, false),
      ...(node.open === false
        ? { opacity: '0', visibility: 'hidden', 'pointer-events': 'none' }
        : {}),
    });
  }
  // A layer of a live tree is SHOWN before it lowers, so its components build in the slot that keeps
  // them (C# twin); a frame that lowers no layer leaves the slot to be taken out at its end.
  const child = lowerNode(showLayer(node, node.child, context), context, null, path + '/0');
  if (child) layer.children.push(child);
  return layer;
}

/** Each kind's keyboard (`inputmode`) and autofill (`autocomplete`), `text` having neither (C# twin). A signed
 * number asks for the text keyboard: no `inputmode` opens a pad with a minus on an iPhone, and the text
 * keyboard's numbers page has it on iOS and Android alike. */
const ENTRY_KINDS: Readonly<Record<TextEntryKindValue, readonly [string | null, string | null]>> = {
  text: [null, null],
  email: ['email', 'email'],
  phone: ['tel', 'tel'],
  url: ['url', 'url'],
  number: ['numeric', null],
  decimal: ['decimal', null],
  signedNumber: ['text', null],
  signedDecimal: ['text', null],
};

/** C# twin (`WriteKind`): what a single-line entry's kind says to the browser, in the server's order.
 * `inputmode` and not `type`, but for the telephone: `type="email"` and `type="number"` refuse the
 * selection API `caretAtEnd` and `selectAll` call, and a number input writes only the invariant point.
 * A value is no prose: no spelling, no capitals and no autocorrection, which Safari applies until it reads
 * `autocorrect="off"`. */
function writeKind(input: HtmlNode, kind: TextEntryKindValue, obscure: boolean): void {
  const [mode, autofill] = ENTRY_KINDS[kind];
  if (mode === null) return;
  input.attributes['inputmode'] = mode;
  if (autofill !== null && !obscure) input.attributes['autocomplete'] = autofill;
  input.attributes['spellcheck'] = 'false';
  input.attributes['autocapitalize'] = 'none';
  input.attributes['autocorrect'] = 'off';
}

/** Spec B9/B10 mirror: the REAL chrome-less <input> — identical DOM to the C# SSR realizer, plus
 * the client-only handlers (input → onChanged, Enter → onSubmit, focus/blur → onFocusChanged). */
function lowerTextEntry(node: TextEntryNode, context: LoweringContext): HtmlNode {
  // C# twin: >1 line IS a textarea — its value is CONTENT, not an attribute.
  const lines = node.lines ?? 1;
  const multiline = lines > 1;
  const input = element(multiline ? 'textarea' : 'input', {
    // A field takes the keyboard and the pointer, and says so: `none` inherits, and any row above
    // it may now be transparent.
    'pointer-events': 'auto',
    width: '100%',
    padding: '0',
    background: 'none',
    border: 'none',
    color: tokenValue(context.textPrimary),
    ...(multiline ? { resize: 'vertical' } : {}),
  });
  prependClass(input, `eq-entry eq-type-${node.role.toLowerCase()}`);
  if (multiline) {
    input.attributes['rows'] = String(lines);
    if (node.value.length > 0) input.children = [textLeaf(node.value)];
  } else {
    const kind = node.kind ?? 'text';
    input.attributes['type'] = node.obscure === true ? 'password' : kind === 'phone' ? 'tel' : 'text';
    input.attributes['value'] = node.value;
    writeKind(input, kind, node.obscure === true);
  }
  if (node.placeholder != null) input.attributes['placeholder'] = node.placeholder;
  // The accessible NAME — a placeholder vanishes under text, so it never substitutes for one.
  if (node.label) input.attributes['aria-label'] = node.label;
  // C# twin: the attribute marks intent; the client also FOCUSES on mount — a dialog opened later
  // never gets the browser's parse-time autofocus.
  const selectOnFocus = node.selectOnFocus === true;
  if (node.autofocus === true) {
    input.attributes['autofocus'] = '';
    // …with the caret at the end of what it holds, where Flutter's autofocused TextField and Photon's put
    // it: the code editor's go-to field opens holding ":" and what is typed goes after it (#1083). An entry
    // that selects on focus selects it all instead: a rename field opens with the name ready to replace.
    input.events['eq:mounted'] = ((element: HTMLInputElement) => {
      element.focus();
      if (selectOnFocus) selectAll(element);
      else caretAtEnd(element);
    }) as unknown as EventHandler;
  }
  if (node.disabled === true) {
    input.attributes['disabled'] = '';
  } else {
    const onChanged = node.onChanged;
    if (onChanged) {
      // The reconciler's input/change convention: the wrapper extracts the element value and calls
      // the handler with it — exactly the C# Action<string> shape.
      input.events['input'] = onChanged as unknown as EventHandler;
    }
    const onSubmit = node.onSubmit;
    if (onSubmit) {
      input.events['keydown'] = ((e: KeyboardEvent) => {
        if (e.key === 'Enter') onSubmit();
      }) as unknown as EventHandler;
    }
    const onFocusChanged = node.onFocusChanged;
    if (onFocusChanged || selectOnFocus) {
      // A press inside the entry puts the caret where it pressed, as every platform's field does: only the
      // keyboard arriving (Tab, a script's focus) selects it all.
      let pressed = false;
      if (selectOnFocus) input.events['pointerdown'] = (() => (pressed = true)) as EventHandler;
      input.events['focus'] = ((event: FocusEvent) => {
        if (selectOnFocus && !pressed) selectAll(event.target as HTMLInputElement);
        pressed = false;
        onFocusChanged?.(true);
      }) as unknown as EventHandler;
      if (onFocusChanged) input.events['blur'] = (() => onFocusChanged(false)) as EventHandler;
    }
  }
  if (node.invalid === true) input.attributes['aria-invalid'] = 'true';

  // C# twin: the STABLE .eq-field shell — input + the HIDDEN description twin, the field's
  // description through aria-describedby and no line of the page: the component that draws the
  // message draws it in a LiveRegion of its own, announced once and read once (#1332). Present
  // (empty) from the first paint so the shape never flips (a presence-flip would replace the
  // <input> and drop focus mid-edit). The id is the content's FNV hash — the atomizer's identity
  // rule, deterministic across SSR and client.
  const description = element('span', {});
  prependClass(description, 'eq-desc');
  description.attributes['hidden'] = '';
  if (node.description) {
    const descriptionId = `eq-desc-${hashDeclaration(node.description)}`;
    description.attributes['id'] = descriptionId;
    description.children.push(textLeaf(node.description));
    input.attributes['aria-describedby'] = descriptionId;
  }
  const host = element('div', {});
  prependClass(host, 'eq-field');
  host.children.push(input, description);
  return host;
}

/** Mirror of C# TokenCss.Gradient: linear-gradient with light-dark() stops; a `via` midpoint
 * lands as the third stop at its percentage position. */
function gradientValue(gradient: LinearGradientValue): string {
  const direction =
    gradient.direction === 'toBottom'
      ? 'to bottom'
      : gradient.direction === 'toBottomRight'
        ? 'to bottom right'
        : gradient.direction === 'toBottomLeft'
          ? 'to bottom left'
          : 'to right';
  const via = gradient.via
    ? ` ${tokenValue(gradient.via)} ${num((gradient.viaPosition ?? 0.5) * 100)}%,`
    : '';
  return `linear-gradient(${direction}, ${tokenValue(gradient.from)},${via} ${tokenValue(gradient.to)})`;
}

/** Mirror of C# TokenCss.Bezier: the curve's own data, its four points in the record's order. */
function bezier(easing: CurveValue | undefined): string {
  const c = easing ?? Curve.standard;
  return `cubic-bezier(${num(c.x1)}, ${num(c.y1)}, ${num(c.x2)}, ${num(c.y2)})`;
}

/**
 * Mirror of C# TokenCss.Transition (spec S6) — one entry per covered channel, all sharing the
 * duration/easing/delay. The channel → property mapping is NORMATIVE and must stay byte-identical
 * to the C# side: SSR emits these declarations and hydration re-derives them, so class identity
 * (and therefore a repaint-free handover) depends on the exact string.
 */
function transitionValue(spec: TransitionSpecValue): string {
  const timing =
    `${num(spec.durationMs ?? Motion.baseMs)}ms ${bezier(spec.easing)}` +
    (spec.delayMs && spec.delayMs > 0 ? ` ${num(spec.delayMs)}ms` : '');
  const properties: string[] = [];
  const channels = spec.channels ?? 0;
  if (channels & StyleChannels.colors)
    properties.push(
      'background-color',
      'background-image',
      'border-color',
      'color',
      'fill',
      'stroke',
    );
  if (channels & StyleChannels.opacity) properties.push('opacity');
  if (channels & StyleChannels.transform) properties.push('transform');
  if (channels & StyleChannels.shadow) properties.push('box-shadow');
  if (channels & StyleChannels.filters) properties.push('filter', 'backdrop-filter');
  if (channels & StyleChannels.size) properties.push('width', 'height', 'max-width', 'max-height');
  return properties.map((property) => `${property} ${timing}`).join(', ');
}

/** The C# MotionTransition twin: the Anchored open/close list. `visibility` always rides along —
 * it flips at the fade's end on exit and its start on enter, which is what parks a closed panel
 * outside hit-testing and the focus order without any JS. */
function motionTransition(motion: TransitionSpecValue, withTransform: boolean): string {
  const timing = `${num(motion.durationMs ?? Motion.baseMs)}ms ${bezier(motion.easing)}`;
  return withTransform
    ? `opacity ${timing}, transform ${timing}, visibility ${timing}`
    : `opacity ${timing}, visibility ${timing}`;
}

/** Mirror of C# TokenCss.Glow: the elliptical spotlight as a CSS radial-gradient(). */
function glowValue(glow: RadialGradientValue): string {
  return (
    `radial-gradient(${px(glow.radiusX)} ${px(glow.radiusY)} at ` +
    `${num(glow.centerX * 100)}% ${num(glow.centerY * 100)}%, ` +
    `${tokenValue(glow.from)}, ${tokenValue(glow.to)})`
  );
}

/** Fraction → CSS percentage, mirroring C# TokenCss.Percent ("0.##": -0.35 → "-35%"). */
function pct(fraction: number): string {
  return `${parseFloat((fraction * 100).toFixed(2))}%`;
}

/** A style's font size: px, or `clamp(min, Nvw, max)` when it follows the window (C# TokenCss.FontSize twin). */
function fontSize(style: TypeStyleValue): string {
  const fluid = style.fluid;
  return fluid ? `clamp(${px(fluid.min)}, ${num(fluid.percentOfWindow)}vw, ${px(fluid.max)})` : px(style.size);
}

/** A style's letter spacing: px, or `em` at its ratio when the size follows the window (C# TokenCss.LetterSpacing twin). */
function letterSpacing(style: TypeStyleValue): string {
  return style.fluid && style.size > 0 ? `${num(style.tracking / style.size)}em` : px(style.tracking);
}

/** A style's line height: px, or its ratio unitless when the size follows the window (C# TokenCss.LineHeight twin). */
function lineHeight(style: TypeStyleValue): string {
  return style.fluid && style.size > 0 ? num(style.lineHeight / style.size) : px(style.lineHeight);
}

/** One edge of a positioned box: a point, a fraction of the containing box, or both (C# TokenCss.Edge twin). */
function edge(point: number | null | undefined, fraction: number | null | undefined): string | undefined {
  if (point == null && fraction == null) return undefined;
  if (fraction == null) return px(point as number);
  if (point == null || point === 0) return pct(fraction);
  return `calc(${pct(fraction)} ${point < 0 ? '-' : '+'} ${px(Math.abs(point))})`;
}

/** A shift by fractions of the box's own size, or none (C# TokenCss.Shift twin): across, toward the END,
 * through the `--eq-inline` the token sheet sets to 1 under `ltr` and -1 under `rtl` (#1568). */
function shift(x: number, y: number): string | undefined {
  return x === 0 && y === 0
    ? undefined
    : `translate(${x === 0 ? '0' : towardEnd(pct(x))}, ${y === 0 ? '0' : pct(y)})`;
}

/** A horizontal length measured toward the END of the direction where its element sits (C# TokenCss.TowardEnd twin):
 * `--eq-inline` is 1 under `ltr` and -1 under `rtl`, so the same string follows a direction that changes. */
function towardEnd(length: string): string {
  return `calc(var(--eq-inline, 1) * ${length})`;
}

/**
 * A subtree faded along a gradient (#1938, the C# `LowerOpacityMask` twin): ONE wrapper `div` carrying `mask-image`, the
 * child inside it, standing in for the child's layout with its 100% and its cap as a hoverable's host does. It
 * writes the mask's RESOLVED stops (`opacityGradientCss`).
 */
function lowerOpacityMask(node: OpacityMaskNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const host = element('div', {
    // A child that hugs leaves the wrapper to shrink around it (the C# twin): the gradient covers the child's bounds.
    width: fill.width ? '100%' : 'fit-content',
    'max-width': sizeValue(capsAt(node.child)),
    height: fill.height ? '100%' : undefined,
    'mask-image': opacityGradientCss(node.gradient as LinearOpacityGradient | RadialOpacityGradient),
  });
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * What a mask writes as the gradient `mask-image` takes (the C# `OpacityGradientCss` twin): its resolved stops as opacities of
 * black, a single stop written twice at 0% and 100%, every number through `num`, which writes what the server's
 * `TokenCss.Number` writes. The switch ends in an exhaustive check, so a kind added to the set stops compiling here
 * until it is written, as the C# visitor stops building.
 */
function opacityGradientCss(gradient: LinearOpacityGradient | RadialOpacityGradient): string {
  const resolved = gradient.resolved;
  const stop = (opacity: number, position: string): string => `rgb(0 0 0 / ${num(opacity)}) ${position}`;
  const stops =
    resolved.length === 1
      ? `${stop(resolved[0].opacity, '0%')}, ${stop(resolved[0].opacity, '100%')}`
      : resolved.map((s) => stop(s.opacity, gradientPercent(s.offset))).join(', ');
  switch (gradient.gradientKind) {
    case 'linear':
      return `linear-gradient(${num(gradient.angle)}deg, ${stops})`;
    case 'radial':
      return `radial-gradient(${gradientExtent(gradient.extent)} at ${gradientPercent(gradient.center.x)} ${gradientPercent(gradient.center.y)}, ${stops})`;
    default:
      return assertNever(gradient, 'gradient kind');
  }
}

/**
 * A fraction as a CSS percentage to four decimals, the float product the C# writes (`OpacityGradientCss.Percent`): the
 * double product of two floats is exact, and `num` narrows it to the float, one rounding, as C#'s `fraction * 100` is.
 */
function gradientPercent(fraction: number): string {
  return `${num(Math.fround(fraction) * 100)}%`;
}

/** The ellipse's size, as CSS names it (the C# `OpacityGradientCss.Extent`). */
function gradientExtent(extent: RadialExtent): string {
  switch (extent.kind) {
    case 'fraction':
      return `${gradientPercent(extent.x)} ${gradientPercent(extent.y)}`;
    case 'dp':
      return `${px(extent.x)} ${px(extent.y)}`;
    case 'closestSide':
      return 'closest-side';
    case 'farthestSide':
      return 'farthest-side';
    case 'closestCorner':
      return 'closest-corner';
    case 'farthestCorner':
      return 'farthest-corner';
    default:
      return assertNever(extent.kind, 'radial extent kind');
  }
}

/** Spec §06 mirror: the generated eq-slide-x keyframes animate the wrapper; endpoints ride custom
 * properties at the style TAIL (the C# cross-pin), duration rides the animation shorthand. */
function lowerLoopMotion(node: LoopMotionNode, context: LoweringContext, path: string): HtmlNode {
  const wrapper = element('div', {
    animation: `eq-slide-x ${node.durationMs}ms linear infinite`,
    '--eq-loop-from': pct(node.fromX),
    '--eq-loop-to': pct(node.toX),
  });
  prependClass(wrapper, node.hideAtRest === true ? 'eq-loop eq-loop-rest-hidden' : 'eq-loop');
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) wrapper.children.push(child);
  return wrapper;
}

/**
 * The spreadsheet's web half: a region that hands the platform's events to the sheet's MODEL (the C#
 * `ISheetSurfaceModel`; PhotonHost hands the same model the same events, so the two cannot drift). What a
 * key or a press means, and which cell a point lands on, are the model's answers: this half only says
 * where on the surface a point is, and paints the entry's carets, which blink.
 * <p>
 * Its keyboard is the code surface's TEXT DOOR (`openTextDoor`): a textarea at the model's input bounds,
 * the active cell's at rest and the caret's while a cell is edited, that holds the focus for the sheet's
 * whole life. The first character typed into a cell at rest may be a dead key or begin a composition, and
 * moving the focus to another element in the middle of one cancels it, so the door never moves (D5). Its
 * clipboard is the browser's own copy, cut and paste events (no permissions dance, the user's ⌘C is the
 * grant), and the browser's reload keys are never the sheet's.
 * </p>
 */
function lowerSheetSurface(
  node: SheetSurfaceNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  // user-select off: a drag on the grid EXTENDS the sheet selection — the browser's native text
  // sweep would paint blue over the cells and fight the band.
  const view = element(
    'div',
    {
      // FIT-CONTENT, not nothing (C# twin: LowerSheetSurface): the box the door and the carets are placed
      // in is the sheet's own, as Photon's wrapper takes exactly its child's bounds.
      width: fill.width ? '100%' : 'fit-content',
      'max-width': sizeValue(cap),
      height: fill.height ? '100%' : undefined,
      // A sheet surface takes the pointer for its own cell hit-testing, so it declares itself a
      // target — `none` inherits from any transparent row above it.
      'pointer-events': 'auto',
      // The door and the carets stand at the model's rectangles, in the surface's own coordinates.
      position: 'relative',
      outline: 'none',
      'user-select': 'none',
      '-webkit-user-select': 'none',
    },
    child ? [child] : [],
  );
  prependClass(view, 'eq-sheet-surface');
  // The door and the carets stand at the model's physical x: left to right in every language (C# twin, #1568).
  view.attributes['dir'] = 'ltr';
  // No role of its own (#1081): the table it holds is the grid a reader walks, and the door is the field
  // that takes the sheet's keys, named as the sheet is.
  // The surface's identity across rebuilds, which a focus request finds it by after the render: its
  // position's id, kept while it lives.
  const id = String(positionOf(context.frame, node).id);
  view.attributes['data-eq-sheet'] = id;

  const model = node.model;

  // The entry's carets, over everything the child drew, in the cell text's ink.
  const caretInk = tokenValue(node.caretColor ?? getPhotonTheme().textPrimary);
  for (const caret of model.carets) {
    view.children.push(mark(caret.x, caret.y, caret.width, caret.height, 'eq-code-caret', caretInk, 0));
  }

  // THE DOOR, at the input bounds: an input method opens its window where the text will land.
  const at = model.inputBounds;
  const input: HtmlNode = {
    tag: 'textarea',
    attributes: {
      class: 'eq-code-input',
      style: `left:${px(at.x)};top:${px(at.y)};height:${px(at.height)};`,
      tabindex: '0',
      autocomplete: 'off',
      autocorrect: 'off',
      autocapitalize: 'off',
      spellcheck: 'false',
      'aria-multiline': 'true',
    },
    events: {},
    children: [],
  };
  if (node.label) input.attributes['aria-label'] = node.label;
  // The door's value is what the grid says now (#1333, C# twin: LowerSheetSurface), as Photon gives the
  // field it: a reader arriving on the sheet hears where it is from the field itself.
  const said = node.announcement ?? '';
  if (said.length > 0) input.children = [textLeaf(said)];
  view.children.push(input);
  readAfterRender('data-eq-sheet', id, model, { text: said, anchor: said.length, focus: said.length });

  // What the grid says now (C# twin: LowerSheetSurface, #1081): a visually hidden polite status, which a
  // reader speaks each time its words change, wherever its focus is.
  const announcement = element('div', {}, node.announcement ? [textLeaf(node.announcement)] : []);
  prependClass(announcement, 'eq-announcement');
  announcement.attributes['role'] = 'status';
  announcement.attributes['aria-live'] = 'polite';
  announcement.attributes['aria-atomic'] = 'true';
  view.children.push(announcement);

  const changed = () => node.onChanged?.();
  openTextDoor(input, model, changed, null, browserReloads);

  // The model ASKED for the keyboard back (C# twin: PhotonHost.AdoptFocusRequests): the formula bar or
  // the name box is done with it. Remembered per model and counted from 0, as a code surface's.
  if (typeof document !== 'undefined' && (focusedVersions.get(model) ?? 0) !== model.focusVersion) {
    focusedVersions.set(model, model.focusVersion);
    focusSurface(id, 'data-eq-sheet');
  }

  const local = (target: HTMLElement, clientX: number, clientY: number) => {
    const box = target.getBoundingClientRect();
    return { x: clientX - box.left, y: clientY - box.top };
  };

  // A press is the sheet's unless something drawn inside the surface takes it, as on Photon, where a
  // press goes to what is drawn on top: a header's pressable, a resize grip (`[data-eq-drag]`), or the
  // table's scrollbar, which cancels the pointerdown it takes.
  const notTheSheets = (event: Event) => {
    if (event.defaultPrevented) return true;
    const surfaceElement = event.currentTarget as HTMLElement | null;
    const owner = (event.target as Element | null)?.closest?.('button, [role="button"], [data-eq-drag]');
    return owner != null && owner !== surfaceElement && surfaceElement?.contains?.(owner) === true;
  };
  // A press on a resize grip drawn inside the sheet is the grip's drag, and the keyboard stays the sheet's, as on
  // Photon, where a press inside a sheet makes it the editing surface before anything drawn there takes the press
  // (BeginSheetEditing): a resize is one undo step, which ⌘Z takes back only from a sheet that still holds the
  // keyboard (#1092). The browser would move the focus on the press's `mousedown` to the grip's nearest focusable
  // ancestor, the page's body.
  const onAGrip = (event: Event) => (event.target as Element | null)?.closest?.('[data-eq-drag]') != null;
  const kindOf = (event: PointerEvent) =>
    event.pointerType === 'touch' ? 'touch' : event.pointerType === 'pen' ? 'stylus' : 'mouse';

  // The press in flight is kept by MODEL (sheetPresses): a sheet that follows a held drag renders on
  // every frame of it, and a press kept in this render's closure was gone by the time it lifted.
  const settle = () => {
    const press = sheetPresses.get(model);
    if (!press) return undefined;
    sheetPresses.delete(model);
    window.removeEventListener('blur', press.blur);
    try {
      press.target.releasePointerCapture?.(press.id);
    } catch {
      // The pointer is gone, and its capture with it.
    }
    return press;
  };
  const cancel = () => {
    const ended = settle();
    if (ended && model.handlePointer('cancel', { x: 0, y: 0 }, 0, 1, ended.kind)) changed();
  };
  // Where the press landed is read BEFORE the keyboard moves. The keyboard follows the press, focused
  // explicitly (relying on the browser's focus-on-click left the keydown handler deaf on some engines),
  // and without the scroll `focus()` does by default: a surface taller than its viewport had the
  // browser scroll the scroller around it, measured at 127px on the first press of the dashboard's
  // sheet, and a point read after it landed five rows below the one pressed.
  const begin = (event: MouseEvent, kind: string, clicks: number) => {
    const target = event.currentTarget as HTMLElement;
    const at = local(target, event.clientX, event.clientY);
    target.querySelector<HTMLElement>('textarea.eq-code-input')?.focus({ preventScroll: true });
    model.handlePointer('down', at, modifiersOf(event), clicks, kind);
    changed();
  };

  view.events['pointerdown'] = ((event: PointerEvent) => {
    sheetClicksAnswered.delete(model);
    if (sheetPresses.has(model)) cancel();
    if (notTheSheets(event)) {
      if (onAGrip(event))
        (event.currentTarget as HTMLElement).querySelector<HTMLElement>('textarea.eq-code-input')?.focus({ preventScroll: true });
      return;
    }
    const target = event.currentTarget as HTMLElement;
    const press = { id: event.pointerId, kind: kindOf(event), target, blur: cancel };
    sheetPresses.set(model, press);
    window.addEventListener('blur', press.blur);
    if (press.kind !== 'touch') {
      try {
        target.setPointerCapture?.(event.pointerId);
      } catch {
        // A script's event names no pointer to capture.
      }
    }
    // A mouse's press waits for its `mousedown`, the one event that carries the platform's click count
    // (Chrome reports `detail: 0` on every `pointerdown`, measured: lowerCodeSurface), whose double-click
    // interval is a system setting, never ours. A finger's and a pen's compatibility `mousedown` arrives
    // only after they lifted, so for those the press is the `pointerdown`.
    if (press.kind !== 'mouse') begin(event, press.kind, 1);
  }) as unknown as EventHandler;

  view.events['mousedown'] = ((event: MouseEvent) => {
    if (sheetPresses.get(model)?.kind !== 'mouse') {
      if (notTheSheets(event) && onAGrip(event)) event.preventDefault();
      return;
    }
    // The browser's own reaction to a press (a text sweep, a drag of what is under it, the focus moved
    // to whatever was pressed) would fight the band, the fill and the keyboard the sheet keeps.
    event.preventDefault();
    begin(event, 'mouse', event.detail > 0 ? event.detail : 1);
  }) as unknown as EventHandler;

  view.events['pointermove'] = ((event: PointerEvent) => {
    const target = event.currentTarget as HTMLElement;
    const press = sheetPresses.get(model);
    if (!press || press.id !== event.pointerId) {
      // A pointer resting on the sheet, no button held, looks as the engine answers: a crosshair where a
      // press would grab the fill handle. A finger has no hover.
      if (event.buttons === 0 && event.pointerType !== 'touch') {
        const cursor = notTheSheets(event) ? 'default' : model.cursorAt(local(target, event.clientX, event.clientY));
        target.style.cursor = cursor === 'default' ? '' : cssCursor(cursor);
      }
      return;
    }
    // A finger never drags a selection: the table around the cells may be panning it.
    if (press.kind === 'touch') return;
    if (event.buttons === 0) {
      cancel();
      return;
    }
    if (model.handlePointer('move', local(target, event.clientX, event.clientY), modifiersOf(event), 1, press.kind)) {
      changed();
    }
  }) as unknown as EventHandler;

  view.events['pointerup'] = ((event: PointerEvent) => {
    if (sheetPresses.get(model)?.id !== event.pointerId) return;
    const ended = settle()!;
    // The release of a finger's pan, which the table marked handled, is no tap.
    const phase = ended.kind === 'touch' && event.defaultPrevented ? 'cancel' : 'up';
    // A release the browser follows with a click, which is this press's; a pan's is followed by none, and
    // a mark left for it would swallow the next reader's activation.
    if (phase === 'up') sheetClicksAnswered.add(model);
    const at = local(ended.target, event.clientX, event.clientY);
    if (model.handlePointer(phase, at, modifiersOf(event), 1, ended.kind)) changed();
  }) as unknown as EventHandler;

  view.events['pointercancel'] = ((event: PointerEvent) => {
    if (sheetPresses.get(model)?.id === event.pointerId) cancel();
  }) as unknown as EventHandler;

  // A READER'S ACTIVATION (C# twin: PhotonHost.Activate, #1081): VoiceOver's press and a browser's
  // accessibility action arrive as a click that no press of the sheet's came before, on the cell or the
  // header activated. The sheet answers it as a press and a release at that cell's centre, the path a tap
  // takes, so the cell becomes active and a header selects its column or its row. The click that follows
  // a press the sheet already answered is that press's, and nothing more.
  // Handed the event, which a click is not by default (`clickWithEvent`): the cell is read from it.
  view.events['click'] = clickWithEvent((event: MouseEvent) => {
    if (sheetClicksAnswered.delete(model) || notTheSheets(event)) return;
    const cell = (event.target as Element | null)?.closest?.('[data-eq-cell]') as HTMLElement | null;
    if (!cell) return;
    const box = cell.getBoundingClientRect();
    const at = local(event.currentTarget as HTMLElement, box.left + box.width / 2, box.top + box.height / 2);
    model.handlePointer('down', at, 0, 1, 'mouse');
    model.handlePointer('up', at, 0, 1, 'mouse');
    changed();
  }) as unknown as EventHandler;

  return view;
}

/**
 * A key's modifiers as a text door reads them: ⌘ is Command and ⌃ is Control on a Mac, as the macOS shell
 * reports them, because a Mac gives the two different chords (Excel for Mac's ⌃; types the date and ⌘; the
 * time, ⌃G goes to a cell, the code editor's ⌃J joins lines); everywhere else Ctrl is Command, the
 * browser's idiom. The formula bar and the name box are code surfaces, so the sheet's chords read alike
 * in the grid and in them.
 */
function doorModifiers(
  event: { shiftKey: boolean; altKey: boolean; metaKey: boolean; ctrlKey: boolean },
  convention: KeyboardConventionValue,
): number {
  if (convention !== 'apple') return modifiersOf(event);
  return (event.shiftKey ? 1 : 0) | (event.altKey ? 2 : 0) | (event.metaKey ? 4 : 0) | (event.ctrlKey ? 8 : 0);
}

/** The browser's own reload keys, which a page never takes from it: F5, and R with ⌘ or Ctrl. */
function browserReloads(event: KeyboardEvent): boolean {
  if (event.key === 'F5') return true;
  return (event.metaKey || event.ctrlKey) && !event.altKey && (event.key === 'r' || event.key === 'R');
}

/** The press in flight on each sheet surface, by MODEL — see lowerSheetSurface. */
const sheetPresses = new WeakMap<object, { id: number; kind: string; target: HTMLElement; blur: () => void }>();

/** The sheets whose last press was released and whose click, which a browser sends after the release, is
 * still to come: kept by MODEL, as the press is, since the release can build the sheet again before it. */
const sheetClicksAnswered = new WeakSet<object>();

/**
 * The table viewport on the web, at the offset its model holds as the pass runs (C# twin:
 * `WebLoweringVisitor.LowerTableViewport`, which writes the same boxes at offset zero). A box that
 * clips, holding four bands of cells (the ones that scroll on both axes, the pinned columns, the pinned
 * rows, the corner), each with a layer the after-pass half moves by transform; the same four bands for
 * the marks, which take no pointer; a scrollbar on each axis, hidden until the window is measured. The
 * browser scrolls nothing here: the model owns the offset (see table-viewports.ts).
 */
function lowerTableViewport(node: TableViewportNode, context: LoweringContext, path: string): HtmlNode {
  const pinnedRows = Math.min(Math.max(node.pinnedRows ?? 0, 0), node.rows.count);
  const pinnedColumns = Math.min(Math.max(node.pinnedColumns ?? 0, 0), node.columns.count);
  // The C# twin casts these to float before it spells them, so the spelling rounds the same here.
  const pinnedAcross = Math.fround(node.columns.offsetOf(pinnedColumns));
  const pinnedDown = Math.fround(node.rows.offsetOf(pinnedRows));
  const offset = node.scroll.offset;
  const role = node.role ?? 'group';
  // A table or a grid reads as rows of cells (C# twin: LowerTableViewport, #1081). A group has no rows,
  // and is still read row by row, as Photon reads it, whichever band draws a cell (#1331).
  const semantics: TableSemantics = {
    grid: role === 'grid',
    rows: role !== 'group',
    scope: pathScope(path),
  };
  const children: HtmlNode[] = [];
  for (let marks = 0; marks < 2; marks++) {
    for (let band = 0; band < 4; band++) {
      children.push(
        lowerTableBand(node, context, path, band, marks === 1, pinnedRows, pinnedColumns, pinnedAcross, pinnedDown, semantics),
      );
    }
  }
  children.push(lowerTableScrollbar(semantics.rows), lowerTableScrollbar(semantics.rows));
  children.push(semantics.rows ? lowerTableRows(node, semantics) : lowerGroupOrder(node, semantics));
  const view = element(
    'div',
    {
      position: 'relative',
      overflow: 'hidden',
      width: sizeValue(node.width) ?? '100%',
      height: sizeValue(node.height, true) ?? '100%',
      'min-width': '0',
      'min-height': '0',
      'max-width': '100%',
      // It takes the wheel, a press and a finger itself, so it declares itself a target, and the
      // browser pans and zooms nothing under it.
      'pointer-events': 'auto',
      'touch-action': 'none',
    },
    children,
  );
  view.attributes['role'] = role;
  // Its cells and bands stand at physical x and it scrolls by scrollLeft, whose origin moves under rtl:
  // it lays out left to right in every language until a table mirrors (C# twin, #1568).
  view.attributes['dir'] = 'ltr';
  if (semantics.rows) {
    // The whole grid's count, not the cells built: a reader is told where it is in a million rows.
    view.attributes['aria-rowcount'] = String(node.rows.count);
    view.attributes['aria-colcount'] = String(node.columns.count);
    if (semantics.grid) view.attributes['aria-multiselectable'] = 'true';
  }
  // A stop of the Tab order itself, before its cells': the keys it takes scroll it (table-viewports.ts),
  // and a scroller a keyboard cannot reach scrolls for nobody who only has a keyboard. Unless it
  // declines, for a component that composes it and keeps the keyboard.
  if (node.canRequestFocus !== false) view.attributes['tabindex'] = '0';
  if (node.label) view.attributes['aria-label'] = node.label;
  view.attributes['data-eq-table'] = declareTableViewport(positionOf(context.frame, node), {
    node,
    base: { across: offset.across, down: offset.down },
    pinnedAcross,
    pinnedDown,
  });
  return view;
}

/** One band: a clipping box at its edges, and the layer its cells sit on. */
function lowerTableBand(
  node: TableViewportNode,
  context: LoweringContext,
  path: string,
  band: number,
  marks: boolean,
  pinnedRows: number,
  pinnedColumns: number,
  pinnedAcross: number,
  pinnedDown: number,
  semantics: TableSemantics | null,
): HtmlNode {
  const holdsAcross = band === 1 || band === 3;
  const holdsDown = band === 2 || band === 3;
  const offset = node.scroll.offset;
  const cells: HtmlNode[] = [];
  const all = node.cells ?? [];
  for (let i = 0; i < all.length; i++) {
    const cell = all[i];
    if (Boolean(cell.mark) !== marks) continue;
    const inPinnedRow = cell.row < pinnedRows;
    const inPinnedColumn = cell.column < pinnedColumns;
    if ((inPinnedColumn ? 1 : 0) + (inPinnedRow ? 2 : 0) !== band) continue;
    // A cell's path segment is its key, its position, rather than its index: the window moves and
    // the index with it, and what is kept by path (a component's instance) must stay with the cell.
    const segment = (cell as { key?: string | null }).key ?? 'm' + i;
    const placed = lowerTableCell(node, cell, context, path + '/' + segment, inPinnedRow, inPinnedColumn, pinnedAcross, pinnedDown, offset, marks ? null : semantics);
    if (placed) cells.push(placed);
  }
  const layer = element('div', { position: 'absolute', left: '0', top: '0' }, cells);
  const box = element(
    'div',
    {
      position: 'absolute',
      overflow: 'hidden',
      left: holdsAcross ? '0' : px(pinnedAcross),
      top: holdsDown ? '0' : px(pinnedDown),
      width: holdsAcross ? px(pinnedAcross) : undefined,
      height: holdsDown ? px(pinnedDown) : undefined,
      right: holdsAcross ? undefined : '0',
      bottom: holdsDown ? undefined : '0',
      'pointer-events': marks ? 'none' : undefined,
    },
    [layer],
  );
  // A mark is drawn over the cells and is nothing to reach: no press, no Tab stop, nothing a reader
  // lands on, whatever it holds.
  if (marks) box.attributes['inert'] = '';
  // In a table or a grid the bands are boxes and nothing else: the rows own the cells they hold.
  if (semantics?.rows) {
    box.attributes['role'] = 'none';
    layer.attributes['role'] = 'none';
  }
  return box;
}

/** What a table view adds for a reader (#1081): whether it is a grid, whether it reads as rows (a table
 * and a grid do, a group reads as its cells in the same order), and the scope its cells' ids are unique
 * in, its place in the tree (`pathScope`), as a `Navigable` grid's are. */
interface TableSemantics {
  readonly grid: boolean;
  readonly rows: boolean;
  readonly scope: string;
}

/**
 * The scope a grid's or a table's cells' ids are unique in: its path below its root, past the steps into what a
 * component builds (`~`), hashed with the atomizer's FNV, the same on both sides whichever root this pass gave it
 * and whether a component was mounted as a root or met inside the tree (C# twin: LoweringPath.Scope). The label was the
 * scope, so two grids of one label, two spreadsheets or two unlabelled tables shared their cells' ids (#1115).
 */
function pathScope(path: string): string {
  const below = path.indexOf('/');
  const steps = below < 0 ? [] : path.slice(below + 1).split('/');
  return hashDeclaration(
    steps
      .filter((step) => step !== '~')
      .map((step) => '/' + step)
      .join(''),
  );
}

/** The id a table's cell answers to, which its row's `aria-owns` names (C# twin: TableCellId). */
function tableCellId(scope: string, row: number, column: number): string {
  return `eq-tcell-${scope}-${row}-${column}`;
}

/** A cell of a table or a grid as a reader meets it (C# twin: DescribeTableCell): its id, its role, its
 * column and what it spans, and in a grid whether it is selected and whether it is current. */
function describeTableCell(wrapper: HtmlNode, cell: TableViewCellNode, semantics: TableSemantics): void {
  const role = cell.role ?? 'cell';
  wrapper.attributes['id'] = tableCellId(semantics.scope, cell.row, cell.column);
  // A group's cell is only owned, in reading order (lowerGroupOrder): it has no row to stand in.
  if (!semantics.rows) return;
  wrapper.attributes['role'] =
    role === 'columnHeader' ? 'columnheader' : role === 'rowHeader' ? 'rowheader' : semantics.grid ? 'gridcell' : 'cell';
  wrapper.attributes['aria-colindex'] = String(cell.column + 1);
  if (cell.rows > 1) wrapper.attributes['aria-rowspan'] = String(cell.rows);
  if (cell.columns > 1) wrapper.attributes['aria-colspan'] = String(cell.columns);
  if (!semantics.grid) return;
  // A cell says whether it is selected, and a header only when it is, as Photon's does.
  if (role === 'cell') wrapper.attributes['aria-selected'] = cell.selected ? 'true' : 'false';
  else if (cell.selected) wrapper.attributes['aria-selected'] = 'true';
  if (cell.current) wrapper.attributes['aria-current'] = 'true';
}

/** The reading order of a group (C# twin: LowerGroupOrder, #1331): one box of no size that owns every built
 * cell row by row, then column by column, whichever band draws it, which is the order Photon reads a group's
 * cells in. Last among the viewport's children, where the after-pass never looks. */
function lowerGroupOrder(node: TableViewportNode, semantics: TableSemantics): HtmlNode {
  const cells = (node.cells ?? [])
    .filter((cell) => !cell.mark)
    .slice()
    .sort((a, b) => a.row - b.row || a.column - b.column);
  const owner = element('div', { position: 'absolute', width: '0', height: '0', overflow: 'hidden' }, []);
  if (cells.length > 0) {
    owner.attributes['aria-owns'] = cells.map((cell) => tableCellId(semantics.scope, cell.row, cell.column)).join(' ');
  }
  return owner;
}

/** The rows of a table or a grid (C# twin: LowerTableRows): one per row that holds built cells, owning
 * them in column order whichever band draws them, since a row's cells live in the pinned column's band
 * and the body's. A browser places a cell by its order among the cells its row owns, not by its
 * `aria-colindex`, so a header stands over its column only while every row owns the same columns
 * (TableCellRole says what Safari read when the corner was left out). A box of no size, last among the viewport's children, where the after-pass, which
 * finds the bands and the scrollbars by their place, never looks. */
function lowerTableRows(node: TableViewportNode, semantics: TableSemantics): HtmlNode {
  const owned = new Map<number, TableViewCellNode[]>();
  for (const cell of node.cells ?? []) {
    if (cell.mark) continue;
    const row = owned.get(cell.row);
    if (row) row.push(cell);
    else owned.set(cell.row, [cell]);
  }
  const rows = [...owned.keys()]
    .sort((a, b) => a - b)
    .map((index) => {
      const cells = owned.get(index)!.slice().sort((a, b) => a.column - b.column);
      const row = element('div', {}, []);
      row.attributes['role'] = 'row';
      row.attributes['aria-rowindex'] = String(index + 1);
      row.attributes['aria-owns'] = cells.map((cell) => tableCellId(semantics.scope, cell.row, cell.column)).join(' ');
      return row;
    });
  const group = element('div', { position: 'absolute', width: '0', height: '0', overflow: 'hidden' }, rows);
  group.attributes['role'] = 'rowgroup';
  return group;
}

/** A cell, or a mark, placed in its band's layer over the rows and columns it covers, from the band's
 * corner less the scroll on each axis the band moves along, in double until it is written: the grid's far
 * rows are past what a float holds, their distance from the window's corner never is, so a mark and its
 * cell round alike. */
function lowerTableCell(
  node: TableViewportNode,
  cell: TableViewCellNode,
  context: LoweringContext,
  path: string,
  inPinnedRow: boolean,
  inPinnedColumn: boolean,
  pinnedAcross: number,
  pinnedDown: number,
  offset: { across: number; down: number },
  semantics: TableSemantics | null,
): HtmlNode | null {
  const place = tableCellPlace(node, cell);
  const x = inPinnedColumn ? place.x : place.x - pinnedAcross - offset.across;
  const y = inPinnedRow ? place.y : place.y - pinnedDown - offset.down;
  const child = lowerNode(cell.child, context, null, path + '/0');
  const wrapper = element('div', {
    display: 'grid',
    position: 'absolute',
    left: px(Math.fround(x)),
    top: px(Math.fround(y)),
    width: px(Math.fround(place.width)),
    height: px(Math.fround(place.height)),
  }, child ? [child] : []);
  // Where the cell is, for the after-pass that walks the Tab order row by row across the bands it is
  // painted in. Client-only, as the table's own key is.
  wrapper.attributes['data-eq-cell'] = `${cell.row}:${cell.column}`;
  // A keyed mark that glides names its key for the after-pass, which glides it in the grid
  // (table-viewports.ts): a transition on its left and top would glide it each time a scroll rebuilt
  // the cells. Client-only too: the server's first pass has nothing to glide from.
  const key = (cell as { key?: string | null }).key;
  if (cell.mark && cell.glide && key) wrapper.attributes['data-eq-glide'] = key;
  if (semantics) describeTableCell(wrapper, cell, semantics);
  return decorate(cell as unknown as VisualNodeValue, wrapper);
}

/** A scrollbar's track and thumb, hidden until the window is measured (C# twin). */
function lowerTableScrollbar(inTable: boolean): HtmlNode {
  const thumb = element('div', {
    position: 'absolute',
    background: 'var(--eq-color-scrollbar-thumb)',
    'border-radius': '999px',
  });
  const track = element(
    'div',
    { display: 'none', position: 'absolute', background: 'var(--eq-color-scrollbar-track)' },
    [thumb],
  );
  // A table's or a grid's children are its rows: a scrollbar is a box among them, and nothing else.
  if (inTable) track.attributes['role'] = 'none';
  return track;
}

/**
 * An item of a scroller's line that fills its viewport (C# twin: FillsViewport): it never shrinks under its
 * content, and it grows to the viewport on the scroll axis unless it states a length there, a fixed size or
 * the window's (`px`, `100vh` or `calc`), which stands, as it does on Photon and across under the line's stretch.
 * Through a wrapper that draws no box, the items are the first descendants that draw one (#1158).
 * The shrink is REPLACED, not added: a rigid child already says `flex-shrink: 0`, and two classes for one
 * property would leave the winner to the stylesheet's order and write a class set the C# side does not.
 */
function fillsViewport(lowered: HtmlNode | null, horizontal: boolean): HtmlNode | null {
  if (!lowered) return null;
  // A wrapper that draws no box (an InView, an arm's gate) is not the line's item: its children are.
  if (drawsNoBox(lowered)) {
    for (const inner of lowered.children) fillsViewport(inner, horizontal);
    return lowered;
  }
  const own = atomicDeclaration(lowered, horizontal ? 'width' : 'height')?.trim();
  if (!own || !/(px|vh|vw)$|^calc\(/.test(own)) mergeAtomicDeclaration(lowered, 'flex-grow', '1');
  replaceAtomicDeclaration(lowered, 'flex-shrink', '0');
  return lowered;
}

/** Spec A6 mirror: native browser scrolling — overflow auto on the axis, hidden on the cross. */
function lowerScrollView(
  node: ScrollViewNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const horizontal = node.axis === 'horizontal';
  const children: HtmlNode[] = [];
  // Content that fills the viewport is the item of the scroller's flex line, and so is each ARM of an
  // adaptive child, whose gates are `display: contents` (C# twin: Place).
  const child = node.fillViewport
    ? placeChild(node.child, path + '/0', context, (arm, armPath) =>
        fillsViewport(lowerNode(arm, context, null, armPath), horizontal),
      )
    : lowerNode(node.child, context, null, path + '/0');
  if (child) children.push(child);
  const view = element(
    'div',
    {
      // The C# twin: a scroller takes the wheel, the drag and the touch, so it declares itself a
      // target — `pointer-events: none` inherits from any transparent row above it, and a
      // scroller that is not a target does not scroll.
      'pointer-events': 'auto',
      width: sizeValue(node.width),
      // A scroll view IS the window its parent gives it — never its content (native parity: the
      // realizer hands it layout bounds and clips always). Auto height would grow with content
      // and scroll nothing.
      height: sizeValue(node.height, true) ?? '100%',
      // …and never PUSHED wider than it either: a flex item's min-width defaults to auto, so one
      // long line grew the scroller and every ancestor instead of scrolling (C# twin).
      'min-width': '0',
      'min-height': '0',
      'max-width': '100%',
      // A size the app fixed on the line's axis is not squeezed (C# twin, #1186).
      'flex-shrink':
        (horizontalAxis === true && node.width?.kind === 'fixed') ||
        (horizontalAxis === false && node.height?.kind === 'fixed')
          ? '0'
          : undefined,
      'overflow-y': horizontal ? 'hidden' : 'auto',
      'overflow-x': node.axis === 'vertical' ? 'hidden' : 'auto',
      // The offset is the app's and the reader's, never the browser's guess: scroll anchoring moved
      // it whenever a windowed list swapped the rows above what was on screen (C# twin; Photon
      // anchors nothing).
      'overflow-anchor': 'none',
      // Content that FILLS the viewport is a flex line on the axis (C# twin): it grows to the content
      // box, which a scrollbar that takes space is outside of, so it never makes a scroller around it
      // scroll, and needs no percentage to resolve. Across, the line's stretch gives it the breadth.
      display: node.fillViewport ? 'flex' : undefined,
      'flex-direction': node.fillViewport ? (horizontal ? 'row' : 'column') : undefined,
    },
    children,
  );
  // The out-channels a WINDOWED LIST lives on (the native realizer has carried them all along):
  // the scroll event reports where the view is; the after-pass sweep reports how tall the
  // viewport turned out to be (and applies the initial offset once, on adoption — the browser
  // owns the position after that).
  if (node.onScrolled) {
    const onScrolled = node.onScrolled;
    view.events['scroll'] = ((event: Event) => {
      const target = event.target as HTMLElement;
      // C# declares the offset a float, and a HiDPI scroll offset is fractional: it enters as a
      // single, as every float-typed seam does (float-seams.spec.ts).
      // Counted from the reading start, so a horizontal view that reads right to left reports the distance
      // toward its end as a positive number, where its `scrollLeft` is negative (scrollOffsetOf).
      onScrolled(Math.fround(scrollOffsetOf(target, horizontal)));
    }) as EventHandler;
  }
  if (node.onViewportChanged || node.offset || node.request) {
    view.attributes['data-eq-scroll'] = declareScrollViewport(positionOf(context.frame, node), {
      horizontal,
      offset: node.offset,
      request: node.request ?? undefined,
      onViewportChanged: node.onViewportChanged ?? undefined,
    });
  }
  return view;
}

/** Spec A11 mirror: explicitly sized <img> with object-fit and the rrect clip. */
/**
 * The live surface (C# twin: EmitVisitor.EmitCameraPreview). Without a session it is the SAME
 * SurfaceSubtle placeholder Image degrades to — both realizers must agree, or hydration does not.
 * With one, a muted autoplaying video the after-pass sweep wires to its MediaStream by id.
 */
function lowerCameraPreview(node: CameraPreviewNode): HtmlNode {
  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);
  const sizing = atomicAttrs({
    width: px(node.width),
    height: px(node.height),
    'border-radius': hasRadius && radius ? radiusValue(radius) : undefined,
    'object-fit': 'cover',
    background: 'var(--eq-color-surface-subtle)',
  });

  if (!node.session) {
    return { tag: 'div', attributes: { ...sizing }, events: {}, children: [] };
  }
  return {
    tag: 'video',
    attributes: {
      ...sizing,
      'data-eq-camera': node.session.id,
      autoplay: '',
      muted: '',
      playsinline: '',
      'aria-label': node.label ?? '',
    },
    events: {},
    children: [],
  };
}

/** What a WebSandbox flag loosens of the frame's isolation: its `sandbox` token, in declaration order. */
/** WebSandbox.SameOrigin: the flag a frame that talks needs, so its document keeps its origin. */
const SAME_ORIGIN = 2;

const SANDBOX_TOKENS: ReadonlyArray<readonly [number, string]> = [
  [1, 'allow-scripts'],
  [SAME_ORIGIN, 'allow-same-origin'],
  [4, 'allow-forms'],
  [8, 'allow-popups'],
];

/**
 * What a WebSandbox flag hands the document of its page's: the features `allow` delegates to it
 * (Permissions Policy), in declaration order. A passkey is two features, signing in and creating one.
 */
const DELEGATED_FEATURES: ReadonlyArray<readonly [number, string]> = [
  [16, 'payment'],
  [32, 'camera'],
  [64, 'microphone'],
  [128, 'geolocation'],
  [256, 'fullscreen'],
  [512, 'clipboard-write'],
  [1024, 'publickey-credentials-get'],
  [1024, 'publickey-credentials-create'],
];

/**
 * A sandboxed iframe (C# twin: WebRealizer.LowerWebFrame). `sandbox` is ALWAYS emitted — empty
 * means fully locked — with one `allow-` token per flag that loosens the isolation, and a flag that
 * hands the document something of the page's writes its feature into `allow`, which is absent when
 * there is none (#1228). Both halves are pinned against web-frame-attributes.fixture.json, which the
 * C# realizer writes. The border is the frame's own 1990s default, so it goes.
 *
 * The content is ONE attribute and no precedence: WebContent is an address or a document and never
 * both. This doc used to say "inline document wins over source", which is what the node's two
 * nullable strings needed and what the type now makes unrepresentable.
 */
function lowerWebFrame(node: WebFrameNode, context: LoweringContext): HtmlNode {
  // A frame that talks to a document without an origin of its own is refused, naming the fix, in the
  // words the server's half uses (C# twin, pinned by web-frame-channel.fixture.json, #2078): no
  // message could be traced to it or addressed to it, and the channel would be silent.
  if (node.onMessage || node.post) {
    if (node.content?.isInline) {
      throw new Error(
        `The WebFrame "${node.title ?? ''}" talks (OnMessage or Post) to a document handed over whole, which has no ` +
          'origin of its own a message could be traced to or addressed to, so the channel would hear and send ' +
          'nothing. Load the document by address, with WebContent.Url, or drop OnMessage and Post (#2078).',
      );
    }
    if (!(node.sandbox & SAME_ORIGIN)) {
      throw new Error(
        `The WebFrame "${node.title ?? ''}" talks (OnMessage or Post), and its Sandbox lacks WebSandbox.SameOrigin: ` +
          'the browser gives its document an opaque origin, so no message could be traced to it or addressed to ' +
          'it, and the channel would hear and send nothing. Add WebSandbox.SameOrigin to its Sandbox, or drop ' +
          'OnMessage and Post (#2078).',
      );
    }
  }
  const tokens = SANDBOX_TOKENS.filter(([flag]) => node.sandbox & flag).map(([, token]) => token);
  const features = DELEGATED_FEATURES.filter(([flag]) => node.sandbox & flag).map(([, feature]) => feature);

  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);

  const attributes: Record<string, string> = {
    ...atomicAttrs({
      // A document takes the pointer, as a scroller does (C# twin): `none` inherits from any
      // transparent row or column above, and a frame that is not a target passed every press to the
      // page behind it (#2078).
      'pointer-events': 'auto',
      width: sizeValue(node.width),
      height: sizeValue(node.height, true),
      'flex-shrink': rigid(node.width, node.height),
      border: '0',
      display: 'block',
      'border-radius': hasRadius && radius ? radiusValue(radius) : undefined,
    }),
    sandbox: tokens.join(' '),
    title: node.title ?? '',
  };
  if (features.length > 0) attributes['allow'] = features.join('; ');
  // ONE attribute, no precedence: WebContent is an address or a document and never both.
  if (node.content?.value) attributes[node.content.isInline ? 'srcdoc' : 'src'] = node.content.value;

  // The channel to the document (#2078): declared on the position's state and stamped on the iframe,
  // which the after-pass commit finds once the pass is written. A frame that talks to a document
  // without its own origin was refused above, so what is left without an address here is a frame
  // given none yet. A frame that stops asking lets go of what its position kept, so a dropped
  // callback is never called.
  const address = node.content && !node.content.isInline ? node.content.value : '';
  if (address && (node.onMessage || node.post)) {
    attributes['data-eq-frame'] = declareFrameChannel(positionOf(context.frame, node), {
      address,
      onMessage: node.onMessage ?? undefined,
      post: node.post ?? undefined,
    });
  } else {
    const position = context.frame?.elementAt(node);
    if (position) releaseFrameChannel(position);
  }

  return { tag: 'iframe', attributes, events: {}, children: [] };
}

function lowerImage(node: ImageNode): HtmlNode {
  const fit = node.fit === 'contain' ? 'contain' : node.fit === 'stretch' ? 'fill' : 'cover';
  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);
  // The focal point and the zoom (C# twin, #1785): `object-position` holds the picture's point at the
  // same fraction of the box, a scale around it zooms, and a zoomed picture is clipped by a frame of the
  // box's size that carries the radius. Each fraction is the single product the server writes.
  const focal = node.focalPoint ?? { x: 0.5, y: 0.5 };
  const zoom = node.zoom ?? 1;
  const zoomed = zoom !== 1;
  const held = Math.fround(focal.x) !== 0.5 || Math.fround(focal.y) !== 0.5 || zoomed;
  const origin = held ? `${num(Math.fround(focal.x) * 100)}% ${num(Math.fround(focal.y) * 100)}%` : undefined;
  const radiusCss = hasRadius && radius ? radiusValue(radius) : undefined;
  const sizing = atomicAttrs({
    width: px(node.width),
    height: px(node.height),
    'border-radius': zoomed ? undefined : radiusCss,
    'object-fit': fit,
    'object-position': origin,
    transform: zoomed ? `scale(${num(zoom)})` : undefined,
    'transform-origin': zoomed ? origin : undefined,
  });
  const framed = (picture: HtmlNode): HtmlNode =>
    zoomed
      ? {
          tag: 'span',
          attributes: {
            ...atomicAttrs({
              display: 'inline-block',
              width: px(node.width),
              height: px(node.height),
              overflow: 'hidden',
              'border-radius': radiusCss,
            }),
          },
          events: {},
          children: [picture],
        }
      : picture;
  const light: HtmlNode = {
    tag: 'img',
    attributes: { ...sizing, src: node.source, alt: node.label ?? '' },
    events: {},
    children: [],
  };
  if (!node.darkSource) return framed(light);

  // A PAIR of artworks (C# twin): both ship, the generated .eq-themed-* rules show one — the OS
  // preference by default, the app's forced data-theme when it set one.
  light.attributes['class'] = light.attributes['class']
    ? `${light.attributes['class']} eq-themed-light`
    : 'eq-themed-light';
  // The dark artwork takes the light one's SIZING as well as its own class (C# twin: one Style for
  // both). Spread first and then replaced, the class lost the sizing, so on a client-rendered page in
  // dark mode the artwork drew at its natural size.
  const dark: HtmlNode = {
    tag: 'img',
    attributes: {
      ...sizing,
      class: sizing.class ? `${sizing.class} eq-themed-dark` : 'eq-themed-dark',
      src: node.darkSource,
      alt: node.label ?? '',
    },
    events: {},
    children: [],
  };
  return framed({
    tag: 'span',
    attributes: { ...atomicAttrs({ display: 'contents' }) },
    events: {},
    children: [light, dark],
  });
}

/** The one revolution the eight bars stagger over — the C# `Spinner.RevolutionMs`, which divides by
 * eight into each bar's delay. A hand copy, and it may be one: the delays decide the atomic class
 * NAMES, and both suites pin those literally, so a value that drifts from the C# one fails on both
 * sides rather than quietly staggering by a different amount. */
const RevolutionMs = 800;

/** Spec B15 mirror: 8 rrect bars in the 16 viewBox, phase stagger via per-bar negative
 * animation-delays over the generated 800ms fade — byte parity with the C# SSR realizer. */
function lowerSpinner(node: SpinnerNode): HtmlNode {
  const svg: HtmlNode = {
    tag: 'svg',
    attributes: {
      ...atomicAttrs(
        {
          width: px(node.size),
          height: px(node.size),
          color: node.color ? tokenValue(node.color) : undefined,
        },
        'eq-spinner',
      ),
      viewBox: '0 0 16 16',
      fill: 'currentColor',
      'aria-hidden': 'true',
    },
    events: {},
    children: [],
  };
  for (let i = 0; i < 8; i++) {
    svg.children.push({
      tag: 'rect',
      attributes: {
        // DECLARATIONS, not a string: the C# twin sets `AnimationDelay` on an HtmlStyle, which the
        // atomizer turns into a shared class, and a hand-built style here made the same bar carry a
        // class from the server and an inline style from the browser. Eight delays means eight
        // classes, reused by every spinner on the page rather than repeated per element.
        //
        // A class only holds this delay because the stylesheet lets it. An inline style outranks
        // every selector, so the string here used to win by accident, while the SERVER's class lost
        // to `.eq-spinner rect` and the bars fell into phase. That rule is longhands now, and a
        // guard in the C# suite keeps anything else from setting a bar's delay.
        ...atomicAttrs({ 'animation-delay': `-${(i * RevolutionMs) / 8}ms` }),
        x: '7',
        y: '0',
        width: '2',
        height: '5',
        rx: '1',
        transform: `rotate(${i * 45} 8 8)`,
      },
      events: {},
      children: [],
    });
  }
  return svg;
}

/** Spec A10 mirror: inline SVG, registry path, fill=currentColor riding the color token. */
function lowerIcon(node: IconNode, context: LoweringContext): HtmlNode {
  // Its own size, else the box's, else 24 (C# `Icon.SizeUnder`, #1577).
  const size = node.size ?? context.content?.iconSize ?? 24;
  return lowerGlyph(node.glyph, size, size, node.color ?? null, node.label ?? null);
}

/** The shape both an icon and a vector draw as — the C# `LowerGlyph`, box included. */
function lowerGlyph(
  glyph: IconGlyphValue,
  width: number,
  height: number,
  color: ColorTokenValue | null,
  label: string | null,
): HtmlNode {
  const attributes: Record<string, string | undefined> = {
    ...atomicAttrs({
      // Block, not inline — the C# realizer says why; the two lowerings must agree byte-for-byte.
      display: 'block',
      width: px(width),
      height: px(height),
      color: color ? tokenValue(color) : undefined,
      // A glyph that points along the reading turns where its element reads right to left (C# twin,
      // #1569): the sign is `--eq-inline`, inherited from the nearest [dir], so it stays put inside a
      // dir="ltr" surface and follows a culture switch with no new build. The individual `scale`
      // property composes with any `transform` the glyph's author or parent writes.
      scale: glyph.matchTextDirection ? 'var(--eq-inline, 1) 1' : undefined,
    }),
    viewBox: glyph.viewBox ?? '0 0 24 24',
  };
  // Fill glyphs are alpha masks; stroke glyphs are the outline family (2dp round — spec §07).
  if (glyph.style === 'stroke') {
    attributes['fill'] = 'none';
    attributes['stroke'] = 'currentColor';
    attributes['stroke-width'] = String(glyph.strokeWidth ?? 2);
    attributes['stroke-linecap'] = 'round';
    attributes['stroke-linejoin'] = 'round';
  } else {
    attributes['fill'] = 'currentColor';
  }
  // A10 (C# twin): a labelled glyph announces as an IMAGE — a name with no role is a name the
  // accessibility tree cannot place.
  if (label) {
    attributes['aria-label'] = label;
    attributes['role'] = 'img';
  } else attributes['aria-hidden'] = 'true';

  return {
    tag: 'svg',
    attributes,
    events: {},
    children: [
      {
        tag: 'path',
        // The fill's rule, as the C# twin writes it (#1210).
        attributes: glyph.evenOdd ? { d: glyph.path, 'fill-rule': 'evenodd' } : { d: glyph.path },
        events: {},
        children: [],
      },
    ],
  };
}

/**
 * Mirror of the C# `LowerDrawing`. The shapes the file left as `currentColor` stay the WORD, so the
 * `color` on the wrapper answers them — that is what makes a monochrome mark follow the theme.
 */
/**
 * Every gradient the DOCUMENT paints with, in one container — the twin of the C# GradientSink, and
 * the same shape the atomic styles use: adopt what the server left, add only what is missing.
 *
 * A `<defs>` inside each drawing deduplicates within that drawing and nowhere else, and an
 * AdaptiveNode puts every arm in the page: `url(#id)` binds to the FIRST in document order, which
 * is the arm the media query hides, and a paint server that is not rendered paints nothing.
 *
 * Creating a SECOND container would bring the bug back through the other door — two defs with one
 * id — so the server's is adopted when it is there, and its ids are seeded as already-known.
 */
const SVG_NS = 'http://www.w3.org/2000/svg';
const knownGradients = new Set<string>();
let gradientDefs: Element | null = null;

function gradientRegistry(): Element | null {
  if (typeof document === 'undefined') return null;
  // Cached, but only while it is still IN the document: a detached container answers appendChild
  // happily and paints nothing, which is the silent half of this whole class of bug.
  if (gradientDefs?.isConnected) return gradientDefs;
  gradientDefs = null;

  let container = document.getElementById('eq-vectors');
  if (container) {
    for (const declared of container.querySelectorAll('[id]')) knownGradients.add(declared.id);
  } else {
    // Nothing in this document declares anything yet, whatever an older one did.
    knownGradients.clear();
    container = document.createElementNS(SVG_NS, 'svg') as unknown as HTMLElement;
    // setAttribute, not `.id =`: an SVG element's id is an attribute like any other, and assigning
    // the property is not the same thing everywhere.
    container.setAttribute('id', 'eq-vectors');
    container.setAttribute('width', '0');
    container.setAttribute('height', '0');
    container.setAttribute('aria-hidden', 'true');
    // Out of flow and zero-sized, NEVER display:none — see above. Through the CSSOM, which a
    // Content-Security-Policy does not govern, rather than a style attribute, which it does (#1268).
    container.style.cssText = 'position:absolute;overflow:hidden';
    document.body.appendChild(container);
  }

  gradientDefs = container.querySelector('defs');
  if (!gradientDefs) {
    // A container with no defs is a container that declares nothing: whatever was believed known
    // is not in this document.
    knownGradients.clear();
    for (const declared of container.querySelectorAll('[id]')) knownGradients.add(declared.id);
    gradientDefs = document.createElementNS(SVG_NS, 'defs');
    container.appendChild(gradientDefs);
  }
  return gradientDefs;
}

/** Declares one run for the document, once. Content-addressed id, so a repeat is a no-op. */
function ensureGradient(id: string, paint: VectorPaintValue): void {
  // The registry is asked FIRST: what is "already known" is only true of the document that holds
  // the container, and this set outlives it. Checking the set first meant a container that had gone
  // away was never rebuilt — every gradient after that was believed declared and was not.
  const defs = gradientRegistry();
  if (!defs) return;
  if (knownGradients.has(id)) return;
  knownGradients.add(id);
  defs.appendChild(domFromNode(gradientElement(id, paint)));
}

/** The HtmlNode the twin already builds, as real SVG DOM — namespaced, or the browser treats a
 * `<linearGradient>` as an unknown HTML element and the paint never resolves. */
function domFromNode(node: HtmlNode): Element {
  const element = document.createElementNS(SVG_NS, node.tag);
  for (const [name, value] of Object.entries(node.attributes))
    if (value !== undefined) element.setAttribute(name, value);
  for (const child of node.children) element.appendChild(domFromNode(child as HtmlNode));
  return element;
}

/** W3: the app's own drawing as one inline `<svg>`, with its pointer handlers attached. */
function lowerCanvas(node: CanvasNodeValue, context: LoweringContext): HtmlNode {
  // Its position's id keys its element, as its path did, so a canvas that takes another's place is
  // given an element of its own; and, when it fills, the drawing the after-pass makes once it is
  // measured.
  const position = positionOf(context.frame, node);
  const id = String(position.id);
  const width = node.width?.kind === 'fixed' ? node.width.value : 0;
  const height = node.height?.kind === 'fixed' ? node.height.value : 0;
  const measured = width > 0 && height > 0;

  // A FIXED canvas knows its box here, so it draws once and SSR carries the final picture. A
  // FILLING one does not — CSS decides its box after this markup exists — so it is DECLARED and
  // drawn again the moment the element has been measured (see canvas-surface). Drawing it now at
  // zero would put every `p.size.width / 2` in the top-left corner and leave it there.
  const painter = new DomCanvasPainter(width, height);
  if (measured) node.draw(painter);
  else declareCanvas(position, { draw: node.draw });

  // Whether anything listens decides the pointer declaration below, so it is settled BEFORE the
  // style is built rather than appended to a finished string.
  const listens = Boolean(
    node.onPointerDown || node.onPointerMove || node.onPointerUp || node.onPointerLeave,
  );
  // Handlers that follow a drag, a press and a move, claim the finger (C# twin, #1786).
  const drags = Boolean(node.onPointerDown && node.onPointerMove);

  const attributes: Record<string, string | undefined> = {
    // DECLARATIONS, not a hand-built string: `atomicAttrs` hashes each (property, value) into the
    // same atomic class the C# atomizer produces for the same pair, so one canvas is one set of
    // shared classes whichever side rendered it. Written as a string, the client emitted an inline
    // style where SSR had emitted classes — the same element styled two ways depending on who drew
    // it, which is exactly what the atomizer exists to prevent.
    ...atomicAttrs({
      display: 'block',
      width: width > 0 ? px(width) : '100%',
      height: height > 0 ? px(height) : '100%',
      // A canvas that listens TAKES the pointer, and one that does not stays out of the way.
      // `pointer-events` inherits, and a layout node that paints nothing disclaims it (see
      // LowerFlex), so an interactive canvas inside almost any layout inherited the disclaimer and
      // went mute: the handlers were never called and the arithmetic behind them stayed right,
      // which is how a green suite kept saying nothing was wrong. Photon needs neither line — it
      // registers a region per canvas and skips one with no handlers — so this is the same rule
      // said in the DOM's language. The C# realizer writes the identical pair.
      'pointer-events': listens ? 'auto' : 'none',
      // A finger's drag is the canvas's, not the page's, when its handlers follow one (#1786): with
      // the default `touch-action` a phone scrolled the sheet and cancelled the pointer stream they
      // were following. A canvas that only hovers or only takes a press leaves the finger to the
      // page. The C# realizer writes the same declaration.
      'touch-action': drags ? 'none' : undefined,
    }),
  };
  // A viewBox only when the box is known: a filling canvas draws in the same coordinates the
  // browser lays out, so nothing should scale.
  if (measured) attributes['viewBox'] = `0 0 ${num(width)} ${num(height)}`;
  // The marker the surface controller finds after the DOM is written.
  if (!measured) attributes['data-eq-canvas-fill'] = id;
  if (node.label) {
    attributes['role'] = 'img';
    attributes['aria-label'] = node.label;
  } else {
    attributes['aria-hidden'] = 'true';
  }
  if (listens) attributes['data-eq-canvas'] = '1';

  // The pointer, in the CANVAS's coordinates. `getBoundingClientRect` is what turns the page's
  // point into the canvas's — the browser's equivalent of the host subtracting the box's origin.
  const local = (event: PointerEvent, pressed: boolean): CanvasPointer => {
    const target = event.currentTarget as SVGElement | null;
    const box = target?.getBoundingClientRect();
    // The same expression the key path uses — an app that gestures differently under ⌘ must read
    // the same number wherever it asks, and this reported a constant 0 before.
    const modifiers = modifiersOf(event);
    return new CanvasPointer(
      event.clientX - (box?.left ?? 0),
      event.clientY - (box?.top ?? 0),
      pressed,
      modifiers,
    );
  };

  const events: HtmlNode['events'] = {};
  if (listens) {
    // The press is captured whenever the canvas listens for ANYTHING, not only when it listens for
    // the press itself: on Photon `PressDown` sets the pressed canvas unconditionally, so a canvas
    // with only OnPointerMove/OnPointerUp still owns the drag that leaves its box. Installing this
    // handler only for onPointerDown made the web disagree with a case the native tests pin.
    events['pointerdown'] = (event) => {
      const pointer = event as PointerEvent;
      (pointer.currentTarget as Element | null)?.setPointerCapture?.(pointer.pointerId);
      node.onPointerDown?.(local(pointer, true));
    };
  }
  if (node.onPointerMove) {
    events['pointermove'] = (event) => {
      const pointer = event as PointerEvent;
      node.onPointerMove?.(local(pointer, pointer.buttons !== 0));
    };
  }
  if (node.onPointerUp) {
    events['pointerup'] = (event) => node.onPointerUp?.(local(event as PointerEvent, false));
  }
  if (node.onPointerLeave) {
    events['pointerleave'] = () => node.onPointerLeave?.();
  }
  return { tag: 'svg', attributes, events, children: painter.shapes, key: id };
}

function lowerDrawing(node: DrawingNode): HtmlNode {
  const artwork = node.artwork;
  // The C# LowerDrawing twin: a dp width is the box, both axes in px; a fill width is `100%`, and
  // the artwork's own aspect decides the height unless the author did.
  const width = typeof node.width === 'number' ? { kind: 'fixed' as const, value: node.width } : node.width;
  const aspect = artworkAspect(artwork);
  const fixed = width.kind === 'fixed';
  const attributes: Record<string, string | undefined> = {
    ...atomicAttrs({
      display: 'block',
      width: fixed ? px(width.value) : sizeValue(width),
      height: fixed
        ? px(node.height > 0 ? node.height : width.value / aspect)
        : node.height > 0 ? px(node.height) : undefined,
      'aspect-ratio': !fixed && !(node.height > 0) ? num(aspect) : undefined,
      color: node.tint ? tokenValue(node.tint) : undefined,
    }),
    viewBox: `${num(artwork.minX)} ${num(artwork.minY)} ${num(artwork.width)} ${num(artwork.height)}`,
    preserveAspectRatio: 'none',
    fill: 'none',
  };
  // A drawing whose shapes are inputs is a GROUP of controls, never hidden (C# twin, #674).
  const hasInputs = (artwork.shapes ?? []).some((shape) => shape.onPressed != null);
  if (hasInputs) attributes['role'] = 'group';
  if (node.label) attributes['aria-label'] = node.label;
  else if (!hasInputs) attributes['aria-hidden'] = 'true';

  // Every run the artwork paints with, declared once, in first-use order — the C# realizer keys the
  // same map by the same id, so the two markups match and hydration patches nothing.
  const runs = drawingRuns(artwork);

  // With a document, the runs go to its ONE container; without one — a unit test, a lowering asked
  // for its shape rather than for a page — they stay inline, exactly as the C# realizer does when
  // no sink is armed.
  const inDocument = typeof document !== 'undefined';
  if (inDocument) for (const [id, value] of runs) ensureGradient(id, value);

  const defs: HtmlNode[] =
    runs.size === 0 || inDocument
      ? []
      : [
          {
            tag: 'defs',
            attributes: {},
            events: {},
            children: [...runs].map(([id, value]) => gradientElement(id, value)),
          },
        ];

  return {
    tag: 'svg',
    attributes,
    events: {},
    children: [
      ...defs,
      ...drawingShapes(artwork).map((path, index) => {
        const shape = (artwork.shapes ?? [])[index];
        if (shape.onPressed != null) makeShapeInput(path, shape);
        return path;
      }),
    ],
  };
}

/**
 * Mirror of the C# `MakeInput` (#674): an input shape is a button the browser tests by its path
 * (`visibleFill`, Photon's `Path.contains`), a Tab stop Enter and Space press, named by its label and
 * stating its toggle state as pressed-ness; `eq-shape` is the class the theme's focus ring strokes, and
 * the hover is the shape's own diff under `:hover`, through the members a path has.
 */
function makeShapeInput(path: HtmlNode, shape: VectorShapeValue): void {
  Object.assign(path.attributes, atomicAttrs({ 'pointer-events': 'visibleFill', cursor: 'pointer' }, 'eq-shape'));
  path.attributes['role'] = 'button';
  path.attributes['tabindex'] = '0';
  if (shape.label) path.attributes['aria-label'] = shape.label;
  if (shape.selected != null) path.attributes['aria-pressed'] = shape.selected ? 'true' : 'false';
  const pressed = shape.onPressed!;
  path.events['click'] = (() => pressed()) as unknown as EventHandler;
  // A path is not a button, so the browser presses it on no key of its own: Enter and Space do here,
  // and Space scrolls the page no more than it does on a button.
  path.events['keydown'] = ((event: KeyboardEvent) => {
    if (event.key !== 'Enter' && event.key !== ' ') return;
    event.preventDefault();
    pressed();
  }) as unknown as EventHandler;
  if (shape.hover) {
    const classes = atomizePseudo(':hover', shapeHoverEntries(shape.hover));
    if (classes) path.attributes['class'] = `${path.attributes['class']} ${classes}`;
  }
}

/** The C# `ShapeHoverDeclarations`, in its order: fill, stroke colour and width, opacity. */
function shapeHoverEntries(hover: StyleDiffValue): Record<string, string | undefined> {
  const entries: Record<string, string | undefined> = {};
  if (hover.background) entries['fill'] = tokenValue(hover.background);
  if (hover.borderColor) entries['stroke'] = tokenValue(hover.borderColor);
  if (hover.borderWidth != null) entries['stroke-width'] = num(hover.borderWidth);
  if (hover.opacity != null) entries['opacity'] = num(hover.opacity);
  return entries;
}

/** Spec A3 mirror of the C# WebRealizer: single-cell grid stack + absolute Positioned anchors. */
function lowerStack(node: StackNode, context: LoweringContext, path: string): HtmlNode {
  const alignIndex: Record<string, number> = {
    topStart: 0,
    topCenter: 1,
    topEnd: 2,
    centerStart: 3,
    center: 4,
    centerEnd: 5,
    bottomStart: 6,
    bottomCenter: 7,
    bottomEnd: 8,
  };
  const index = alignIndex[node.align] ?? 0;
  const flexWord = (part: number) =>
    part === 1 ? 'center' : part === 2 ? 'flex-end' : 'flex-start';
  const cellJustify = flexWord(index % 3);
  const cellAlign = flexWord(Math.trunc(index / 3));

  const children: HtmlNode[] = [];
  const stackChildren = node.children ?? [];
  for (let i = 0; i < stackChildren.length; i++) {
    const layer = lowerLayer(
      stackChildren[i],
      i + 1,
      context,
      path + '/' + i,
      cellJustify,
      cellAlign,
    );
    if (layer) children.push(layer);
  }

  return element(
    'div',
    {
      display: 'grid',
      position: 'relative',
      top: undefined,
      width: sizeValue(node.width),
      height: sizeValue(node.height, true),
      'flex-shrink': rigid(node.width, node.height),
    },
    children,
  );
}

/**
 * One LAYER of a stack at `depth` (the C# `LowerLayer` twin): a Positioned child anchored at its
 * offsets, anything else in the single cell. An AdaptiveNode is no layer of its own — its gates are
 * display:contents, so each ARM is a layer, placed by this same rule inside its gate at the node's
 * depth (#671).
 */
function lowerLayer(
  raw: VisualNodeValue,
  depth: number,
  context: LoweringContext,
  path: string,
  cellJustify: string,
  cellAlign: string,
): HtmlNode | null {
  // Through the COMPONENT to what it builds, exactly as the C# realizer does — `Positioned` is a
  // contract with the parent, and one returned by a component was not recognised. Read from the
  // frame, so what lowers here is what the instance its position keeps built.
  const resolved = resolveStackChild(raw, context);
  if (!resolved) return null;
  // What the component built is lowered inside its position, as its own lowering lowers it.
  return frameOf(context).within(resolved.position, () =>
    lowerResolvedLayer(raw, resolved.node, depth, context, path, cellJustify, cellAlign),
  );
}

/** A stack layer once its component, if it is one, is read through to what its position built. */
function lowerResolvedLayer(
  raw: VisualNodeValue,
  child: VisualNodeValue,
  depth: number,
  context: LoweringContext,
  path: string,
  cellJustify: string,
  cellAlign: string,
): HtmlNode | null {
  // A component the stack expanded is decorated as the funnel decorates one, on the element of what
  // it built, after that node's own (C# twin, #940).
  const asComponent = (lowered: HtmlNode | null): HtmlNode | null =>
    raw === child ? lowered : decorate(raw, lowered);
  if (child.nodeKind === 'adaptive') {
    // Checked AFTER the component is resolved, because a component may build one: the arms are
    // then the layers of the stack the component stands in.
    return asComponent(
      placeChild(child, path, context, (arm, armPath) =>
        lowerLayer(arm, depth, context, armPath, cellJustify, cellAlign),
      ),
    );
  }
  if (child.nodeKind === 'positioned') {
    const positioned = child as PositionedNode;
    const lowered = lowerNode(positioned.child, context, null, path + '/0');
    if (!lowered) return null;
    // An absolutely-positioned box with ONE edge shrink-wraps; with two it spans between them.
    // Native measures a positioned child against the stack's full extent, so a child that FILLS is
    // the stack's width there and its own content's width here — the same tree, two geometries
    // (C# twin).
    const filling = fills(positioned.child);
    const has = (point: number | null | undefined, fraction: number | null | undefined) =>
      point != null || fraction != null;
    const spanX = filling.width && has(positioned.start, positioned.startFraction) !== has(positioned.end, positioned.endFraction);
    const spanY = filling.height && has(positioned.top, positioned.topFraction) !== has(positioned.bottom, positioned.bottomFraction);
    // A translate is of the element's own box: when both edges of an axis stretch the anchor around
    // a child that does not fill, the shift goes on a child-sized wrapper (C# twin).
    const stretched =
      (has(positioned.start, positioned.startFraction) && has(positioned.end, positioned.endFraction) && !filling.width) ||
      (has(positioned.top, positioned.topFraction) && has(positioned.bottom, positioned.bottomFraction) && !filling.height);
    const shifted = shift(positioned.shiftX ?? 0, positioned.shiftY ?? 0);
    const anchor = element(
      'div',
      {
        position: 'absolute',
        // Spec S7 (C# twin): explicit stacking WINS; otherwise the child's own depth.
        'z-index': `${(positioned.layer ?? 0) !== 0 ? positioned.layer : depth}`,
        // A point, a fraction of the stack, or both (C# TokenCss.Edge twin).
        top: edge(positioned.top, positioned.topFraction) ?? (spanY ? '0' : undefined),
        // The start and the end from the side the text starts and ends on, so they mirror (C# twin, #1568).
        'inset-inline-end': edge(positioned.end, positioned.endFraction) ?? (spanX ? '0' : undefined),
        bottom: edge(positioned.bottom, positioned.bottomFraction) ?? (spanY ? '0' : undefined),
        'inset-inline-start': edge(positioned.start, positioned.startFraction) ?? (spanX ? '0' : undefined),
        transform: stretched ? undefined : shifted,
      },
      [
        stretched && shifted
          ? element('div', { width: filling.width ? undefined : 'fit-content', transform: shifted }, [lowered])
          : lowered,
      ],
    );
    // The ANCHOR is the Positioned's element, so it carries what the funnel writes on every node's
    // element: its key, its bookmark and its origin (C# twin, #940).
    return asComponent(decorate(positioned, anchor));
  }
  const lowered = asComponent(lowerNode(child, context, null, path));
  if (!lowered) return null;
  const caps = cappedByTheStack(child);
  // The cell IS the stack's available space (native MeasureStack contract): stretched to the grid
  // cell, aligning its child via flex — Fill children cover, hug children anchor.
  return element(
    'div',
    {
      'grid-area': '1 / 1',
      display: 'flex',
      'justify-content': cellJustify,
      'align-items': cellAlign,
      width: '100%',
      height: '100%',
      // …and may not grow PAST it, on an axis the stack caps its layer: a grid item's automatic
      // minimum size is min-content, so a layer holding a scroller would size the track to the
      // scroller's CONTENT and swell the stack to the widest line in the file. On any other axis the
      // layer's size counts toward the stack's own minimum, as it does natively (C# twin, #698).
      'min-width': caps.width ? '0' : undefined,
      'min-height': caps.height ? '0' : undefined,
      // Spec A3 (C# twin): paint order IS child order — a child with backdrop-filter/filter/opacity
      // creates a stacking context that CSS would otherwise paint above every plain sibling drawn
      // after it (a blurred scrim covering its own dialog).
      'z-index': `${depth}`,
      // A cell whose LAYER is intangible is intangible too (C# twin). The cell stretches to the
      // whole stack and carries the layer's z-index, so a closed Drawer — a bare Box, see
      // paintsNothing — covered the viewport with an invisible interactive rectangle. The layer is
      // read through every layout-transparent wrapper (layerCore): an OpacityMask around that box
      // left the cell taking the presses meant for what lies under it (#1938).
      'pointer-events': (() => {
        const core = layerCore(child);
        return core.nodeKind === 'box' && paintsNothing(core as BoxNode) ? 'none' : undefined;
      })(),
    },
    [lowered],
  );
}

/**
 * What a stack's layer draws, seen through every wrapper the vocabulary calls layout-transparent (C# `LayerCore`,
 * which reads `IsLayoutTransparent`): the node those wrappers stand in for. Its cases are the C# set, compared with
 * it by `TheBrowsersLayerCore_SeesThroughEveryTransparentWrapper`.
 */
function layerCore(node: VisualNodeValue): VisualNodeValue {
  switch (node.nodeKind) {
    case 'pressable':
    case 'adjustable':
    case 'progress':
    case 'liveRegion':
    case 'group':
    case 'mergeSemantics':
    case 'excludeSemantics':
    case 'labelPart':
    case 'descriptionPart':
    case 'semantics':
    case 'hoverable':
    case 'dropTarget':
    case 'contextTarget':
    case 'listener':
    case 'rawGestureDetector':
    case 'sortable':
    case 'sortableItem':
    case 'dropZone':
    case 'dragItem':
    case 'simulated':
    case 'opacityMask':
    case 'layoutId':
    case 'inFlow':
    case 'inView':
    case 'flexible':
    case 'loopMotion':
    case 'safeArea':
    case 'draggable':
    case 'dragDismiss':
    case 'link':
    case 'pinned':
    case 'presence':
    case 'shortcut':
    case 'codeSurface':
    case 'sheetSurface': {
      const child = (node as unknown as { child?: VisualNodeValue | null }).child;
      return child ? layerCore(child) : node;
    }
    default:
      return node;
  }
}

/**
 * The axes a Stack caps a layer on (C# `CappedByTheStack`): one its child fills, one a scroller hugs,
 * since a scroller is as wide as the smaller of its content and the room it has, and either axis of
 * a layer that holds a scroller further down, whose content would size the track the same way.
 */
function cappedByTheStack(child: VisualNodeValue): { width: boolean; height: boolean } {
  const filling = fills(child);
  if (child.nodeKind === 'scrollView') {
    const scroller = child as ScrollViewNode;
    const hugs = (size: { kind?: string } | null | undefined) => (size?.kind ?? 'hug') === 'hug';
    return {
      width: filling.width || hugs(scroller.width),
      height: filling.height || hugs(scroller.height),
    };
  }
  // A size the layer fixed bounds the track already, and counts toward the stack's minimum.
  const fixed = fixedSize(child);
  return holdsAScroller(child) ? { width: !fixed.width, height: !fixed.height } : filling;
}

/** Whether a layer declares a fixed size on each axis, through what takes its child's size (C# `FixedSize`). */
function fixedSize(node: VisualNodeValue): { width: boolean; height: boolean } {
  const { nodeKind, child, style, width, height } = node as VisualNodeValue & {
    child?: VisualNodeValue | null;
    style?: { width?: { kind?: string }; height?: { kind?: string } };
    width?: { kind?: string };
    height?: { kind?: string };
  };
  switch (nodeKind) {
    case 'box':
      return { width: style?.width?.kind === 'fixed', height: style?.height?.kind === 'fixed' };
    case 'row':
    case 'column':
      return { width: width?.kind === 'fixed', height: height?.kind === 'fixed' };
    case 'overlay':
    case 'positioned':
    case 'tableViewCell':
    case 'scrollView':
      return { width: false, height: false };
    default:
      return child ? fixedSize(child) : { width: false, height: false };
  }
}

/**
 * Whether a scroller stands in this layer, down through what takes its children's size (C#
 * `HoldsAScroller`). What a component builds is its own: a stack resolves the layer's component, and
 * the ones further down have not built yet, on either side.
 */
function holdsAScroller(node: VisualNodeValue): boolean {
  const { nodeKind, child, children } = node as VisualNodeValue & {
    child?: VisualNodeValue | null;
    children?: VisualNodeValue[];
  };
  switch (nodeKind) {
    case 'scrollView':
    case 'tableViewport':
      return true;
    case 'row':
    case 'column':
      return (children ?? []).some(holdsAScroller);
    // A wrapper with geometry of its own: the C# `IsLayoutTransparent` exceptions.
    case 'overlay':
    case 'positioned':
    case 'tableViewCell':
      return false;
    default:
      return child ? holdsAScroller(child) : false;
  }
}

function textLeaf(content: string): HtmlNode {
  return { tag: '#text', attributes: {}, events: {}, children: [], textContent: content };
}

/** The C# PointerCursor member names (camelCase over the wire) → the CSS keywords they mirror. */
function cssCursor(cursor: string): string {
  switch (cursor) {
    case 'colResize':
      return 'col-resize';
    case 'rowResize':
      return 'row-resize';
    case 'notAllowed':
      return 'not-allowed';
    default:
      return cursor; // pointer, text, crosshair — already the CSS keyword
  }
}

/** The twin of C# `WebRealizer.PaintsNothing`: a box with no content and nothing painted. */
function paintsNothing(box: BoxNode): boolean {
  const style = box.style ?? ({} as BoxStyleValue);
  return (
    !box.child &&
    !style.background &&
    !style.gradient &&
    !style.glow &&
    !(style.patterns && style.patterns.length > 0) &&
    !(style.borderWidth && style.borderWidth > 0) &&
    !(style.elevation && style.elevation > 0)
  );
}

/** A builder's box: one that fills on both axes and holds nothing else (C# `UnbuiltBuilder`). */
const BUILDER_BOX_STYLE = { width: { kind: 'fill', value: 0 }, height: { kind: 'fill', value: 0 } } as BoxStyleValue;

/**
 * A `LayoutBuilder` (#1555): the box that fills on both axes, holding what the builder answers for the
 * room the browser last measured it at, shown in the position's slot as a layer is. Before the first
 * measurement it holds nothing, which is what the server writes, so hydration adopts it. The box is
 * marked for the pass's commit, which measures it (layout-builders.ts); a box the server wrote carries
 * no mark, and the client's adds it, as a canvas's.
 */
function lowerLayoutBuilder(node: LayoutBuilderValue, context: LoweringContext, path: string): HtmlNode {
  const { id, state } = declareLayoutBuilder(positionOf(frameOf(context), node));
  const built = state.childFor(node, node.builder);
  const child = built ? showLayer(node, built, context) : null;
  const box = lowerBox({ nodeKind: 'box', style: BUILDER_BOX_STYLE, child }, context, path);
  box.attributes['data-eq-layout-builder'] = id;
  return box;
}

/**
 * A custom layout (#1556; C# twin `LowerCustomLayout`): the box that fills on both axes, positioned and hidden until
 * the pass's commit places its children, each in a wrapper at the origin that passes the pointer through, with the
 * box its bounds are set on inside it. The box is marked for the commit (custom-layouts.ts); the server writes no
 * mark, and the client's adds it, as a builder's.
 */
function lowerCustomLayout(
  node: object,
  delegate: MultiChildLayoutDelegate,
  children: LayoutIdValue[],
  context: LoweringContext,
  path: string,
): HtmlNode {
  const { id } = declareCustomLayout(
    positionOf(frameOf(context), node),
    delegate,
    children.map((child) => child.id),
  );
  const box = lowerBox({ nodeKind: 'box', style: BUILDER_BOX_STYLE, child: null }, context, path, {
    position: 'relative',
    visibility: 'hidden',
  });
  children.forEach((child, i) => {
    const at = `${path}/${i}`;
    const content = lowerBox({ nodeKind: 'box', style: {} as BoxStyleValue, child: child.child }, context, at, {
      'pointer-events': 'auto',
    });
    box.children.push(
      element(
        'div',
        {
          position: 'absolute',
          top: '0',
          left: '0',
          display: 'flex',
          'flex-direction': 'column',
          'align-items': 'flex-start',
          'pointer-events': 'none',
        },
        [content],
      ),
    );
  });
  box.attributes['data-eq-custom-layout'] = id;
  return box;
}

function lowerBox(box: BoxNode, context: LoweringContext, path: string, extra?: StyleEntries): HtmlNode {
  const style = box.style ?? ({} as BoxStyleValue);
  // A CAP with no decided height bounds the child (the C# twin, CapsItsChild): as a flex column, a
  // child that may shrink takes the capped height and scrolls. As a block, a scroller's
  // `height: 100%` resolved against no height, grew with its content inside a box that clipped it,
  // and nothing scrolled (defect 4 of docs/CODE-EDITOR-PLAN.md).
  const caps = capsItsChild(box);
  const entries: Record<string, string | undefined> = {
    'box-sizing': 'border-box',
    display: caps ? 'flex' : undefined,
    'flex-direction': caps ? 'column' : undefined,
    width: sizeValue(style.width),
    height: sizeValue(style.height, true),
    'flex-shrink': rigid(style.width, style.height),
    // FILL is a CEILING (C# twin): an item's automatic minimum size overrides width, so a Fill
    // box grew past its parent to fit its longest content. An explicit minWidth still wins.
    'min-width':
      style.minWidth && style.minWidth > 0
        ? px(style.minWidth)
        : style.width?.kind === 'fill'
          ? '0'
          : undefined,
    'min-height':
      style.minHeight && style.minHeight > 0
        ? px(style.minHeight)
        : style.height?.kind === 'fill'
          ? '0'
          : undefined,
    // The caps go through the same axis-aware translation as the sizes, and tolerate a bare
    // number: a hydration payload written before the cap became a SizeValue still says `620`.
    'max-width': sizeValue(asSize(style.maxWidth)),
    'max-height': sizeValue(asSize(style.maxHeight), true),
    ...paddingEntries(style.padding),
    'background-color': style.background ? tokenValue(style.background) : undefined,
    // The foreground the text and icons inside inherit (C# twin, #614).
    color: style.foreground ? tokenValue(style.foreground) : undefined,
    // Mirror of the C# realizer: the FIRST layer paints on top, so a gradient sits over the grid,
    // and background-size carries one entry per layer (`auto` stands in for the gradient).
    ...backgroundEntries(style),
    'border-radius':
      style.cornerRadius && !isZeroRadii(style.cornerRadius)
        ? radiusValue(style.cornerRadius)
        : undefined,
    // Depth (elevation), the custom shadows and the inset highlight compose as one list — the C#
    // twin's ShadowList, in its order.
    'box-shadow': shadowList(style.elevation ?? 0, style.shadow, style.shadows, style.insetHighlight),
    // The shorthand for a full border; per-side widths when the box draws only some edges —
    // a section rule, an accent bar, a table cell sharing its neighbour's line (C# twin).
    border:
      style.borderWidth && style.borderWidth > 0 && style.borderColor && sidesAreAll(style)
        ? `${px(style.borderWidth)} solid ${tokenValue(style.borderColor)}`
        : undefined,
    // KEBAB, quoted, like every other multi-word property in this object: the key IS the CSS
    // property name. camelCase here made the browser drop the rule AND made the class hash differ
    // from the C# one, so a hydrated box got a different class than the server had given it.
    // Physical when the start and the end draw alike, logical when one of them draws alone (C# twin, #1568).
    ...(style.borderWidth && style.borderWidth > 0 && !sidesAreAll(style)
      ? borderWidthEntries(style.borderWidth, style.borderSides ?? BORDER_ALL)
      : {}),
    'border-style': partialBorder(style) ? 'solid' : undefined,
    'border-color':
      partialBorder(style) && style.borderColor ? tokenValue(style.borderColor) : undefined,
    // The container side of loop motion: children clip to the rrect (native PushClip twin).
    overflow: style.clip ? 'hidden' : undefined,
    // Spec S1 — group opacity, center-anchored static transform, one-axis-derives aspect ratio.
    opacity: style.opacity != null && style.opacity < 1 ? num(style.opacity) : undefined,
    // ELEMENT blur (blur-3xl glow washes) — this box's own pixels (C# twin).
    filter: style.blur && style.blur > 0 ? `blur(${px(style.blur)})` : undefined,
    // Spec S3 frosted glass (native BackdropBlur pass-split twin); Safari still needs the prefix.
    'backdrop-filter':
      style.backdropBlur && style.backdropBlur > 0 ? `blur(${px(style.backdropBlur)})` : undefined,
    '-webkit-backdrop-filter':
      style.backdropBlur && style.backdropBlur > 0 ? `blur(${px(style.backdropBlur)})` : undefined,
    transform: style.transform ? transformValue(style.transform) : undefined,
    'aspect-ratio': style.aspectRatio && style.aspectRatio > 0 ? num(style.aspectRatio) : undefined,
    // Spec S6 — changes to the covered channels glide instead of snapping (C# twin).
    transition: style.transition ? transitionValue(style.transition) : undefined,
    // The CSS cursor mirror — the C# enum's camelCase member names lower to the CSS keywords.
    cursor: style.cursor && style.cursor !== 'default' ? cssCursor(style.cursor) : undefined,
    // "Draw nothing" has to mean "intercept nothing" (C# twin: WebRealizer.PaintsNothing). A closed
    // Drawer returns a bare Box, and inside a Stack that box is stretched to the whole cell and
    // given the layer's z-index: it covered the viewport with an invisible, fully interactive
    // rectangle, so on a phone the shell's own menu button could not be tapped. The element stays
    // (child counts feed `> :first-child` mechanics); only its ability to be a target goes.
    // The other half the rule above makes necessary: a box that DOES paint says it is a target,
    // because `none` inherits and any row above it may now be carrying it.
    'pointer-events': paintsNothing(box) ? 'none' : 'auto',
  };

  // ELEVATION DECIDES WHAT IS ON TOP, not just how deep the shadow is (C# twin). A raised surface
  // that anything drawn after it covers is not raised — which is what chrome pinned over a
  // scrolling page kept discovering. z-index needs a positioned box, and `relative` is the one that
  // changes nothing else; a box that already positions itself keeps its own.
  if (style.elevation && style.elevation > 0) {
    entries['z-index'] = `${style.elevation}`;
    if (entries['position'] === undefined) entries['position'] = 'relative';
  }

  // A SIMULATED state REPLACES the base declarations, before they are atomized. Adding a second
  // class for the same property instead would leave the winner to stylesheet insertion order —
  // every atomic class has equal specificity — and would emit a class set the C# side does not.
  // Hover, then the control's focus, then its press: the order a real one wins by specificity (C#).
  if (style.hover && walkState.simulatedState & SIMULATED_HOVERED) applyDiff(entries, style.hover, style);
  // A box inside a disabled control shows neither of its control's states (C# twin, #508).
  const focus = walkState.inDisabledControl ? null : style.focus;
  const pressed = walkState.inDisabledControl ? null : style.pressed;
  if (focus && walkState.simulatedState & SIMULATED_FOCUSED) applyDiff(entries, focus, style);
  if (pressed && walkState.simulatedState & SIMULATED_PRESSED) applyDiff(entries, pressed, style);

  // What a caller places the box with beside its look: a custom layout's room and its children's boxes (#1556).
  if (extra) Object.assign(entries, extra);
  const result = element('div', entries);

  // Inside an enabled control the hover is the control's (C# twin, #614).
  if (style.hover && !(walkState.simulatedState & SIMULATED_HOVERED))
    appendDiff(result, walkState.inEnabledControl ? CONTROL_HOVER : ':hover', style.hover, style);
  if (focus && !(walkState.simulatedState & SIMULATED_FOCUSED)) appendDiff(result, CONTROL_FOCUS, focus, style);
  if (pressed && !(walkState.simulatedState & SIMULATED_PRESSED))
    appendDiff(result, CONTROL_PRESSED, pressed, style);
  // The HEADER's scroll (C# twin, #1769): a rule on the nearest header's attribute, which the
  // controller sets, so a header with no scrolled style of its own is tracked as soon as a box asks.
  // A simulated state was written into the resting declarations, which the scrolled rule outweighs,
  // so the state it pictures is laid over the scroll, in the order a real one wins (C# twin).
  if (style.scrolled) {
    let scrolled: StyleDiffValue = style.scrolled;
    if (style.hover && walkState.simulatedState & SIMULATED_HOVERED) scrolled = laidOver(scrolled, style.hover);
    if (focus && walkState.simulatedState & SIMULATED_FOCUSED) scrolled = laidOver(scrolled, focus);
    if (pressed && walkState.simulatedState & SIMULATED_PRESSED) scrolled = laidOver(scrolled, pressed);
    appendDiff(result, HEADER_SCROLLED, scrolled, style);
    installScrolledController();
  }

  if (box.child) {
    // This box's look laid over the one around it, for what it holds (C# twin, #1577).
    const inside = style.content ? { ...context, content: ContentStyle.merge(context.content, style.content) } : context;
    const child = lowerNode(box.child, inside, null, path + '/0');
    if (child) {
      // A box with a DECIDED height hands it to an auto-sized CONTAINER child — the C# twin, and
      // the web half of the layout engine's block stretch. `100%` rather than a number so CSS
      // answers the indeterminate case the same way the layout does: inside an auto-height parent
      // a percentage height computes to auto, and the child hugs exactly as before.
      if (stretchesChildHeight(box)) appendAtomic(child, { height: '100%' });
      result.children.push(child);
    }
  }
  return result;
}

/** The C# `CapsItsChild`: a height cap, no decided height, and a child to bound. */
function capsItsChild(box: BoxNode): boolean {
  const style = box.style;
  if (!box.child || !style) return false;
  if (style.height && style.height.kind !== 'hug') return false;
  return sizeValue(asSize(style.maxHeight), true) !== undefined;
}

/** The C# `StretchesChildHeight`: the box decided a height, and the child is an auto-sized
 * container. Text, images and icons size themselves; a control hugs (the inline-block fence). */
function stretchesChildHeight(box: BoxNode): boolean {
  const height = box.style?.height?.kind;
  if (!height || height === 'hug') return false;
  const child = box.child as VisualNodeValue | undefined;
  if (!child) return false;
  if (child.nodeKind === 'box') return ((child as BoxNode).style?.height?.kind ?? 'hug') === 'hug';
  if (child.nodeKind === 'row' || child.nodeKind === 'column')
    return ((child as FlexNodeValue).height?.kind ?? 'hug') === 'hug';
  return false;
}

/** One more declaration on an already-lowered node, as its own atomic class. */
function appendAtomic(node: HtmlNode, entries: StyleEntries): void {
  const atomized = atomizeEntries(entries);
  if (!atomized.class) return;
  const existing = node.attributes['class'];
  node.attributes['class'] = existing ? `${existing} ${atomized.class}` : atomized.class;
}

/** The focus ring's place in a shadow list: the C# `TokenCss.RingSlot` (#508). */
const RING_SLOT = 'var(--eq-ring, 0 0 #0000)';

/** One shadow in the C# `TokenCss.Shadow` spelling. */
function shadowValue(spec: ShadowSpecValue): string {
  return `0 ${px(spec.offsetY)} ${px(spec.blur)} ${px(spec.spread)} ${tokenValue(spec.color)}`;
}

/** The C# `ShadowSpec.IsNone`: no offset, no blur, no spread, so nothing to draw. */
function isNoShadow(spec: ShadowSpecValue): boolean {
  return spec.blur === 0 && spec.offsetY === 0 && spec.spread === 0;
}

/**
 * The C# `ShadowList`: the elevation's shadow, the custom shadow, the custom list, then the inset
 * highlight, in that order, skipping a shadow with nothing to draw. Both producers write the same
 * string, because the class a declaration hashes to is how hydration recognises the server's markup.
 */
function shadowList(
  elevation: number,
  shadow: ShadowSpecValue | null | undefined,
  shadows: ShadowSpecValue[] | null | undefined,
  inset: ColorTokenValue | null | undefined,
): string | undefined {
  // Most boxes have no shadow at all, and every box asks (C# twin).
  if (elevation <= 0 && !shadow && !(shadows && shadows.length > 0) && !inset) return undefined;
  const parts: string[] = [];
  if (elevation > 0) {
    const spec = getPhotonTheme().elevation(elevation);
    if (spec && !isNoShadow(spec)) parts.push(shadowValue(spec));
  }
  if (shadow && !isNoShadow(shadow)) parts.push(shadowValue(shadow));
  if (shadows) for (const entry of shadows) if (!isNoShadow(entry)) parts.push(shadowValue(entry));
  if (inset) parts.push(`inset 0 1px 0 ${tokenValue(inset)}`);
  // The focus ring's slot leads the list (the C# twin), so a focused control keeps its shadows.
  return parts.length > 0 ? `${RING_SLOT}, ${parts.join(', ')}` : undefined;
}

/**
 * The C# `StateShadowList`: the list while a state is active, or undefined when the state changes no
 * shadow and the base's stands. CSS replaces box-shadow whole, so a state that changes one part
 * writes every part again; its custom shadows replace both of the base's. The ring's slot alone
 * when nothing is left to draw (#504, #508).
 */
function stateShadowList(style: BoxStyleValue, diff: StyleDiffValue): string | undefined {
  if (diff.elevation == null && diff.shadows == null) return undefined;
  const elevation = diff.elevation ?? style.elevation ?? 0;
  const list =
    diff.shadows != null
      ? shadowList(elevation, null, diff.shadows, style.insetHighlight)
      : shadowList(elevation, style.shadow, style.shadows, style.insetHighlight);
  return list ?? RING_SLOT;
}

/** A StyleDiff's set members, written over the given entries — what a simulated state does. */
function applyDiff(
  entries: Record<string, string | undefined>,
  diff: StyleDiffValue,
  style: BoxStyleValue,
): void {
  Object.assign(entries, diffEntries(diff, style));
}

/** `over`'s members laid over `under`'s, each one it sets replacing the other's (C# `LaidOver`, #1769). */
function laidOver(under: StyleDiffValue, over: StyleDiffValue): StyleDiffValue {
  const laid: Record<string, unknown> = { ...under };
  for (const [member, value] of Object.entries(over)) if (value !== undefined && value !== null) laid[member] = value;
  return laid as StyleDiffValue;
}

/** Spec S5 mirror of the C# AppendDiff — identical declaration strings, pseudo-hashed classes. */
function appendDiff(node: HtmlNode, pseudo: string, diff: StyleDiffValue, style: BoxStyleValue): void {
  const classes = atomizePseudo(pseudo, diffEntries(diff, style));
  if (classes) {
    const existing = node.attributes['class'];
    node.attributes['class'] = existing ? `${existing} ${classes}` : classes;
  }
}

/** The C# `DiffDeclarations`: the declarations a state's diff carries over the base it changes, in
 * the same order — one builder, so the pseudo path and the simulated path cannot drift apart. */
/** C# `default(ColorToken)`: transparent black in both modes. */
const NO_COLOR: ColorTokenValue = {
  light: { r: 0, g: 0, b: 0, a: 0 },
  dark: { r: 0, g: 0, b: 0, a: 0 },
} as ColorTokenValue;

function diffEntries(diff: StyleDiffValue, style: BoxStyleValue): Record<string, string | undefined> {
  const entries: Record<string, string | undefined> = {};
  if (diff.background) entries['background-color'] = tokenValue(diff.background);
  if (diff.foreground) entries['color'] = tokenValue(diff.foreground);
  // The border along the edges the BASE draws, in the base's own shape (C# twin, #506): the
  // shorthand for every edge, per-side widths for some, and a width alone in the base's colour.
  if (diff.borderWidth != null) {
    // C#'s base colour is a struct that is never absent: an unset one is transparent black.
    const value = tokenValue(diff.borderColor ?? style.borderColor ?? NO_COLOR);
    if (sidesAreAll(style)) {
      entries['border'] = `${px(diff.borderWidth)} solid ${value}`;
    } else {
      Object.assign(entries, borderWidthEntries(diff.borderWidth, style.borderSides ?? BORDER_ALL));
      entries['border-style'] = 'solid';
      entries['border-color'] = value;
    }
  } else if (diff.borderColor) {
    entries['border-color'] = tokenValue(diff.borderColor);
  }
  const shadows = stateShadowList(style, diff);
  if (shadows !== undefined) entries['box-shadow'] = shadows;
  if (diff.opacity != null) entries['opacity'] = num(diff.opacity);
  // Every list, padded for the gradient's layer: CSS repeats a short list from its start, so the
  // base's lists would otherwise shift by one layer under the state (C# twin).
  if (diff.gradient) {
    for (const [name, value] of Object.entries(backgroundEntries({ ...style, gradient: diff.gradient })))
      if (value !== undefined && !name.startsWith('--')) entries[name] = value;
  }
  if (diff.backdropBlur != null) {
    const filter = diff.backdropBlur > 0 ? `blur(${px(diff.backdropBlur)})` : 'none';
    entries['backdrop-filter'] = filter;
    entries['-webkit-backdrop-filter'] = filter;
  }
  // An identity transform is "none": it is how a state undoes the base's transform.
  if (diff.transform) entries['transform'] = transformValue(diff.transform) ?? 'none';
  return entries;
}

function lowerFlex(flex: FlexNodeValue, context: LoweringContext, path: string): HtmlNode {
  const horizontal = flex.nodeKind === 'row';
  const result = element('div', {
    'box-sizing': 'border-box',
    display: 'flex',
    'flex-direction': horizontal ? 'row' : 'column',
    // Spec S3 wrap mirror: "row-gap column-gap" in the stacking order of the container's axis.
    'flex-wrap': flex.wrap ? 'wrap' : undefined,
    gap: gapValue(flex, horizontal),
    'justify-content': mainAlign(flex.main),
    'align-items': crossAlign(flex.cross),
    width: sizeValue(flex.width),
    height: sizeValue(flex.height, true),
    'flex-shrink': rigid(flex.width, flex.height),
    // FILL means "the parent's extent, never more" — and a flex item's automatic minimum size
    // OVERRIDES width, so long content grew a Fill row past its parent (C# twin).
    'min-width': flex.width?.kind === 'fill' ? '0' : undefined,
    'min-height': flex.height?.kind === 'fill' ? '0' : undefined,
    ...paddingEntries(flex.padding),
    'background-color': flex.background ? tokenValue(flex.background) : undefined,
    // A layout node that PAINTS NOTHING is not a hit target — the C# twin, and the framework's
    // inspiration deciding it: Flutter's RenderBox.hitTestSelf answers false, so a Row is
    // invisible to a tap and only its children register. Every DOM element is a target whether it
    // draws or not, which is why a transparent full-width band swallowed clicks meant for what
    // was behind it. Verified in a browser, not only in a fixture: the same empty point in the
    // same row hits the row before this and passes through after.
    'pointer-events': flex.background ? 'auto' : 'none',
    'border-radius':
      flex.cornerRadius && !isZeroRadii(flex.cornerRadius)
        ? radiusValue(flex.cornerRadius)
        : undefined,
  });

  const item = (child: VisualNodeValue, childPath: string) =>
    lowerFlexItem(child, context, horizontal, childPath);
  for (let i = 0; i < flex.children.length; i++) {
    const lowered = placeChild(flex.children[i], path + '/' + i, context, item);
    if (lowered) result.children.push(lowered);
  }
  return result;
}

/** One item of a flex line (the C# `LowerFlexItem` twin): lowered on the line's axis, and aligned
 * on its own when it says so (spec S1 align-self). */
function lowerFlexItem(
  child: VisualNodeValue,
  context: LoweringContext,
  horizontal: boolean,
  path: string,
): HtmlNode | null {
  const lowered = lowerNode(child, context, horizontal, path);
  if (!lowered) return null;
  const self = child.alignSelf;
  if (self) mergeAtomicDeclaration(lowered, 'align-self', crossAlign(self));
  return lowered;
}

/**
 * A container's DIRECT child, placed by the container's own `rule` for one — the C# `Place` twin,
 * and the one door that sees through an AdaptiveNode. Its gates are display:contents, so to the
 * browser every ARM is the container's child and is owed the same rule: a flex's axis and
 * align-self, a grid's span, a stack's anchor or cell (#670, #671). The wrapper is still the
 * node's element, so it carries the node's own key, bookmark and origin.
 */
type PlaceRule = (child: VisualNodeValue, path: string) => HtmlNode | null;

function placeChild(
  child: VisualNodeValue,
  path: string,
  context: LoweringContext,
  rule: PlaceRule,
): HtmlNode | null {
  if ((child as { nodeKind?: string }).nodeKind === 'adaptive') {
    return decorate(
      child,
      lowerAdaptive(
        child as unknown as AdaptiveNodeValue,
        path,
        (arm, armPath) => placeChild(arm, armPath, context, rule),
        context,
      ),
    );
  }
  if (!buildsItsOwnNode(child)) return rule(child, path);

  // A component builds in its own turn, once, so the rule waits for what it builds (C# twin, #738).
  const outer = walkState.placing;
  walkState.placing = rule;
  try {
    return rule(child, path);
  } finally {
    walkState.placing = outer;
  }
}

function mainAlign(value: FlexNodeValue['main']): string {
  switch (value) {
    case 'center':
      return 'center';
    case 'end':
      return 'flex-end';
    case 'spaceBetween':
      return 'space-between';
    default:
      return 'flex-start';
  }
}

function gapValue(flex: FlexNodeValue, horizontal: boolean): string | undefined {
  const run = flex.runGap ?? flex.gap;
  if (flex.wrap && run !== flex.gap) {
    return horizontal ? `${px(run)} ${px(flex.gap)}` : `${px(flex.gap)} ${px(run)}`;
  }
  return flex.gap > 0 ? px(flex.gap) : undefined;
}

function crossAlign(value: FlexNodeValue['cross']): string {
  switch (value) {
    case 'start':
      return 'flex-start';
    case 'center':
      return 'center';
    case 'end':
      return 'flex-end';
    default:
      return 'stretch';
  }
}

/** One layer of a box's CSS background: its entry in each `background-*` list (C# `BackgroundLayer`). */
interface BackgroundLayer {
  image: string;
  size?: string;
  repeat?: string;
  position?: string;
  origin?: string;
  clip?: string;
  attachment?: string;
}

/** CSS's own initial value of each list, which a list padded for another layer repeats. */
const LAYER_DEFAULTS = {
  size: 'auto',
  repeat: 'repeat',
  position: '0% 0%',
  origin: 'padding-box',
  clip: 'border-box',
  attachment: 'scroll',
} as const;

/** The legs a tile's image may vary by, in the order its variants chain (C# `PatternLayers.Legs`). */
const LEGS: readonly (readonly [dark: boolean, more: boolean])[] = [
  [false, false],
  [false, true],
  [true, false],
  [true, true],
];

/** A token's leg, as the C# `ColorToken.Resolve` picks it: More falls back to the Standard leg. */
function tokenLeg(token: ColorTokenValue, dark: boolean, more: boolean): ColorValue {
  return dark ? (more ? token.moreDark ?? token.dark : token.dark) : more ? token.moreLight ?? token.light : token.light;
}

/** A fraction as the C# `TokenCss.Percent` writes it from a float: `(fraction * 100).ToString("0.##")`. */
function floatPercent(fraction: number): string {
  return `${floatText(Math.fround(Math.fround(fraction) * 100), 2)}%`;
}

/**
 * The C# `PatternLayers.Varying`: the layer's image directly when it is the same in every mode and
 * contrast; otherwise one custom property per variant, valid only while the theme's toggles on
 * `:root` select it, read through nested fallbacks — the palette's own decision picks the artwork.
 */
function varyingImage(
  index: number,
  image: (dark: boolean, more: boolean) => string,
  variants: Record<string, string>,
): string {
  const images = LEGS.map(([dark, more]) => image(dark, more));
  const byMode = images[0] !== images[2] || images[1] !== images[3];
  const byContrast = images[0] !== images[1] || images[2] !== images[3];
  if (!byMode && !byContrast) return images[0];
  const names: string[] = [];
  LEGS.forEach(([dark, more], leg) => {
    if ((!byMode && dark) || (!byContrast && more)) return;
    const name = `--eq-p${index}-${byMode ? (dark ? 'd' : 'l') : ''}${byContrast ? (more ? 'm' : 's') : ''}`;
    const toggles =
      (byMode ? `var(--eq-on-${dark ? 'dark' : 'light'}) ` : '') + (byContrast ? `var(--eq-on-${more ? 'more' : 'std'}) ` : '');
    variants[name] = toggles + images[leg];
    names.push(name);
  });
  let chain = `var(${names[names.length - 1]})`;
  for (let i = names.length - 2; i >= 0; i--) chain = `var(${names[i]}, ${chain})`;
  return chain;
}

function boxArea(area: BoxAreaValue | undefined, standard: BoxAreaValue): string {
  switch (area ?? standard) {
    case 'border':
      return 'border-box';
    case 'content':
      return 'content-box';
    default:
      return 'padding-box';
  }
}

function tileRepeat(repeat: TileRepeatValue | undefined): string {
  switch (repeat ?? 'repeat') {
    case 'once':
      return 'no-repeat';
    case 'spaced':
      return 'space';
    case 'fitted':
      return 'round';
    default:
      return 'repeat';
  }
}

function tileLength(length: TileLengthValue): string {
  return length.isAuto ? 'auto' : length.isFraction ? floatPercent(length.value) : px(length.value);
}

function tilePosition(anchor: number, offset: number): string {
  if (offset === 0) return floatPercent(anchor);
  return offset > 0
    ? `calc(${floatPercent(anchor)} + ${px(offset)})`
    : `calc(${floatPercent(anchor)} - ${px(-offset)})`;
}

/** The C# `PatternLayers.Tile`: the entries a drawing tile and an image tile share. */
function tileLayer(pattern: DrawingPatternValue | ImagePatternValue, image: string): BackgroundLayer {
  const fit = pattern.fit;
  const anchor = pattern.anchor ?? { x: 0, y: 0 };
  const offset = pattern.offset ?? { x: 0, y: 0 };
  const across = tileRepeat(pattern.horizontalRepeat);
  const down = tileRepeat(pattern.verticalRepeat);
  return {
    image,
    size:
      fit === 'contain' ? 'contain'
        : fit === 'cover' ? 'cover'
          : fit === 'stretch' ? '100% 100%'
            : `${tileLength(pattern.width)} ${tileLength(pattern.height)}`,
    repeat: across === down ? across : `${across} ${down}`,
    position: `${tilePosition(anchor.x, offset.x)} ${tilePosition(anchor.y, offset.y)}`,
    origin: boxArea(pattern.area, 'padding'),
    clip: boxArea(pattern.clipTo, 'border'),
    attachment: pattern.attachment === 'window' ? 'fixed' : 'scroll',
  };
}

/**
 * The C# `PatternLayers` visitor: each kind's layers, switched on `patternKind` and ended by an
 * exhaustive check, so a kind added to the set fails the type check until it is drawn here.
 */
function patternLayers(pattern: PatternValue, index: number, variants: Record<string, string>): BackgroundLayer[] {
  switch (pattern.patternKind) {
    case 'grid': {
      const color = tokenValue(pattern.color);
      const line = px(pattern.lineWidth);
      const cell = px(pattern.cell);
      return ['to right', 'to bottom'].map((direction) => ({
        image: `linear-gradient(${direction}, ${color} ${line}, transparent ${line})`,
        size: `${cell} ${cell}`,
        origin: boxArea(pattern.area, 'padding'),
        clip: boxArea(pattern.clipTo, 'border'),
        attachment: pattern.attachment === 'window' ? 'fixed' : 'scroll',
      }));
    }
    case 'drawing': {
      const tint = pattern.tint ?? getPhotonTheme().textPrimary;
      const inherits = drawingInherits(pattern.artwork);
      const opacity = pattern.opacity ?? 1;
      const documents = new Map<string, string>();
      const image = (dark: boolean, more: boolean): string => {
        const color = inherits ? tokenLeg(tint, dark, more) : { r: 0, g: 0, b: 0, a: 0 };
        const key = hex(color);
        let url = documents.get(key);
        if (url === undefined) {
          url = cssUrl(svgDataUrl(tileArtwork(pattern.artwork, opacity, color)));
          documents.set(key, url);
        }
        return url;
      };
      return [tileLayer(pattern, varyingImage(index, image, variants))];
    }
    case 'image':
      return [
        tileLayer(
          pattern,
          varyingImage(index, (dark) => cssUrl(dark && pattern.darkSource ? pattern.darkSource : pattern.source), variants),
        ),
      ];
    default:
      return assertNever(pattern);
  }
}

/**
 * Mirror of the C# `BackgroundLayers`: every layer above the box's colour in CSS's order, the FIRST
 * on top — the gradient, the glow, then the patterns from the last to the first. Each list is
 * written only when one of its entries is not CSS's default, and then padded for every layer; the
 * size list whenever the box has a pattern. The variants of a layer that differs by mode or contrast
 * are the custom properties it returns beside the lists.
 */
function backgroundEntries(style: BoxStyleValue): Record<string, string | undefined> {
  const layers: BackgroundLayer[] = [];
  if (style.gradient) layers.push({ image: gradientValue(style.gradient) });
  if (style.glow) layers.push({ image: glowValue(style.glow) });
  const patterns = style.patterns ?? [];
  const variants: Record<string, string> = {};
  for (let index = patterns.length - 1; index >= 0; index--) layers.push(...patternLayers(patterns[index], index, variants));
  const list = (entry: keyof typeof LAYER_DEFAULTS): string | undefined =>
    layers.some((layer) => (layer[entry] ?? LAYER_DEFAULTS[entry]) !== LAYER_DEFAULTS[entry])
      ? layers.map((layer) => layer[entry] ?? LAYER_DEFAULTS[entry]).join(', ')
      : undefined;
  const clips = list('clip');
  return {
    'background-image': layers.length === 0 ? undefined : layers.map((layer) => layer.image).join(', '),
    'background-size': patterns.length > 0 ? layers.map((layer) => layer.size ?? LAYER_DEFAULTS.size).join(', ') : undefined,
    'background-position': list('position'),
    'background-repeat': list('repeat'),
    'background-origin': list('origin'),
    '-webkit-background-clip': clips,
    'background-clip': clips,
    'background-attachment': list('attachment'),
    ...variants,
  };
}

/**
 * The monospaced face, behind `--eq-font-mono`: the theme's code face (C# `IAppTheme.MonoFamily`),
 * which the theme's stylesheet declares on `:root` when the theme names one, in front of the stack.
 *
 * A mono Text lands on an atomic class, and an atomic class beats a `body { font-family }` rule, so
 * the face reaches it through the variable: the class name is a content hash that moves between
 * builds, which is no hook at all.
 *
 * The measurer reads the SAME variable (see photon-context) — measuring with a different face than
 * the one that draws is how a code editor's caret ends up beside the character it is on.
 */
const MONO_STACK =
  "var(--eq-font-mono, ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace)";

const SANS_STACK = 'var(--eq-font-family, system-ui, -apple-system, sans-serif)';

/**
 * A NAMED face in front of the stack the page would have used anyway — byte-for-byte the C# twin
 * (`TokenCss.Face`), because the atomic class name is a hash of this string and a difference of one
 * character is SSR and hydration disagreeing on the class.
 *
 * Quoted always: the common case has a space in it ("IBM Plex Sans"), and an unquoted family is a
 * parse error that takes the whole declaration with it.
 */
/**
 * Mono as the NODE said it, which is the only half the client can know: a mono ROLE rides its
 * `.eq-type-*` class, because the lowering's component context is opaque and cannot be asked for
 * the theme's type scale. C# twin: `WebRealizer.LowerText`.
 */
function nodeMono(text: TextNode): boolean {
  return text.mono === true || text.styleOverride?.mono === true;
}

function faceStack(family: string, mono: boolean): string {
  // QUOTES, does not sanitise — `isWellFormedFace` is what makes quoting sufficient, and the C#
  // twin carries the identical note.
  return `"${family}", ` + (mono ? MONO_STACK : SANS_STACK);
}

/** A text as drawn under the look in effect: every member resolved (C# `Text.Under`, #1577). */
interface ResolvedText extends TextNode {
  role: string;
  maxLines: number;
  align: string;
}

/**
 * The look a paragraph is drawn in under `around`: its own role, line limit and alignment where it
 * names them, else the box's, else `bodyL`, no limit and the start. Its own style override, else the
 * box's type when the text took the box's role: a style was written for its role, so a text that
 * names its own role keeps that role's type whole.
 */
function underContent(text: TextNode, around: ContentStyleValue | null | undefined): ResolvedText {
  return {
    ...text,
    role: text.role ?? around?.role ?? 'bodyL',
    styleOverride: text.styleOverride ?? (text.role == null ? around?.type : null),
    maxLines: text.maxLines ?? around?.maxLines ?? 0,
    align: text.align ?? around?.align ?? 'start',
  } as ResolvedText;
}

function lowerText(held: TextNode, context: LoweringContext): HtmlNode {
  // From here on `text` is the paragraph as drawn, and `held` the one the tree holds.
  const text = underContent(held, context.content);
  // A family the node names that ships files is declared in the document the first time text is set
  // in it (#1056), as the server declares it in the head of a page it renders.
  if (isWellFormedFace(text.styleOverride?.family?.name)) declareFamily(text.styleOverride!.family);
  const style: StyleEntries = {
    // A BLOCK, wherever it sits (C# twin, #495): a Text is never inline in the vocabulary, and as an
    // inline span inside a block parent it sat on the parent's line box and its body-font strut. The
    // multi-line clamp below replaces it with the box the clamp needs.
    display: 'block',
    // No colour of its own: it inherits the box's foreground or the document's (C# twin, #614).
    color: text.color ? tokenValue(text.color) : undefined,
    // Line alignment inside the paragraph (C# twin) — wrapped lines of a centered headline
    // must center too.
    'text-align': text.align === 'center' ? 'center' : text.align === 'end' ? 'end' : undefined,
    // Authored \n is a HARD break (pre-line keeps normal wrapping between them) — C# twin.
    // Mono text is CODE (indentation survives); plain text only keeps its newlines.
    // plainContent, not content: a paragraph built from RUNS has an empty content, so reading the
    // field instead of what the node says lost the break entirely (C# twin's PlainContent).
    'white-space':
      text.mono === true || text.styleOverride?.mono === true
        ? 'pre-wrap'
        : plainContent(text).includes('\n')
          ? 'pre-line'
          : undefined,
    // The face the node or its ROLE named, in front of the stack. Without this the server rendered
    // the brand and the client re-rendered the system font on the first state change — and measured
    // it differently too, which the comment above MONO_STACK already calls a caret beside the
    // character it is on.
    // Only what the NODE named — a ROLE's face rides its `.eq-type-*` class, which this element
    // already carries, so both sides agree by emitting nothing for it. Byte-identical to the C#
    // twin, because the atomic class name is a hash of this string.
    'font-family': isWellFormedFace(text.styleOverride?.family?.name)
      ? faceStack(text.styleOverride.family!.name, nodeMono(text))
      : nodeMono(text)
        ? MONO_STACK
        : undefined,
    'font-variant-numeric': text.tabular === true ? 'tabular-nums' : undefined,
    // The slant (C# twin): the node's own, or the ROLE's when the theme cuts that role italic.
    'font-style':
      text.italic === true || text.styleOverride?.italic === true ? 'italic' : undefined,
    // Spec S6 (C# twin): recolors glide instead of flipping.
    transition: text.transition ? transitionValue(text.transition) : undefined,
  };

  // Gradient text — mirrors the C# realizer, including keeping `color` as the readable fallback
  // for a browser without background-clip:text. Property ORDER follows HtmlStyle.ToCssString.
  if (text.gradient) {
    style['background-image'] = gradientValue(text.gradient);
    style['-webkit-background-clip'] = 'text';
    style['background-clip'] = 'text';
    style['-webkit-text-fill-color'] = 'transparent';
  }

  // Single line → shaping-style ellipsis (spec A8).
  if (text.maxLines === 1) {
    // A line keeps its spaces, as Photon and Flutter's Text keep them (C# twin): nowrap collapses
    // runs of spaces. `pre` refuses to wrap just the same, so the ellipsis contract holds. A line
    // break in a single line still folds into it, as nowrap folds it; mono keeps `pre` throughout.
    style['white-space'] = nodeMono(text) || !plainContent(text).includes('\n') ? 'pre' : 'nowrap';
    style.overflow = 'hidden';
    style['text-overflow'] = 'ellipsis';
    // The other two need the BLOCK every Text is (C# twin): they are inert on an inline box.
  } else if (text.maxLines > 1) {
    // MULTI-LINE clamp (C# twin): exactly N lines, then an ellipsis — what keeps a grid of cards
    // on one baseline when the copy is not the site's to control.
    style.display = '-webkit-box';
    style['-webkit-box-orient'] = 'vertical';
    style['-webkit-line-clamp'] = `${text.maxLines}`;
    style.overflow = 'hidden';
  }

  // System table override (e.g. Button labels) — inline styles beat the role class.
  if (text.styleOverride) {
    const override = text.styleOverride;
    // A size that follows the window is a `clamp()` and its line box a ratio (#652, C# twin).
    style['font-size'] = fontSize(override);
    style['line-height'] = lineHeight(override);
    const weight = cssFontWeight(override.weight);
    style['font-weight'] = String(weight);
    style['letter-spacing'] = letterSpacing(override);
  }

  // RICH runs (C# twin): inline spans with their own color/mono face; wrapping stays
  // paragraph-level. When absent the plain content is the single leaf.
  const children =
    text.spans && text.spans.length > 0
      ? text.spans.map((run) => {
          // An <a> when the run links, a <span> otherwise — both inline, so the paragraph still
          // wraps between WORDS. Mirrors the C# realizer exactly: a server emitting an anchor and a
          // client emitting a span is a hydration mismatch on every linked sentence.
          const runNode = element(
            run.destination ? 'a' : 'span',
            {
              color: run.color ? tokenValue(run.color) : undefined,
              'font-family': run.mono === true ? MONO_STACK : undefined,
              'font-weight': run.weight ? String(cssFontWeight(run.weight)) : undefined,
              'font-style': run.italic === true ? 'italic' : undefined,
              // SIZE only — no line-height: a run keeps the paragraph's line box (C# twin).
              // The browser has no Dynamic Type factor, so the C# `ScaledSize(typeScale)` reduces
              // to the 0.5dp snap it ends with; snapping here keeps the two class strings equal.
              // Missing on THIS side until the slant axis landed, and it showed: the server sized
              // inline code at 13.5 and hydration re-sized it to the paragraph's own size, so
              // every `code` span on a documentation page grew the moment the page booted.
              'font-size': run.styleOverride
                ? px(dotnetRound(run.styleOverride.size * 2) / 2)
                : undefined,
            },
            [textLeaf(run.content)],
          );
          if (run.destination) {
            // A run that links is a link (C# twin): the language rides its href and an
            // app-internal one warms on hover, as a Link's does (#505).
            // One whose scheme an href never carries is no href, and the run stays a run (#1286).
            const destination = writtenDestination(run.destination);
            if (destination !== null) {
              runNode.attributes = { ...runNode.attributes, href: destination };
              if (warmsOnHover(destination)) runNode.attributes['data-prefetch'] = '';
            }
          }
          return runNode;
        })
      : [textLeaf(text.content)];
  // The OUTLINE, not the type scale — the C# WebRealizer's twin. `h1`–`h6` when the author placed
  // this text in the document's structure, a span when they did not, and the token sheet cancels
  // the UA margin and size so the choice moves nothing on screen.
  // A hydration payload is a plain object that may predate this field or carry anything at all,
  // and a lowering that threw would cost the page. So the tag is only taken from a level HTML
  // actually has, and everything else — absent, 7, negative, not a number — is the span it was
  // before. The Text CLASS throws on the same values, because there the caller is code.
  const level = text.headingLevel;
  const heading = typeof level === 'number' && Number.isInteger(level) && level >= 1 && level <= 6;
  const node = element(heading ? `h${level}` : 'span', style, children);
  prependClass(node, `eq-type-${text.role.toLowerCase()}`);
  // Drawn and never read, unless a run of it links somewhere (C# twin).
  if (text.excludeFromSemantics && !text.spans?.some((run) => run.destination))
    node.attributes['aria-hidden'] = 'true';
  return node;
}

/**
 * The cap a FILL child puts on itself — the C# `CapsAt` twin, and it walks the SAME chain by NAME
 * rather than by "anything with a child". A structural walk would pull a max-width through node
 * kinds the C# side does not traverse, and the two would disagree about a layout on a page where
 * nothing else is wrong.
 *
 * A wrapper stands in for its child in the parent's layout, so it carries the WHOLE width
 * contract: taking the 100% and dropping the max-width leaves a full-width wrapper holding a
 * narrower block, the child pinned to the start edge, and a centring row with nothing to centre.
 */
function capsAt(node: unknown): SizeValueValue | undefined {
  const value = node as
    { nodeKind?: string; style?: { maxWidth?: SizeValueValue | number }; child?: unknown } | null;
  if (!value) return undefined;
  switch (value.nodeKind) {
    case 'box':
      return asSize(value.style?.maxWidth);
    case 'pressable':
    case 'hoverable':
    case 'dropTarget':
    case 'contextTarget':
    case 'listener':
    case 'rawGestureDetector':
    case 'sortable':
    case 'sortableItem':
    case 'dropZone':
    case 'dragItem':
    case 'adjustable':
    case 'progress':
    case 'liveRegion':
    case 'group':
    case 'mergeSemantics':
    case 'excludeSemantics':
    case 'labelPart':
    case 'descriptionPart':
    case 'semantics':
    case 'flexible':
    case 'loopMotion':
    case 'link':
    // The three `fills` walks and this did not. Walking one and not the other is the half-contract
    // recorded above: the host takes the child's 100% and drops its maximum.
    case 'simulated':
    case 'opacityMask':
    case 'inFlow':
    case 'inherited':
    case 'inView':
      return capsAt(value.child);
    default:
      return undefined;
  }
}

/** Whether a node requests Fill per axis — wrappers must stretch for the 100% chain to reach it. */
function fills(node: VisualNodeValue): { width: boolean; height: boolean } {
  switch (node.nodeKind) {
    // A builder's box fills on both axes, whatever it built inside it (C# twin), and a custom layout takes its
    // room as a builder does.
    case 'layoutBuilder':
    case 'customMultiChildLayout':
    case 'customSingleChildLayout':
      return { width: true, height: true };
    case 'box': {
      const style = (node as BoxNode).style ?? ({} as BoxStyleValue);
      return { width: style.width?.kind === 'fill', height: style.height?.kind === 'fill' };
    }
    case 'row':
    case 'column': {
      const flex = node as FlexNodeValue;
      return { width: flex.width?.kind === 'fill', height: flex.height?.kind === 'fill' };
    }
    case 'stack': {
      const stack = node as StackNode;
      return { width: stack.width?.kind === 'fill', height: stack.height?.kind === 'fill' };
    }
    case 'scrollView': {
      const scroll = node as ScrollViewNode;
      return { width: scroll.width?.kind === 'fill', height: scroll.height?.kind === 'fill' };
    }
    case 'tableViewport': {
      // A table viewport's hug is a fill: it takes the room it is given unless it says how large (C# twin).
      const table = node as unknown as TableViewportNode;
      const sized = (kind?: string) => kind === 'fixed' || kind === 'windowMinus';
      return { width: !sized(table.width?.kind), height: !sized(table.height?.kind) };
    }
    case 'drawing': {
      // A drawing at its parent's width fills across; its height follows from its aspect (C# twin).
      const width = (node as DrawingNode).width as unknown;
      return { width: typeof width === 'object' && (width as { kind?: string } | null)?.kind === 'fill', height: false };
    }
    case 'pressable':
      return fills((node as PressableNode).child);
    case 'adjustable':
      return fills((node as AdjustableNode).child as VisualNodeValue);
    case 'progress':
      return fills((node as unknown as ProgressNode).child as VisualNodeValue);
    case 'liveRegion':
      return fills((node as unknown as LiveRegionNode).child as VisualNodeValue);
    case 'group':
      return fills((node as unknown as GroupNode).child as VisualNodeValue);
    case 'layoutId':
      return fills((node as unknown as LayoutIdValue).child as VisualNodeValue);
    case 'mergeSemantics':
      return fills((node as unknown as MergeSemanticsNode).child as VisualNodeValue);
    case 'excludeSemantics':
      return fills((node as unknown as ExcludeSemanticsNode).child as VisualNodeValue);
    case 'labelPart':
    case 'descriptionPart':
    case 'semantics':
      return fills((node as unknown as LabelPartNode).child as VisualNodeValue);
    case 'navigable':
      // A grid host has ROWS, not one child: nothing to inherit a fill from.
      return { width: false, height: false };
    case 'hoverable':
      return fills((node as HoverableNode).child);
    case 'dropTarget':
      return fills((node as DropTargetNode).child);
    case 'contextTarget':
      return fills((node as ContextTargetNode).child);
    case 'listener':
      return fills((node as unknown as ListenerNode).child);
    case 'rawGestureDetector':
      return fills((node as unknown as RawGestureDetectorNode).child);
    case 'sortable':
      return fills((node as unknown as SortableNode).child);
    case 'sortableItem':
      return fills((node as unknown as SortableItemNode).child);
    case 'dropZone':
      return fills((node as unknown as DropZoneNode).child);
    case 'dragItem':
      return fills((node as unknown as DragItemNode).child);
    case 'simulated':
      return fills((node as SimulatedNode).child);
    case 'opacityMask':
      return fills((node as unknown as OpacityMaskNode).child);
    case 'inFlow':
      return fills((node as InFlowNode).child);
    case 'inherited':
      return fills((node as unknown as InheritedNode).child);
    case 'inView':
      return fills((node as InViewNode).child);
    case 'flexible':
      return fills((node as FlexibleNode).child);
    case 'loopMotion':
      return fills((node as LoopMotionNode).child);
    // The rest of the wrappers the vocabulary calls layout-transparent (C# `IsLayoutTransparent`,
    // which the C# `Fills` reads): a kind missing here answers "does not fill", silently.
    case 'safeArea':
      return fills((node as unknown as SafeAreaNode).child as VisualNodeValue);
    case 'draggable':
      return fills((node as unknown as DraggableNode).child as VisualNodeValue);
    case 'dragDismiss':
      return fills((node as unknown as DragDismissNode).child as VisualNodeValue);
    case 'link':
      return fills((node as unknown as LinkNode).child as VisualNodeValue);
    case 'pinned':
      return fills((node as unknown as PinnedNode).child as VisualNodeValue);
    case 'presence':
      return fills((node as unknown as PresenceNode).child as VisualNodeValue);
    case 'shortcut':
      return fills((node as unknown as ShortcutNode).child as VisualNodeValue);
    case 'codeSurface':
      return fills((node as unknown as CodeSurfaceNode).child as VisualNodeValue);
    case 'sheetSurface':
      return fills((node as unknown as SheetSurfaceNode).child as VisualNodeValue);
    default:
      return { width: false, height: false };
  }
}

/**
 * C# twin (#622): the hit slop lies UNDER a control's content, and the stylesheet lifts the content
 * above it by positioning the pressable's child. A child that draws no box (`display: contents`: an
 * InView, an Adaptive's arms, a light and dark Image) cannot be positioned, so the lift goes THROUGH
 * any chain of them to the first descendants that draw a box, which carry `eq-lift`.
 */
function liftThroughBoxlessWrappers(child: HtmlNode): void {
  if (!drawsNoBox(child)) return;
  for (const inner of child.children) {
    if (drawsNoBox(inner)) liftThroughBoxlessWrappers(inner);
    else prependClass(inner, 'eq-lift');
  }
}

/** An element that lays out as its children and draws no box: `display: contents`, or an Adaptive
 * arm's gate, whose rules make it contents in its range and nothing outside it (C# twin). */
function drawsNoBox(node: HtmlNode): boolean {
  if (atomicDeclaration(node, 'display') === 'contents') return true;
  return (node.attributes['class'] ?? '').split(' ').some((cls) => isAdaptiveGate(cls));
}

function lowerPressable(
  pressable: PressableNode,
  context: LoweringContext,
  path: string,
): HtmlNode {
  const disabled = pressable.disabled === true;
  const fill = fills(pressable.child);
  const cap = capsAt(pressable.child);
  // A disabled control shows no press and no focus, pictured or real (C# twin, #508): its subtree is
  // lowered with the control's simulated states masked and its boxes writing no focus or press rule.
  // A hover is the box's own and stays. A control nested in another one under a picture is masked
  // the same way, as a real press or focus stops at it (C# twin, #616).
  const outerSimulated = walkState.simulatedState;
  const outerDisabled = walkState.inDisabledControl;
  const outerInControl = walkState.inControl;
  const outerInEnabledControl = walkState.inEnabledControl;
  if (disabled) {
    walkState.simulatedState &= ~(SIMULATED_PRESSED | SIMULATED_FOCUSED);
    walkState.inDisabledControl = true;
  } else if (walkState.inControl) walkState.simulatedState &= ~(SIMULATED_PRESSED | SIMULATED_FOCUSED | SIMULATED_HOVERED);
  walkState.inControl = true;
  walkState.inEnabledControl = !disabled;
  // What THIS control is pictured as: its ring below reads it (C# `pictured`).
  const pictured = walkState.simulatedState;
  let child: HtmlNode | null;
  try {
    child = lowerNode(pressable.child, context, null, path + '/0');
  } finally {
    walkState.simulatedState = outerSimulated;
    walkState.inDisabledControl = outerDisabled;
    walkState.inControl = outerInControl;
    walkState.inEnabledControl = outerInEnabledControl;
  }

  // HTML forbids a button inside a button (and an anchor inside an anchor): the parser closes the
  // outer one and hands back an empty shell. A Pressable AROUND a control — a Menu making its
  // trigger open the panel — is ordinary composition, so the OUTER one yields: it keeps the press,
  // the child keeps being the real control, and the markup stays legal. The C# realizer decides
  // this the same way, from the same lowered subtree, or hydration disagrees about the whole thing.
  const wrapping = child != null && wrapsAnInteractive(child);
  // A tree item is a div (#1529): ARIA in HTML refuses role="treeitem" on a button, and its keyboard
  // is the tree's (the C# twin decides the same).
  const treeItem = pressable.role === 'treeItem';
  const node = element(treeItem ? 'div' : wrapping ? 'span' : 'button', {
    padding: '0',
    background: 'none',
    border: 'none',
    'font-family': 'inherit',
    // The user agent's buttontext would stand between the content and its foreground (C# twin, #614).
    color: 'inherit',
    'text-align': 'start',
    cursor: disabled ? undefined : 'pointer',
    // A Fill child needs the 100% chain to pass through the button (scrim et al.).
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });

  if (wrapping) {
    node.attributes['role'] = 'button';
    if (!disabled) node.attributes['tabindex'] = '0';
  }
  if (pressable.label) node.attributes['aria-label'] = pressable.label;
  // Disclosure stated, not merely painted — the C# realizer emits the same attribute.
  if (pressable.expanded !== undefined && pressable.expanded !== null)
    node.attributes['aria-expanded'] = pressable.expanded ? 'true' : 'false';
  // §10 initial focus — the marker the trap controller prefers (C# twin emits it identically).
  if (pressable.initialFocus === true) node.attributes['data-eq-initial-focus'] = '';
  // Selection stated, not merely painted — a fill colour says nothing to a screen reader.
  if (pressable.role === 'radio') {
    // One choice of an exclusive set: the wrapping Adjustable is the one Tab stop, so the item
    // leaves the tab order (roving) and states its selection as checked-ness, not pressed-ness.
    node.attributes['role'] = 'radio';
    node.attributes['aria-checked'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'tab') {
    // One tab of a tablist — the radio's twin (roving), but PICKED, not checked: aria-selected.
    node.attributes['role'] = 'tab';
    node.attributes['aria-selected'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'menuItem') {
    // Panel item rows: out of the Tab order — the keyboard lives on the trigger, and the
    // highlight travels as aria-activedescendant (see lowerAnchored).
    node.attributes['role'] = 'menuitem';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'option') {
    node.attributes['role'] = 'option';
    node.attributes['aria-selected'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'gridCell') {
    // One cell of a 2-D composite: PICKED like a tab, and out of the Tab order because the
    // enclosing Navigable is the composite's one stop — 42 days are not 42 tab presses.
    node.attributes['role'] = 'gridcell';
    node.attributes['aria-selected'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (treeItem) {
    // One item of a tree: picked when it says so, out of the Tab order (the tree is the one stop), and
    // PLACED, because the tree's rows are a flat list a reader cannot infer a depth from.
    node.attributes['role'] = 'treeitem';
    if (pressable.selected !== undefined && pressable.selected !== null)
      node.attributes['aria-selected'] = pressable.selected ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
    // A press keeps the keyboard on the TREE: the host is the one stop and the element
    // aria-activedescendant is read from, so the item's own focus is cancelled and the tree takes it.
    node.events['mousedown'] = ((event: MouseEvent) => {
      // A press inside a field the item holds (its rename field) is the field's: the caret goes where it
      // pressed, and the field keeps the keyboard.
      if (typedIntoAField(event)) return;
      event.preventDefault();
      const host = (event.currentTarget as HTMLElement | null)?.closest('[role="tree"]');
      // Without scrolling: the host is the whole tree, whose top may be far above the row pressed.
      if (host instanceof HTMLElement) host.focus({ preventScroll: true });
    }) as unknown as EventHandler;
    const place = pressable.treePlace;
    if (place) {
      node.attributes['aria-level'] = String(place.level);
      node.attributes['aria-posinset'] = String(place.positionInSet);
      node.attributes['aria-setsize'] = String(place.sizeOfSet);
    }
  } else if (pressable.role === 'checkbox' || pressable.role === 'switch') {
    // A check states its state as an ATTRIBUTE, never in the name; it keeps its own Tab stop.
    // "mixed" exists for checkboxes and nothing else — the C# realizer enforces the same rule.
    node.attributes['role'] = pressable.role;
    node.attributes['aria-checked'] =
      pressable.mixed && pressable.role === 'checkbox'
        ? 'mixed'
        : pressable.selected === true
          ? 'true'
          : 'false';
  } else if (pressable.role === 'destination') {
    // Where you ARE, which pressed/selected/checked cannot say. Keeps its Tab stop (a nav is a
    // list of links), and only the current one carries the attribute — every destination
    // announcing "not current" is worse than silence.
    if (pressable.selected === true) node.attributes['aria-current'] = 'page';
  } else if (pressable.selected !== undefined && pressable.selected !== null) {
    node.attributes['aria-pressed'] = pressable.selected ? 'true' : 'false';
  }
  if (disabled && !wrapping && !treeItem) node.attributes['disabled'] = '';
  if (disabled && (wrapping || treeItem)) node.attributes['aria-disabled'] = 'true';
  if (!disabled && pressable.onPressed) node.events['click'] = pressable.onPressed as EventHandler;
  // A pressable that may not take the keyboard (Flutter's canRequestFocus): out of the Tab order, as
  // the C# realizer writes it, and its press cancelled before the browser moves the focus to it, so
  // the code a person is typing into keeps the keyboard while they point. The click still comes.
  if (pressable.canRequestFocus === false) {
    node.attributes['tabindex'] = '-1';
    node.events['mousedown'] = ((event: MouseEvent) => event.preventDefault()) as unknown as EventHandler;
  }

  // Interaction states (spec §01): mechanics live in the generated stylesheet — every enabled
  // pressable carries the class (:focus-visible double ring is an a11y DEFAULT). A pressed FILL is
  // no mechanic of the control's: it is the Pressed diff of the box it fills, an atomic rule in the
  // pressed family like every other member of that diff (#616, the C# twin).
  if (!disabled) {
    // eq-focused carries the ring :focus-visible draws (see the generated stylesheet), so a simulated
    // focus cannot drift from a real one. A simulated PRESS needs no marker: its boxes lay their
    // Pressed diff inline.
    prependClass(node, 'eq-pressable' + (pictured & SIMULATED_FOCUSED ? ' eq-focused' : ''));
    if (child) liftThroughBoxlessWrappers(child);
  }

  if (child) node.children.push(child);
  return node;
}

/** Whether a lowered subtree already carries an interactive ELEMENT — see {@link lowerPressable}. */
function wrapsAnInteractive(node: HtmlNode): boolean {
  if (node.tag === 'button' || node.tag === 'a') return true;
  // A control that is not a button element and says it is one (C# twin): an input shape of a
  // drawing (#674), or a pressable that already yielded.
  if (node.attributes?.['role'] === 'button') return true;
  return (node.children ?? []).some(wrapsAnInteractive);
}

function lowerFlexible(
  flexible: FlexibleNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  // flex: grow shrink basis. A basis of 0 stays `0%` — the historical output, and the one that
  // matches the native leftover-by-weight distribution. A non-zero basis is the size the line
  // breaker measures against in a WRAPPING container, which is what lets two panes sit side by
  // side while there is room and take a line each when there is not. min-size 0 lets text shrink to
  // ellipsis instead of pushing siblings (the truncation contract). A ZERO weight takes no share
  // (#680): it keeps its basis, and without one starts from its content, `auto`, as the C# twin
  // writes it — `0%` would size an item that never grows at nothing. The basis is a length like any
  // other, so it goes through `px`, the twin of TokenCss.Px: written raw, a basis of 540.125 was
  // `540.125px` here and `540.13px` on the server, two classes for one style (#692).
  const basis =
    flexible.basis !== undefined && flexible.basis > 0
      ? px(flexible.basis)
      : flexible.flex === 0
        ? 'auto'
        : '0%';
  const shrink = flexible.shrink ?? 1;
  const node = element('div', {
    flex: `${flexible.flex} ${shrink} ${basis}`,
    // Spec B14: weight changes animate; the component omits the flag on a regression (snap).
    transition:
      flexible.animateChanges === true
        ? 'flex-grow var(--eq-motion-base) var(--eq-curve-standard)'
        : undefined,
    'min-width': horizontalAxis !== false ? '0' : undefined,
    'min-height': horizontalAxis === false ? '0' : undefined,
  });
  const child = lowerNode(flexible.child, context, horizontalAxis, path + '/0');
  if (child) node.children.push(child);
  return node;
}

/** Spec S7 mirror of the C# LowerPinned: CSS `position: sticky` at `offset` from the viewport start. */
/** The words a lowered element says, in reading order — the C# WordsOf twin (the tooltip id hashes them). */
function wordsOf(node: HtmlNode): string {
  return (node.textContent ?? '') + node.children.map(wordsOf).join('');
}

/**
 * Wave 3 mirror of the C# LowerAnchored: position:relative host (generated .eq-anchorhost),
 * invisible fixed scrim as a REAL pressable while dismissible, and the absolute panel positioned
 * ENTIRELY by the generated placement classes — the gap rides the margin as an atomic declaration.
 */
function lowerAnchored(node: AnchoredNode, context: LoweringContext, path: string): HtmlNode {
  const host: HtmlNode = {
    tag: 'div',
    attributes: {
      class: node.openOnHover === true ? 'eq-anchorhost eq-hoverreveal' : 'eq-anchorhost',
    },
    events: {},
    children: [],
  };
  // C# twin: the tooltip id hashes the words of the LOWERED panel, which is lowered first, once — a component
  // in the panel says its words only once it is built — and, a panel with none, its place in the tree. SSR and
  // hydration agree because both read the same words of the same lowered panel.
  let describedBy: string | null = null;
  let hoverPanel: HtmlNode | null = null;
  if (node.describesAnchor === true && node.openOnHover === true) {
    hoverPanel = buildAnchorPanel(node, context, path);
    const words = wordsOf(hoverPanel);
    describedBy = words.length > 0 ? `eq-tip-${hashDeclaration(words)}` : `eq-tip-at-${pathScope(path)}`;
  }

  // The menu/listbox contract: the id is the POSITION's, not a hash of the text — an adaptive shell
  // mounts the same menu twice (desktop and compact layouts), and two open clones hashing their
  // text would collide, sending aria-activedescendant to whichever came first in the document. A
  // position's id is given to no other node in the document. It NEED not match the C# producer's
  // spelling: an open panel never comes from SSR (it opens by interaction), so hydration never
  // compares these ids — the one place both spellings could meet.
  const panelRole =
    node.panelRole === 'menu' || node.panelRole === 'listbox' || node.panelRole === 'dialog'
      ? node.panelRole
      : null;
  const panelId = panelRole ? `eq-panel-${positionOf(context.frame, node).id}` : null;

  const anchor = lowerNode(node.anchor, context, null, path + '/0');
  if (anchor) {
    // C# twin: a painted scrim dims the page, never its own anchor. Motion panels keep the class
    // in BOTH states — the scrim is still fading out after close.
    if (node.scrimStyle && node.onDismiss && (node.open === true || node.motion))
      prependClass(anchor, 'eq-anchor-above');
    if (describedBy) anchor.attributes['aria-describedby'] = describedBy;
    // The anchor's half of the menu/listbox pattern (C# twin), on the element the keyboard is in while
    // the panel shows: the trigger button at the anchor's root, or the text control of a field the anchor
    // holds, which keeps the focus while the arrows walk the list (#1083). A screen reader follows an
    // aria-activedescendant only on the focused element, and the field's shell is not it.
    if (panelId) {
      const keyed = textControlOf(anchor) ?? anchor;
      keyed.attributes['aria-haspopup'] =
        panelRole === 'listbox' ? 'listbox' : panelRole === 'dialog' ? 'dialog' : 'menu';
      if (panelRole === 'listbox') keyed.attributes['role'] = 'combobox';
      // A text control has no Pressable to say whether its list shows, so it says so here (C# twin).
      if (panelRole === 'listbox' && keyed !== anchor) keyed.attributes['aria-expanded'] = node.open === true ? 'true' : 'false';
      if (node.open === true) {
        keyed.attributes['aria-controls'] = panelId;
        const active = node.activeIndex ?? -1;
        if (active >= 0) keyed.attributes['aria-activedescendant'] = `${panelId}-${active}`;
      }
    }
    host.children.push(anchor);
  }
  if (node.openOnHover === true) {
    hoverPanel ??= buildAnchorPanel(node, context, path);
    if (describedBy) {
      hoverPanel.attributes['role'] = 'tooltip';
      hoverPanel.attributes['id'] = describedBy;
    }
    host.children.push(hoverPanel);
    return host;
  }
  // C# twin: open/close MOTION keeps panel + scrim mounted in both states (element identity is
  // what lets the CSS transitions glide); without it, closed renders nothing.
  if (node.open !== true && !node.motion) return host;

  if (node.onDismiss) {
    // Escape closes an open panel — a menu you opened with the keyboard has to be closable with it.
    // Declared through the same channel a Shortcut node uses, so the stacking comes for free: the
    // dispatcher runs the LAST declared match, which is the panel on top. C# twin: the Photon
    // realizer registers the identical binding while the panel is open.
    declareShortcut({
      chord: chordId({ key: 'Escape' }),
      handler: node.onDismiss,
      live: liveInEnclosingArms(),
    });

    // Mega-menu dimming (C# twin): scrimStyle paints the outside-tap scrim as a full Box.
    const scrim = lowerNode(
      {
        nodeKind: 'pressable',
        child: {
          nodeKind: 'box',
          style: {
            ...(node.scrimStyle ?? {}),
            width: { kind: 'fill', value: 0 },
            height: { kind: 'fill', value: 0 },
          },
        },
        onPressed: node.onDismiss,
        label: 'Dismiss',
      } as unknown as VisualNodeValue,
      context,
      null,
      path + '/s',
    );
    if (scrim) {
      const existing = scrim.attributes['class'];
      scrim.attributes['class'] = existing ? `${existing} eq-anchor-scrim` : 'eq-anchor-scrim';
      if (node.motion) {
        // C# twin: the scrim cross-fades with the panel and, closed, is hidden — out of
        // hit-testing and the focus order.
        appendDeclarations(scrim, {
          transition: motionTransition(node.motion, false),
          ...(node.open === true
            ? {}
            : { opacity: '0', visibility: 'hidden', 'pointer-events': 'none' }),
        });
      }
      host.children.push(scrim);
    }
  }

  const openPanel = buildAnchorPanel(node, context, path);
  if (panelId) {
    // A panel holding a COMPOSITE (C15's calendar) is a dialog: focus moves INTO it, so its rows
    // are not items the trigger's activedescendant can point at.
    openPanel.attributes['role'] =
      panelRole === 'listbox' ? 'listbox' : panelRole === 'dialog' ? 'dialog' : 'menu';
    openPanel.attributes['id'] = panelId;
    // Number the item rows in TREE ORDER — the ids aria-activedescendant points at (C# twin).
    numberItemRows(openPanel, panelId, { next: 0 });
  }
  host.children.push(openPanel);
  return host;
}

/** Walks the lowered panel and ids every menuitem/option row — the C# NumberItemRows twin. */
function numberItemRows(node: HtmlNode, panelId: string, counter: { next: number }): void {
  reachedInto(node);
  const role = node.attributes['role'];
  if (role === 'menuitem' || role === 'option') {
    node.attributes['id'] = `${panelId}-${counter.next}`;
    counter.next++;
  }
  for (const child of node.children) numberItemRows(child, panelId, counter);
}

/** Atomizes extra declarations onto an ALREADY-lowered node (the C# realizer's equivalent of
 * assigning more members on `element.Style` before the atomizer runs). */
function appendDeclarations(node: HtmlNode, entries: Record<string, string | undefined>): void {
  const extra = atomicAttrs(entries);
  if (extra['class']) {
    const existing = node.attributes['class'];
    node.attributes['class'] = existing ? `${existing} ${extra['class']}` : extra['class'];
  }
  if (extra['style']) {
    const existing = node.attributes['style'];
    node.attributes['style'] = existing ? `${existing}; ${extra['style']}` : extra['style'];
  }
}

/**
 * Spec S8 (the C# LowerShortcut twin): the child lowers UNCHANGED and carries the binding marker;
 * the live registration is what makes the chord fire. Mounting is the subscription — the pass's
 * declarations replace the previous set when it commits, so an unmounted subtree stops matching.
 */
function lowerShortcut(
  node: ShortcutNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  // Its place in the list is taken before the child lowers: a binding is listed before the ones
  // inside it, as Photon emits them, so the inner of two nested chords answers first.
  const mark = shortcutMark();
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  // A chord that is not enabled stays in the tree and binds nothing, marker included (the C# twin's).
  if (node.enabled === false) return child;
  const chord = chordId(node.chord);
  // C# twin: nested shortcuts share one child root, so the marker LISTS them.
  // The marker joins what the child already carries: the child is not lowered alone.
  reachedInto(child);
  const existing = child.attributes['data-eq-shortcut'];
  child.attributes['data-eq-shortcut'] = existing ? `${existing} ${chord}` : chord;
  if (node.onPressed) {
    const arms = liveInEnclosingArms();
    let live = arms;
    if (node.focusScoped) {
      // The chord is the subtree's own: it answers while the keyboard is inside it. Nested
      // shortcuts share one child root, so the first stamps the scope, its position's id, and the
      // rest read it. Only the client stamps it, as it does a scroll view's observer: hydration adds
      // an attribute.
      const scope = child.attributes[FOCUS_SCOPE] ?? String(positionOf(context.frame, node).id);
      child.attributes[FOCUS_SCOPE] = scope;
      live = () => focusWithin(scope) && (arms === undefined || arms());
    }
    declareShortcut({ chord, handler: node.onPressed, live }, mark);
  }
  return child;
}

/** The attribute a focus-scoped shortcut's subtree carries, whose value names the scope. */
const FOCUS_SCOPE = 'data-eq-focus-scope';

/** Whether the keyboard focus is inside the element stamped with this scope: the focused element's
 * parents are walked for the scope's id, never a path compared by its prefix. C# twin:
 * PhotonHost.FocusIsWithin. */
function focusWithin(scope: string): boolean {
  if (typeof document === 'undefined') return false;
  for (let at = document.activeElement; at; at = at.parentElement)
    if (at.getAttribute(FOCUS_SCOPE) === scope) return true;
  return false;
}

/** The chord's wire form — the C# WebRealizer.ChordId twin (fixed modifier order). */
function chordId(chord: KeyChordValue | undefined): string {
  if (!chord) return '';
  const modifiers = chord.modifiers ?? 0;
  const parts: string[] = [];
  if (modifiers & 4) parts.push('command');
  if (modifiers & 8) parts.push('control');
  if (modifiers & 2) parts.push('alt');
  if (modifiers & 1) parts.push('shift');
  parts.push((chord.key ?? '').toLowerCase());
  return parts.join('+');
}

/**
 * PROGRESS semantics (C# twin: LowerProgress). One host carrying role="progressbar", its name and
 * how far along it is. No tabindex and no handler — nothing here is operable, which is the whole
 * difference from lowerAdjustable below.
 *
 * An INDETERMINATE bar keeps the role and omits aria-valuenow: ARIA's own rule, and the INVERSE of
 * the slider's, where a missing value means the node is not a slider and the role is withheld.
 * Two rules that look alike and are not, so they are written out rather than shared.
 */
function lowerProgress(node: ProgressNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, { role: 'progressbar' }, node.label, false);
  const value = node.value;
  if (value) {
    host.attributes['aria-valuenow'] = num(value.now);
    host.attributes['aria-valuemin'] = num(value.min);
    host.attributes['aria-valuemax'] = num(value.max);
  }
  // OUTSIDE the gate (C# twin: LowerProgress). An INDETERMINATE bar has no aria-valuenow and may
  // still have words — the case where they matter most, since there is no number to fall back on.
  if (node.valueText) host.attributes['aria-valuetext'] = node.valueText;
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * LIVE REGION semantics (C# twin: LowerLiveRegion) — one host the platform WATCHES, so a change
 * inside it is announced wherever the user is and focus never moves.
 *
 * `role` and `aria-live` are set TOGETHER and neither is redundant: the role is what a reader
 * reports the region as, the live value is what makes it watched. `role="alert"` does imply
 * assertive in the spec, but implementations have historically disagreed about whether an alert
 * added to the DOM after load is announced at all, so this states both rather than relying on it.
 */
function lowerLiveRegion(node: LiveRegionNode, context: LoweringContext, path: string): HtmlNode {
  const assertive = node.urgency === 'assertive';
  // The region is announced as a WHOLE when any part of it changes (aria-atomic). Without this a reader
  // reads only the changed node, so a banner whose title and body both change is announced as a fragment.
  const host = semanticsHost(
    node.child,
    { role: assertive ? 'alert' : 'status', 'aria-live': assertive ? 'assertive' : 'polite', 'aria-atomic': 'true' },
    node.label,
    false,
  );
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A LABELLED GROUP (C# twin: LowerGroup) — one `role="group"` host a reader names by its
 * `aria-label` and then walks into. No label, no `aria-label` (the lowerLiveRegion rule). The
 * host takes the child's fill and cap, as every role-bearing wrapper's does.
 */
function lowerGroup(node: GroupNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, { role: 'group' }, node.label, false);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A SUBTREE HEARD AS ONE STOP (C# twin: LowerMergeSemantics): a host, and the child lowered inside it,
 * then read by `mergeReading`, which names the one stop by the parts it hides. The host takes the
 * child's fill and cap, as the group's does.
 *
 * With a `headingLevel` the host IS the heading, and what it is written as is decided AFTER the child is
 * lowered, from the markup this lowering wrote and never from the node the developer handed over
 * (`isPhrasing`): an `h{level}` when everything inside is phrasing content, so a text title stays the
 * heading a crawler reads, and a `div` with `role="heading"` and `aria-level` when it is not, since a row
 * cannot sit inside a heading element. The two are one heading with one name. A payload may predate the
 * field or carry anything at all, so a level HTML does not have is no heading rather than an `h9`.
 */
function lowerMergeSemantics(node: MergeSemanticsNode, context: LoweringContext, path: string): HtmlNode {
  const child = lowerNode(node.child, context, null, path + '/0');
  const level = node.headingLevel;
  const heading =
    child !== null && typeof level === 'number' && Number.isInteger(level) && level >= 1 && level <= 6;
  const attributes: Record<string, string> = {};
  let tag = 'div';
  if (heading) {
    if (isPhrasing(child)) tag = `h${level}`;
    else {
      attributes['role'] = 'heading';
      attributes['aria-level'] = String(level);
    }
  }
  const host = semanticsHost(node.child, attributes, undefined, false, tag, heading);
  if (child) {
    host.children.push(child);
    mergeReading(host, child, `eq-merge-${pathScope(path)}`, heading);
  }
  return host;
}

/**
 * Whether the markup lowered for a subtree is PHRASING CONTENT ONLY (C# twin: PhrasingContent): text and
 * the elements that sit inside a line of text, which is all an `h1`-`h6` may hold. A `span` (a text and
 * its runs) and an `a` holding phrasing, a `br`, an `img` and an `svg` with everything inside it; any
 * other element (a `div` from a box, a row or a stack, a `button`, an `input`) is not.
 */
function isPhrasing(node: HtmlNode | null): boolean {
  if (node === null) return false;
  if (node.tag === '#text') return true;
  switch (node.tag) {
    case 'svg':
    case 'br':
    case 'img':
      return true;
    case 'span':
    case 'a':
      return node.children.every(isPhrasing);
    default:
      return false;
  }
}

/**
 * A SUBTREE A READER PASSES OVER (C# twin: LowerExcludeSemantics): a host marked `aria-hidden` while it
 * excludes, and a plain one when it does not, so the shape is the same either way.
 */
function lowerExcludeSemantics(node: ExcludeSemanticsNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, {}, undefined, false);
  if (node.excluding !== false) host.attributes['aria-hidden'] = 'true';
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A PART THAT NAMES OR DESCRIBES ITS NEAREST NAMEABLE (C# twin: LowerPart, #1916): a host with no role, and the child
 * lowered inside it. Which nameable it reaches, and the id it then takes, the funnel settles as the walk unwinds
 * (naming-parts.ts).
 */
function lowerPart(node: LabelPartNode | DescriptionPartNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, {}, undefined, false);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A PART NAMED BY ITS AUTHOR (C# twin: LowerSemantics, #1935): a host whose role takes the name its author writes,
 * `role="img"`, which makes what it holds presentational, so the part is one stop named by its label and nothing it
 * draws is heard besides. With no label the host bears no role and what it holds speaks for itself.
 */
function lowerSemantics(node: SemanticsNode, context: LoweringContext, path: string): HtmlNode {
  const named = !!node.label;
  const host = semanticsHost(node.child, named ? { role: 'img' } : {}, named ? node.label : undefined, false);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * THE ONE HOST of the nine wrappers that put an element between a parent and its child to carry semantics
 * (C# twin: SemanticsHost): progress, adjustable, liveRegion, group, mergeSemantics, excludeSemantics,
 * labelPart, descriptionPart and semantics. It is the web's stand-in for Flutter's `Semantics` proxy box, which takes exactly its child's size, and it
 * writes the rule once: the box a reader outlines is the box it names, so the host takes the child's width
 * contract (`fit-content`, or `100%` when the child fills), the child's cap as `max-width` and `100%` height
 * when the child fills down. A wrapper that took the width and dropped the rest is the half-contract that
 * made the Link diverge (#239, #241, held by role-host-bounds.spec.ts).
 *
 * What differs is the role's `attributes` (none for the four that bear no role, nor for an unnamed semantics), the accessible `label`,
 * written right after them when it is not empty, whether the host `takesPointer` (`pointer-events:
 * auto`, the adjustable's), and its `tag`, a `div` unless a merge that is a heading writes an `h1`-`h6`. A
 * `heading` host with no cap of its child's is capped at the line it sits on (`max-width: 100%`), as Flutter's
 * proxy box takes its parent's maximum: a one-line title cannot wrap, so `fit-content` alone grows to the whole
 * text, past the bar, and its ellipsis never shows (#1611). The child is not lowered here. The style's keys are written in the
 * order the adjustable's host always had (width, max-width, pointer-events, height), so the order
 * the atomic rules are first registered in does not move.
 */
function semanticsHost(
  child: VisualNodeValue,
  attributes: Record<string, string>,
  label: string | undefined,
  takesPointer: boolean,
  tag = 'div',
  heading = false,
): HtmlNode {
  const fill = fills(child);
  const cap = capsAt(child);
  const host = element(tag, {
    width: fill.width ? '100%' : 'fit-content',
    'max-width': sizeValue(cap) ?? (heading ? '100%' : undefined),
    'pointer-events': takesPointer ? 'auto' : undefined,
    height: fill.height ? '100%' : undefined,
  });
  for (const [name, value] of Object.entries(attributes)) host.attributes[name] = value;
  if (label) host.attributes['aria-label'] = label;
  return host;
}

/** The ARIA roles of the controls a merge's stop becomes (C# twin: MergedReading's ControlRoles). */
const MERGE_CONTROL_ROLES = new Set([
  'button', 'link', 'textbox', 'searchbox', 'slider', 'checkbox', 'switch', 'gridcell', 'radio', 'tab',
  'menuitem', 'menuitemcheckbox', 'menuitemradio', 'option', 'combobox', 'treeitem',
]);

/**
 * How a merge is written into the markup it lowered (C# twin: MergedReading, whose summary says why).
 * The subtree is cut into the parts a reader would have stopped on, a layout element walked into, so the
 * parts of a row are named apart; each part with something to say is named by an id and hidden, and the first control, or the host as a group when there is none,
 * names itself by them in reading order. Every element walked is REACHED INTO, so a component inside is
 * never lowered again without the merge around it. A merge that is a `heading` is the one difference: the
 * host is the stop, whatever is inside, named by the parts it hides, and a control inside is left as it is
 * and is no part of the name.
 */
function mergeReading(host: HtmlNode, child: HtmlNode, prefix: string, heading = false): void {
  const control = heading ? null : firstMergeControl(child);
  const ids: string[] = [];
  let next = 0;
  const idOf = (node: HtmlNode, fresh: string): string => {
    const id = node.attributes['id'];
    if (id) return id;
    node.attributes['id'] = fresh;
    return fresh;
  };
  const collect = (node: HtmlNode): void => {
    reachedInto(node);
    if (node.tag === '#text' || mergeHidden(node)) return;
    if (node === control) {
      // A control an inner merge already named keeps the parts it was named by, its own id among them.
      const inner = node.attributes['aria-labelledby'];
      if (inner) ids.push(...inner.split(' ').filter((id) => id));
      else ids.push(idOf(node, `${prefix}-c`));
      return;
    }
    if (isMergeControl(node)) return;
    const merged = node.attributes['aria-labelledby'];
    if (merged) {
      // An inner merge's group: its parts become this merge's, and the group is no stop of its own any more.
      ids.push(...merged.split(' ').filter((id) => id));
      delete node.attributes['aria-labelledby'];
      // An inner merge that was a heading is no heading any more: the outer one is the stop.
      if (node.attributes['role'] === 'heading') delete node.attributes['aria-level'];
      delete node.attributes['role'];
      return;
    }
    if (mergeHolds(node, control, namedByAuthor(node)) || !readsAsOne(node)) {
      for (const inner of node.children) collect(inner);
      return;
    }
    if (!saysSomething(node)) return;
    ids.push(idOf(node, `${prefix}-${next++}`));
    node.attributes['aria-hidden'] = 'true';
  };
  collect(child);
  if (control) {
    // Only its own name: nothing to join, so the control is read as it was.
    if (ids.length > 1) control.attributes['aria-labelledby'] = ids.join(' ');
  } else if (ids.length > 0) {
    // A heading is named by its parts and names itself; a control inside it is no part of the name.
    if (!heading) host.attributes['role'] = 'group';
    host.attributes['aria-labelledby'] = ids.join(' ');
  }
}

/** An element a person operates: its written role is a control's, or, with none, its tag is one. */
function isMergeControl(node: HtmlNode): boolean {
  const role = node.attributes['role'];
  if (role !== undefined) return MERGE_CONTROL_ROLES.has(role.split(' ').filter((token) => token)[0] ?? '');
  switch (node.tag) {
    case 'button':
    case 'textarea':
    case 'select':
      return true;
    case 'a':
      return node.attributes['href'] !== undefined;
    case 'input':
      return node.attributes['type'] !== 'hidden';
    default:
      return false;
  }
}

function mergeHidden(node: HtmlNode): boolean {
  return node.attributes['aria-hidden'] === 'true' || node.attributes['hidden'] !== undefined;
}

function firstMergeControl(node: HtmlNode): HtmlNode | null {
  if (node.tag === '#text' || mergeHidden(node)) return null;
  if (isMergeControl(node)) return node;
  for (const inner of node.children) {
    const found = firstMergeControl(inner);
    if (found) return found;
  }
  return null;
}

/** Whether an element must be walked into rather than be a part: it holds a control, which a hidden part
 *  would hide with it, or something a reader already passes over (C# twin: Holds). An element named by its
 *  author is read by that name, so what it holds hidden cannot reach it and only a control counts (#1935). */
function mergeHolds(node: HtmlNode, control: HtmlNode | null, byAuthor = false): boolean {
  return node.children.some(
    (inner) =>
      inner.tag !== '#text' &&
      (inner === control || isMergeControl(inner) || (!byAuthor && mergeHidden(inner)) ||
        mergeHolds(inner, control, byAuthor)),
  );
}

/** Whether an element is named by its author, an `aria-label` or an `alt`, rather than by what it holds (C# twin:
 *  NamedByAuthor). */
function namedByAuthor(node: HtmlNode): boolean {
  return !!node.attributes['aria-label'] || !!node.attributes['alt'];
}

/** The roles that group what they hold, walked into like a layout element (C# twin: ContainerRoles). */
const MERGE_CONTAINER_ROLES = new Set([
  'group', 'status', 'log', 'alert', 'list', 'listbox', 'table', 'grid', 'row', 'rowgroup', 'tablist',
  'radiogroup', 'dialog', 'alertdialog', 'tree', 'region', 'none', 'presentation',
]);

/** Whether an element is one part: it holds only text, it is named by a label, it is an image, or it has a
 *  role of its own that does not group what it holds (C# twin: ReadsAsOne). */
function readsAsOne(node: HtmlNode): boolean {
  const role = node.attributes['role'];
  if (role !== undefined) return !MERGE_CONTAINER_ROLES.has(role.split(' ').filter((token) => token)[0] ?? '');
  if (node.attributes['aria-label'] || node.attributes['alt']) return true;
  return node.tag === 'img' || (node.children.length > 0 && node.children.every((inner) => inner.tag === '#text'));
}

/** Whether a part has a word for a reader: text, or an element named by a label. */
function saysSomething(node: HtmlNode): boolean {
  if (node.tag === '#text') return (node.textContent ?? '').trim().length > 0;
  if (mergeHidden(node)) return false;
  if (node.attributes['aria-label'] || node.attributes['alt']) return true;
  return node.children.some(saysSomething);
}

/**
 * ADJUSTMENT semantics (C# twin: the Photon host's arrow dispatch): one focusable wrapper for the
 * whole control, arrows nudge, and the inner press targets stay pointer-only — the wrapper is the
 * Tab stop, so the browser's own focus order matches the native one.
 */
function lowerAdjustable(node: AdjustableNode, context: LoweringContext, path: string): HtmlNode {
  const role = node.role ?? 'slider';
  // ARIA pairs the role with the value, so BOTH halves are derived here rather than copied (C# twin:
  // WebLoweringVisitor's AriaRole). The value is a SLIDER's or a SEPARATOR's and no other role's, and
  // one with no value is neither: both REQUIRE aria-valuenow, so it announces `group` — a focusable
  // container the arrows adjust, with no position of its own. Deriving it here is what makes the
  // rule unoutrunnable, since the component library is not the only way an adjustable node is built.
  const valued = role === 'slider' || role === 'separator';
  const value = valued ? node.value : undefined;
  const host = semanticsHost(
    node.child,
    { role: valued && !value ? 'group' : role, tabindex: '0' },
    node.label,
    true,
  );
  // The orientation a reader hears (C# twin: AriaOrientation), only on a host that IS a slider or a
  // separator. A separator is the line between two things, across the axis it moves on, and ARIA's
  // default for it is horizontal, so it is always written; a horizontal slider writes nothing.
  const vertical = node.axis === 'vertical';
  if (value && role === 'separator') host.attributes['aria-orientation'] = vertical ? 'horizontal' : 'vertical';
  else if (value && vertical) host.attributes['aria-orientation'] = 'vertical';
  // The VALUE, for a role that has one (C# twin: LowerAdjustable). role="slider" REQUIRES
  // aria-valuenow, so the host emitted invalid ARIA until this existed — a name and no number. The
  // bounds go with it or the number is read against ARIA's own 0-100 default, which no slider here
  // uses; aria-valuetext REPLACES the number for a reader, so it is emitted only when given.
  if (value) {
    host.attributes['aria-valuenow'] = num(value.now);
    host.attributes['aria-valuemin'] = num(value.min);
    host.attributes['aria-valuemax'] = num(value.max);
    // INSIDE the gate, unlike the Progress arm (C# twin: LowerAdjustable). An Adjustable with no
    // value is a tablist or a radiogroup, and words there would describe a value the host never
    // claims to have.
    if (node.valueText) host.attributes['aria-valuetext'] = node.valueText;
  }
  if (node.onAdjust) {
    const adjust = node.onAdjust;
    // A slider's or a separator's vertical axis is VALUE (up increases); a radiogroup's or tablist's is
    // READING ORDER (down is next) — WAI-ARIA's own split, one mapping per role family.
    const downIsNext = !valued;
    host.events['keydown'] = ((event: KeyboardEvent) => {
      // The horizontal arrows are next and previous in the direction the element reads in, read from the
      // nearest [dir] at the key (C# twin: the direction the visitor lowered under). ArrowUp and ArrowDown
      // do not depend on it.
      const reversed = readsRightToLeft(event.currentTarget as Element | null);
      const direction =
        event.key === 'ArrowRight'
          ? reversed
            ? -1
            : 1
          : event.key === 'ArrowLeft'
            ? reversed
              ? 1
              : -1
            : event.key === 'ArrowUp'
              ? downIsNext
                ? -1
                : 1
              : event.key === 'ArrowDown'
                ? downIsNext
                  ? 1
                  : -1
                : 0;
      if (direction === 0) return;
      event.preventDefault(); // an arrow that also scrolls the page is two answers to one key
      adjust(direction);
    }) as unknown as EventHandler;
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/** What a composite keeps between renders: the focus version it was last built with, and its host. */
class CompositeFocusState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  built: number | null = null;
  host: HTMLElement | null = null;

  dispose(): void {
    this.host = null;
  }
}

/** Gives a composite's host the keyboard once the render that asked for it is in the page: the field it
 * replaces must be gone first, or its blur would answer after the focus moved. */
function focusCompositeAfterRender(state: CompositeFocusState): void {
  const focus = () => {
    const host = state.host;
    if (host?.isConnected && document.activeElement !== host) host.focus({ preventScroll: true });
  };
  if (typeof queueMicrotask === 'function') queueMicrotask(focus);
  else setTimeout(focus, 0);
}

/** The id a cell answers to for aria-activedescendant — the C# twin builds the same string. */
function navigableCellId(scope: string, row: number, item: number): string {
  return `eq-cell-${scope}-${row}-${item}`;
}

/**
 * A KEY, as the MOVE it means (C# twin: NavigableMove). The design system's C15 keyboard: arrows
 * walk a day, PgUp/PgDn a month, +Shift a year, Home/End the week's bounds. Returns null for a key
 * this composite does not claim — which must then reach the page untouched, or an inline grid
 * would eat the browser's own Home/End.
 */
function navigableMove(event: KeyboardEvent, direction: TextDirectionValue): NavigableMoveValue | null {
  const rightToLeft = direction === 'rightToLeft';
  switch (event.key) {
    // The horizontal arrows are the next and the previous item ALONG THE READING, so what each means
    // depends on the direction; every other key means the same in both (C# twin: NavigableKeys.Move).
    case 'ArrowLeft':
      return rightToLeft ? 'nextItem' : 'previousItem';
    case 'ArrowRight':
      return rightToLeft ? 'previousItem' : 'nextItem';
    case 'ArrowUp':
      return 'previousRow';
    case 'ArrowDown':
      return 'nextRow';
    case 'PageUp':
      return event.shiftKey ? 'previousSection' : 'previousPage';
    case 'PageDown':
      return event.shiftKey ? 'nextSection' : 'nextPage';
    case 'Home':
      return 'rowStart';
    case 'End':
      return 'rowEnd';
    default:
      return null;
  }
}

/**
 * The 2-D composite (C# twin: LowerNavigable). One focusable host with the grid role and the name,
 * one `display:contents` row per declared row — the row exists for assistive tech and not for
 * layout, so the caller's Grid or Column keeps placing the cells exactly as before.
 *
 * FOCUS-SCOPED on purpose: the handler sits on the host, so two grids on one page never answer the
 * same arrow. That is the line between this and `Shortcut`, which is page-level by design and stays
 * the tool for Esc-dismiss and ⌘K.
 */
function lowerNavigable(node: NavigableNode, context: LoweringContext, path: string): HtmlNode {
  const host = element('div', {});
  // A TREE's rows are its visible items, and a tree must not hold rows (#1529): they are lowered as
  // they are, and numbered by the same walk under the same id scheme (the C# twin does the same).
  const tree = node.role === 'tree';
  host.attributes['role'] = tree ? 'tree' : 'grid';
  host.attributes['tabindex'] = '0';
  if (node.label) host.attributes['aria-label'] = node.label;
  const scope = pathScope(path);
  if (node.activeCell)
    host.attributes['aria-activedescendant'] = navigableCellId(
      scope,
      node.activeCell[0],
      node.activeCell[1],
    );

  // The keyboard back to the composite's stop when a version higher than the one it was last built with
  // arrives: a field inside it closed (C# twin: PhotonHost's focus versions). The first build only records
  // the version, so a composite mounted with any version takes nothing.
  if (typeof document !== 'undefined') {
    const state = nodeStateFor(positionOf(context.frame, node), CompositeFocusState);
    const version = node.focusVersion ?? 0;
    const built = state.built;
    state.built = version;
    host.events['eq:mounted'] = ((element: HTMLElement) => {
      state.host = element;
    }) as unknown as EventHandler;
    if (built !== null && version > built) focusCompositeAfterRender(state);
  }

  if (node.onMove) {
    const move = node.onMove;
    const search = node.onTextSearch ?? null;
    host.events['keydown'] = ((event: KeyboardEvent) => {
      // A key typed into a field inside the composite (a tree's rename field) is the field's: an arrow
      // moves its caret and a letter is typed, and neither moves the composite. Only a FIELD: a grid's
      // cell a press focused still sends its keys up to the composite, as it always did.
      if (typedIntoAField(event)) return;
      // Read where the composite sits, at the key: a Directionality that changed under a kept position
      // rewrote one attribute, not this handler.
      const which = navigableMove(event, readsRightToLeft(event.currentTarget as Element | null) ? 'rightToLeft' : 'leftToRight');
      if (which !== null) {
        // An arrow that also scrolls the page is two answers to one key.
        event.preventDefault();
        move(which);
        return;
      }
      // A character the composite searches with is its own, not the page's (a find-as-you-type
      // would otherwise take it too).
      if (search !== null && isTextSearch(event)) {
        event.preventDefault();
        search(event.key);
      }
    }) as unknown as EventHandler;
  }

  const rows = node.rows ?? [];
  for (let index = 0; index < rows.length; index++) {
    if (tree) {
      const items = lowerNode(rows[index], context, null, `${path}/${index}`);
      if (!items) continue;
      numberCells(items, 'treeitem', scope, index, { next: 0 });
      host.children.push(items);
      continue;
    }
    const row = element('div', { display: 'contents' });
    row.attributes['role'] = 'row';
    const lowered = lowerNode(rows[index], context, null, `${path}/${index}`);
    const isHeader = node.hasHeaderRow === true && index === 0;
    if (lowered) {
      row.children.push(lowered);
      if (isHeader) markColumnHeaders(lowered);
    }
    // The cells are IDENTIFIED — an aria-activedescendant pointing at an id nothing carries is a
    // dangling reference, which reads to assistive tech as no focus at all.
    if (!isHeader) numberCells(row, 'gridcell', scope, index, { next: 0 });
    host.children.push(row);
  }
  return host;
}

/** Ids every cell of the composite's kind (a grid's gridcells, a tree's treeitems) of one row in
 * tree order — the C# twin numbers the same way. */
function numberCells(
  node: HtmlNode,
  role: 'gridcell' | 'treeitem',
  scope: string,
  row: number,
  counter: { next: number },
): void {
  if (node.attributes?.role === role) {
    node.attributes['id'] = navigableCellId(scope, row, counter.next);
    counter.next++;
  }
  for (const child of node.children ?? []) numberCells(child as HtmlNode, role, scope, row, counter);
}

/** Whether an event's target is a text field (or inside one): what it receives is the field's, never the
 * composite's or the item's around it. */
function typedIntoAField(event: Event): boolean {
  const target = event.target as Element | null;
  return (
    target?.closest?.('input, textarea, select, [contenteditable="true"], [contenteditable=""]') != null
  );
}

/** Whether a key press is a character a composite searches with (C# twin: `IsTextSearch`): one
 * printable character, no modifier but Shift, and never Space, which is a key of its own. */
function isTextSearch(event: KeyboardEvent): boolean {
  return (
    event.key.length === 1 && event.key !== ' ' && !event.ctrlKey && !event.metaKey && !event.altKey
  );
}

/**
 * The header row's cells NAME their columns (design system C15: the day names). They are the row
 * content's DIRECT children — whatever the caller laid out, one element per column — so the rule
 * is structural rather than a guess about what a header looks like.
 */
function markColumnHeaders(rowContent: HtmlNode): void {
  for (const child of rowContent.children ?? []) {
    const cell = child as HtmlNode;
    if (cell.attributes) cell.attributes['role'] = 'columnheader';
  }
}

/**
 * The C# `SimulatedState` flags, by value — a [Flags] enum crosses as its number.
 */
const SIMULATED_HOVERED = 1;
const SIMULATED_PRESSED = 2;
const SIMULATED_FOCUSED = 4;

/**
 * Draws the subtree in the given states (the C# `LowerSimulated`). `:hover` and `:focus-visible`
 * cannot be forced from CSS — nothing can, which is the point of a pseudo-class — so the diffs
 * those rules carry fold into the BASE style instead. Same declarations, so the picture is honest.
 */
function lowerSimulated(
  node: SimulatedNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const previous = walkState.simulatedState;
  const previousInControl = walkState.inControl;
  // Nested previews COMBINE: a hovered card holding a pressed button is two nodes, and the inner
  // one must not turn the outer's hover off.
  walkState.simulatedState = previous | node.state;
  walkState.inControl = false;
  try {
    return lowerNode(node.child, context, horizontalAxis, path + '/0');
  } finally {
    walkState.simulatedState = previous;
    walkState.inControl = previousInControl;
  }
}

/**
 * Arms the in-flow intent while the child BUILDS (the C# `LowerInFlow`). The overlay reads it in
 * its own build — the only moment the answer can change anything, because by the time a tree exists
 * the scrim and the layer are already in it.
 */
/**
 * A component the walk can go THROUGH: one that builds its own node.
 *
 * Every `UiComponent`, with or without state, carries `nodeKind === 'component'`. The build is
 * tested too because it is the thing this walk needs, the offsets living in the node a component
 * BUILDS, and a value that only declares one still answers it.
 */
function buildsItsOwnNode(node: unknown): boolean {
  const candidate = node as { nodeKind?: string; build?: unknown } | null | undefined;
  return candidate?.nodeKind === 'component' || typeof candidate?.build === 'function';
}

/**
 * A Stack child as the STACK sees it: a component is read through to what its position built, so a
 * `Positioned` it returns still positions (the C# `ResolveForPositioning` with a frame). Anything
 * else passes through untouched, and a component that built nothing is no layer at all.
 *
 * The lowering of the result happens where it always did — this only decides which branch the child
 * takes, which is the decision `child.nodeKind === 'positioned'` was getting wrong. The frame built
 * every component already, through the owner's boundary and its bound, so the walk ends wherever
 * the chain of components does.
 */
function resolveStackChild(
  child: VisualNodeValue,
  context: LoweringContext,
): { node: VisualNodeValue; position: Position | null } | null {
  // Each step of a chain of components is read inside the position the step before it found, as a
  // component's own lowering reads it, so the chain descends to where its engine stopped it, and what
  // the last one built is lowered inside that last position (C# twin, #1544).
  const frame = frameOf(context);
  let node = child;
  let position: Position | null = null;
  while (buildsItsOwnNode(node)) {
    const at: VisualNodeValue = node;
    const step: ComponentPosition = frame.within(position, () => frame.at(at));
    if (!step.built) return null;
    node = step.built as unknown as VisualNodeValue;
    position = step.position;
  }
  return { node, position };
}

/**
 * A value for a subtree, lowered as its child one step down (C# `Visit(InheritedComponent)`). A
 * `Directionality` is the one the page itself hears (#1568): it writes `dir` on its child's own element,
 * so every start and end the subtree writes as logical CSS mirrors under it, and a direction that changes
 * rewrites one attribute. It adds no element, which would take what a parent writes on its child; an
 * element that already says its direction keeps it, so the nearest `Directionality` wins.
 */
function lowerInherited(
  node: InheritedNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  const direction = directionSetBy(node);
  if (direction !== null && child && child.tag !== '#text' && child.attributes['dir'] === undefined) {
    child.attributes['dir'] = direction === 'rightToLeft' ? 'rtl' : 'ltr';
  }
  return child;
}

/**
 * The C# `LowerInView` twin: a display:contents wrapper the runtime observes. The server emits the
 * same element without the marker — it cannot watch anything — so hydration is an attribute diff
 * rather than a replaced subtree.
 */
function lowerInView(
  node: InViewNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;

  const wrapper = element('div', { display: 'contents' }, [child]);
  // The marker goes on the CHILD, never on the wrapper. display:contents generates no box, so an
  // IntersectionObserver pointed at the wrapper watches a 0×0 rectangle at the origin — it observes
  // faithfully and reports about a place the heading never is. The wrapper still exists because the
  // server emits it and hydration is an attribute diff; it just has nothing to measure.
  const observed = child.tag ? child : wrapper;
  observed.attributes['data-eq-inview'] = declareInView(positionOf(context.frame, node), {
    threshold: node.threshold ?? 0,
    onChanged: node.onChanged ?? (() => {}),
  });
  return wrapper;
}

/**
 * The child, lowered where it stands. Whether it was asked to draw in the flow is read by the
 * components below from their positions (`underInFlow`), which every tree the browser lowers has, so
 * no ambient channel is armed (#1395).
 */
function lowerInFlow(
  node: InFlowNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  return lowerNode(node.child, context, horizontalAxis, path + '/0');
}

/**
 * S5 programmable hover (the C# LowerHoverable twin): a layout-transparent div whose
 * mouseenter/mouseleave feed the boolean callback. Fill passes through like Pressable's button.
 */
function lowerHoverable(node: HoverableNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  if (node.onChanged) {
    const changed = node.onChanged;
    host.events['mouseenter'] = (() => changed(true)) as EventHandler;
    host.events['mouseleave'] = (() => changed(false)) as EventHandler;
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/** The C# BuildAnchorPanel twin. */
function buildAnchorPanel(node: AnchoredNode, context: LoweringContext, path: string): HtmlNode {
  // A panel at a point of the anchor (#1531) takes no edge's class: its corner stands at the point, plus the gap
  // on both axes (C# twin).
  const at = node.at ?? null;
  const top =
    at === null &&
    (node.placement === 'topStart' || node.placement === 'topEnd' || node.placement === 'topCenter');
  const gap = node.gap ?? 4;
  // HOVER BRIDGE (C# twin): hover-open panels carry the gap as PADDING — part of the hoverable
  // area — so crossing it never drops the host's :hover. Click-open panels keep the margin.
  const gapProp = node.openOnHover === true ? 'padding' : 'margin';
  const motion = node.openOnHover === true ? null : node.motion;
  const closed = motion && node.open !== true;
  // C# twin: open/close glide — fade + a MotionLiftDp nudge toward the anchor; closed ends
  // visibility:hidden (gone from hit-testing and the Tab order once the exit completes).
  const panel = element('div', {
    top: at ? px(at.y) : undefined,
    left: at ? px(at.x) : undefined,
    'margin-left': at && node.openOnHover !== true ? px(gap) : undefined,
    ...(top ? { [`${gapProp}-bottom`]: px(gap) } : { [`${gapProp}-top`]: px(gap) }),
    transition: motion ? motionTransition(motion, true) : undefined,
    opacity: closed ? '0' : undefined,
    transform: closed
      ? `translateY(${px(top ? ANCHOR_MOTION_LIFT : -ANCHOR_MOTION_LIFT)})`
      : undefined,
    // C# twin: a hover panel at rest is hidden, not only transparent, or a reader meets a closed
    // tooltip as a line of its own (#1329); the theme's reveal rules show it.
    visibility: closed || node.openOnHover === true ? 'hidden' : undefined,
    'pointer-events': closed ? 'none' : undefined,
  });
  if (node.matchAnchorWidth === true) prependClass(panel, 'eq-anchor-match');
  if (!at) prependClass(panel, anchorPlacementClass(node.placement));
  prependClass(panel, 'eq-anchor-panel');
  // Shown before it lowers, as an overlay's child is (C# twin). A panel is a layer of its own on Photon, so it is a
  // scope here too: a dialog panel takes the parts inside it, as a modal layer does, and any other panel drops them
  // (#1916, C# twin).
  const mark = beginParts();
  const content = lowerNode(showLayer(node, node.panel, context), context, null, path + '/1');
  if (content) panel.children.push(content);
  if (node.panelRole === 'dialog') containerLowered(mark, panel);
  else boundaryLowered(mark);
  return panel;
}

/** The C# PlacementClass twin. */
function anchorPlacementClass(placement: AnchoredNode['placement']): string {
  switch (placement) {
    case 'bottomEnd':
      return 'eq-anchor-b-end';
    case 'topStart':
      return 'eq-anchor-t-start';
    case 'topEnd':
      return 'eq-anchor-t-end';
    case 'bottomCenter':
      return 'eq-anchor-b-center';
    case 'topCenter':
      return 'eq-anchor-t-center';
    default:
      return 'eq-anchor-b-start';
  }
}

/**
 * C# twin of the SafeArea lowering: the browser fills `env(safe-area-inset-*)` — zero where there is
 * no cutout, the real number where there is. An edge the caller left out keeps only its own padding.
 */
function lowerSafeArea(node: SafeAreaNode, context: LoweringContext, path: string): HtmlNode {
  const extra = node.extra;
  const inset = (flag: number, name: string, own: number): string => {
    const env = `env(safe-area-inset-${name}, 0px)`;
    if ((node.edges & flag) === 0) return px(own);
    return own === 0 ? env : `calc(${env} + ${px(own)})`;
  };

  const wrapper = element('div', {
    'padding-top': inset(1, 'top', extra?.top ?? 0),
    'padding-bottom': inset(2, 'bottom', extra?.bottom ?? 0),
    'padding-left': inset(4, 'left', extra?.start ?? 0),
    'padding-right': inset(8, 'right', extra?.end ?? 0),
  });

  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) {
    // C# twin: transparent to its child's size, read off what the child lowered to (a component's
    // fill is only known once it has built), with the insets inside the box it takes.
    const asked = asksForAll(child);
    if (asked.width || asked.height) {
      mergeAtomicDeclaration(wrapper, 'box-sizing', 'border-box');
      if (asked.width) {
        // The whole width contract: the fill AND its cap (C# twin).
        mergeAtomicDeclaration(wrapper, 'width', '100%');
        if (asked.cap !== undefined) mergeAtomicDeclaration(wrapper, 'max-width', asked.cap);
      }
      if (asked.height) mergeAtomicDeclaration(wrapper, 'height', '100%');
      // FILL means the parent's extent, never more (C# twin, as lowerFlex writes it).
      if (asked.width) mergeAtomicDeclaration(wrapper, 'min-width', '0');
      if (asked.height) mergeAtomicDeclaration(wrapper, 'min-height', '0');
    }
    wrapper.children.push(child);
  }
  return wrapper;
}

/**
 * C# `AsksForAll`: the axes a lowered element asks its parent for all of, and its width cap, read
 * through every element that draws no box (a display:contents wrapper, an adaptive node's gate),
 * where every arm has to ask it — the page's media rules show one arm at a time, and the parent
 * cannot know which.
 */
function asksForAll(node: HtmlNode): { width: boolean; height: boolean; cap?: string } {
  reachedInto(node);
  const gate = (node.attributes['class'] ?? '').split(' ').some(isAdaptiveGate);
  if (gate || atomicDeclaration(node, 'display') === 'contents') {
    const inner = node.children.filter((child) => child.textContent === undefined).map(asksForAll);
    if (inner.length === 0) return { width: false, height: false };
    if (inner.length === 1) return inner[0];
    return { width: inner.every((arm) => arm.width), height: inner.every((arm) => arm.height) };
  }
  return {
    width: atomicDeclaration(node, 'width') === '100%',
    height: atomicDeclaration(node, 'height') === '100%',
    cap: atomicDeclaration(node, 'max-width'),
  };
}

/**
 * C# `Pinned.ScrolledBase`: what a header's scrolled diff is laid over. A header draws nothing of its
 * own, and its border is the hairline along its BOTTOM edge (BorderSides.Bottom = 4), the edge the
 * content scrolls under.
 */
const PINNED_BASE: BoxStyleValue = { borderSides: 4 } as BoxStyleValue;

function lowerPinned(node: PinnedNode, context: LoweringContext, path: string): HtmlNode {
  const float = node.float === true;
  const wrapper = element('div', {
    // Floating chrome (the fixed header) paints above the page; plain pinned stays in flow.
    position: float ? 'fixed' : 'sticky',
    top: px(node.offset),
    left: float ? '0' : undefined,
    right: float ? '0' : undefined,
    // CHROME, above anything the CONTENT can reach (C# twin's PinnedLayer). Plain pinned sat at 1,
    // one step above nothing, which is a number competing with other numbers: a raised card
    // (elevation carries 1–5) would out-stack the pinned header and scroll straight over it.
    // FLOATING chrome is a band above PINNED chrome, so two of them on one page do not tie.
    'z-index': float ? FLOATING_CHROME_LAYER : PINNED_LAYER,
    // Spec S6 (C# twin): the scrolled swap GLIDES instead of flipping in one frame.
    transition: node.transition ? transitionValue(node.transition) : undefined,
  });

  // SCROLL-LINKED diff (C# twin, #506): every member of it, through the builder a box's states
  // use, over the header's own base. The variant applies while the runtime marks the header
  // scrolled, from the surface the header pins to (scrolled-pinned.ts).
  if (node.scrolledStyle) {
    const classes = atomizeScrolled(diffEntries(node.scrolledStyle, PINNED_BASE));
    if (classes) mergeScrolledClasses(wrapper, classes);
    installScrolledController();
  }

  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) wrapper.children.push(child);

  // Marked so the offset publisher can MEASURE it — the C# realizer emits the identical attribute,
  // because a bookmark's room above itself is the height of the chrome covering it, and that
  // height is not knowable before layout.
  wrapper.attributes[PINNED_MARKER] = '1';
  return wrapper;
}

/** Append variant classes to an element's class attribute (sorted upstream). */
function mergeScrolledClasses(node: HtmlNode, classes: string): void {
  const existing = node.attributes['class'];
  node.attributes['class'] = existing ? `${existing} ${classes}` : classes;
}

/**
 * The `live` a binding declared at this point of the walk carries: none outside an arm, and
 * inside one the question "is every arm around it on screen", over the gates as they are HERE —
 * the walk moves on long before any key is pressed.
 */
function liveInEnclosingArms(): (() => boolean) | undefined {
  const gates = walkState.enclosingGates;
  return gates.length === 0 ? undefined : () => gates.every(adaptiveGateOpen);
}

/**
 * Spec S6 mirror of the C# LowerAdaptive: every declared variant gated by the fixed media rules,
 * each arm lowered by `place` — the rule of the parent that lays it out.
 *
 * WHERE THE DOCUMENT HOLDS ONE ARM (#1783), the node's position holds the arm the window resolves and
 * no other, and that arm is lowered alone, with no gate: the engine chose it for the window's width,
 * and a gate whose media query disagreed by a fraction of a pixel would show nothing. Each arm's box is
 * keyed by its index, the same in both cases, so the render after hydration keeps the shown arm's DOM
 * and takes the others out, and a window crossing a threshold swaps one box for the other.
 */
function lowerAdaptive(
  node: AdaptiveNodeValue,
  path: string,
  place: (arm: VisualNodeValue, path: string) => HtmlNode | null,
  context: LoweringContext,
): HtmlNode {
  if (!node.medium && !node.expanded) {
    return place(node.compact, path + '/0') ?? element('div', { display: 'contents' });
  }
  const mediumFrom = node.mediumFrom ?? 600;
  const expandedFrom = node.expandedFrom ?? 840;
  if (node.medium) noteThreshold(mediumFrom);
  if (node.expanded) noteThreshold(expandedFrom);
  const wrapper = element('div', { display: 'contents' });
  const position = context.frame?.elementAt(node) ?? null;
  // Where every arm is held, each declared arm is lowered, and one the frame has no position for fails
  // as any component the frame did not build does; only an owner holding one arm leaves arms out.
  const holds = (index: number): boolean =>
    position === null || position.owner.holdsEveryArm || position.childAt(index) !== null;
  if (position !== null && !position.owner.holdsEveryArm) {
    const arms = [node.compact, node.medium, node.expanded];
    const held = [0, 1, 2].filter((index) => arms[index] && holds(index));
    if (held.length === 1) {
      const shown = held[0];
      const lowered = place(arms[shown]!, `${path}/${shown}`);
      if (lowered) {
        const box = element('div', { display: 'contents' });
        box.key = `arm${shown}`;
        box.children.push(lowered);
        wrapper.children.push(box);
      }
      return wrapper;
    }
  }
  const addVariant = (variant: VisualNodeValue, gate: string, index: number) => {
    // A position that holds its arms one at a time is lowered above; one that still holds more (a render
    // that rebuilt only what was marked, right after the document stopped holding every arm) draws the
    // ones it holds, gated, until the page renders whole.
    if (!holds(index)) return;
    // Every declared arm is MOUNTED and only one is shown, so what an arm subscribes to has to know
    // which gate it sits behind — Photon lays out the one arm, and nothing in the others exists.
    const outer = walkState.enclosingGates;
    walkState.enclosingGates = [...outer, gate];
    let lowered: HtmlNode | null;
    try {
      lowered = place(variant, `${path}/${index}`);
    } finally {
      walkState.enclosingGates = outer;
    }
    if (!lowered) return;
    ensureAdaptiveGate(gate);
    wrapper.children.push({
      tag: 'div',
      key: `arm${index}`,
      attributes: { class: gate },
      events: {},
      children: [lowered],
    });
  };
  // Ranges chain off the DECLARED variants and this node's thresholds (C# twin) — a design that
  // switches at 1024 gets 1024 gates, not the spec's 600/840.
  addVariant(node.compact, gateCompactUntil(node.medium ? mediumFrom : expandedFrom), 0);
  if (node.medium)
    addVariant(node.medium, gateMediumFrom(mediumFrom, node.expanded ? expandedFrom : 0), 1);
  if (node.expanded) addVariant(node.expanded, gateExpandedFrom(expandedFrom), 2);
  return wrapper;
}

/** Spec S4 mirror: CSS Grid — identical track/gap/span strings to the C# LowerGrid. */
function lowerGrid(grid: GridNode, context: LoweringContext, path: string): HtmlNode {
  const tracks = grid.columns
    .map((t) =>
      t.repeats
        ? `repeat(auto-fill, minmax(min(${px(t.min ?? 0)}, 100%), ${num(t.value)}fr))` // C# twin: shrinks in a narrow grid
        : t.kind === 'fixed'
          ? px(t.value)
          : t.kind === 'fill'
            ? `${num(t.value)}fr`
            : 'auto',
    )
    .join(' ');
  const rowGap = grid.rowGap ?? grid.gap;
  const result = element('div', {
    'box-sizing': 'border-box',
    display: 'grid',
    'grid-template-columns': tracks,
    gap:
      rowGap !== grid.gap
        ? `${px(rowGap)} ${px(grid.gap)}`
        : grid.gap > 0
          ? px(grid.gap)
          : undefined,
    width: sizeValue(grid.width),
    height: sizeValue(grid.height, true),
    'flex-shrink': rigid(grid.width, grid.height),
    ...paddingEntries(grid.padding),
  });
  const item = (child: VisualNodeValue, childPath: string) =>
    lowerGridItem(child, context, childPath);
  for (let i = 0; i < grid.children.length; i++) {
    const lowered = placeChild(grid.children[i], path + '/' + i, context, item);
    if (lowered) result.children.push(lowered);
  }
  return result;
}

/** One cell of a grid (the C# `LowerGridItem` twin): the child, spanning the columns it asks for. */
function lowerGridItem(
  child: VisualNodeValue,
  context: LoweringContext,
  path: string,
): HtmlNode | null {
  const lowered = lowerNode(child, context, null, path);
  if (!lowered) return null;
  const span = child.gridSpan;
  if (span && span > 1) mergeAtomicDeclaration(lowered, 'grid-column', `span ${span}`);
  return lowered;
}

function lowerSpacer(spacer: SpacerNode, horizontalAxis: boolean | null): HtmlNode | null {
  if (horizontalAxis === null) return null; // layout-only outside a flex container

  const style: StyleEntries =
    spacer.flex > 0
      ? {
          flex: `${spacer.flex} 1 0%`,
          transition: spacer.animateChanges
            ? 'flex-grow var(--eq-motion-base) var(--eq-curve-standard)'
            : undefined,
        }
      : horizontalAxis
        ? { width: px(spacer.fixedLength), 'flex-shrink': '0' }
        : { height: px(spacer.fixedLength), 'flex-shrink': '0' };

  const node = element('div', style);
  node.attributes['aria-hidden'] = 'true';
  return node;
}

function isZeroInsets(insets: EdgeInsetsValue): boolean {
  return insets.start === 0 && insets.top === 0 && insets.end === 0 && insets.bottom === 0;
}

function isZeroRadii(radii: CornerRadiiValue): boolean {
  return (
    radii.topLeft === 0 && radii.topRight === 0 && radii.bottomRight === 0 && radii.bottomLeft === 0
  );
}

// The page-level seam lives in core/component.ts, which cannot import this module (components →
// runtime exports → component base = a cycle, and a cycle means an undefined base class). So the
// lowering hands its renderer DOWN to the leaf module instead. See component-boundary.ts.
setFailureRenderer(renderContainedFailure);

/** The text control `node` holds, an `input` or a `textarea`, or null (C# twin: `TextControlIn`). */
function textControlOf(node: HtmlNode): HtmlNode | null {
  if (node.tag === 'input' || node.tag === 'textarea') return node;
  for (const child of node.children) {
    const found = textControlOf(child);
    if (found) return found;
  }
  return null;
}

/** The element an anchored node's lowering made the combobox, its trigger's (C# twin: `ComboboxIn`, #2061). */
function comboboxOf(node: HtmlNode): HtmlNode | null {
  if (node.attributes['role'] === 'combobox') return node;
  for (const child of node.children) {
    const found = comboboxOf(child);
    if (found) return found;
  }
  return null;
}

/** Puts the caret of a text control at the end of its text; a control with no selection keeps none. */
/** Selects all of an entry's text, the caret at its end (`TextEntry.SelectOnFocus`). */
function selectAll(element: HTMLInputElement | HTMLTextAreaElement): void {
  try {
    element.setSelectionRange(0, element.value.length);
  } catch {
    // An input whose type has no selection (a number, an email) throws, and has nothing to select.
  }
}

function caretAtEnd(element: HTMLInputElement | HTMLTextAreaElement): void {
  const end = element.value.length;
  try {
    element.setSelectionRange(end, end);
  } catch {
    // An input whose type has no selection (a number, an email) throws, and has no caret to place.
  }
}

/**
 * What hears the raw pointer over a subtree (#1562, the C# LowerListener twin): the same layout-transparent div as a
 * context target, marked `data-eq-listener` with its behaviour, which the pointer controller (dom/pointer-listener.ts)
 * hit-tests and tells as `eq-pointer`, turned here into the C# callback of the event's phase.
 */
function lowerListener(node: ListenerNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-listener'] =
    node.behavior === 'opaque' ? 'opaque' : node.behavior === 'translucent' ? 'translucent' : 'defer';
  const callbacks: Partial<Record<string, ((event: HeardPointer) => void) | null | undefined>> = {
    down: node.onPointerDown,
    move: node.onPointerMove,
    up: node.onPointerUp,
    cancel: node.onPointerCancel,
    hover: node.onPointerHover,
    scroll: node.onPointerScroll,
  };
  host.events['eq-pointer'] = ((ev: Event) => {
    const heard = (ev as CustomEvent<HeardPointer>).detail;
    callbacks[heard.phase]?.(heard);
  }) as unknown as EventHandler;
  installPointerListener();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * Gestures of the app's own over a subtree (#1563, the C# LowerRawGestureDetector twin): the same layout-transparent
 * div as a listener, marked with its behaviour as a listener is, so the browser's hit test reads it by the same
 * rule, and marked `data-eq-gestures` for the arena's controller (dom/gesture-arena.ts). The controller asks it for
 * its factories with `eq-gestures` before its recognizers hear anything, and this handler, which every build
 * replaces, answers with the ones the latest build wrote.
 */
function lowerRawGestureDetector(node: RawGestureDetectorNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-listener'] =
    node.behavior === 'opaque' ? 'opaque' : node.behavior === 'translucent' ? 'translucent' : 'defer';
  host.attributes['data-eq-gestures'] = '';
  const gestures = node.gestures ?? [];
  host.events['eq-gestures'] = ((ev: Event) => {
    (ev as CustomEvent<GestureRequest>).detail.gestures = gestures as readonly GestureRecognizerFactory[];
  }) as unknown as EventHandler;
  installGestureArena();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * What a person can ask the menu of (#1531, the C# LowerContextTarget twin): the same layout-transparent div as a
 * drop area, marked `data-eq-context`, whose request the context controller (dom/context-request.ts) dispatches as
 * `eq-context-requested`, turned here into the C# callback.
 */
function lowerContextTarget(node: ContextTargetNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-context'] = node.enabled !== false ? 'on' : 'off';
  const requested = node.onRequested;
  host.events['eq-context-requested'] = ((ev: Event) =>
    requested((ev as CustomEvent<ContextRequest>).detail)) as unknown as EventHandler;
  installContextController();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A drop area (the C# LowerDropTarget twin): the same layout-transparent div as a Hoverable, marked
 * `data-eq-drop`, whose drag handlers read the files (dom/file-drop.ts). Lowering one also arms the
 * document's guard, so a file that misses every area is refused rather than opened over the page.
 */
function lowerDropTarget(node: DropTargetNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  const enabled = node.enabled !== false;
  host.attributes['data-eq-drop'] = enabled ? 'on' : 'off';
  Object.assign(host.events, dropHandlers(node.onDropped, node.onDragOverChanged, enabled));
  installDropGuard();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A list a pointer sorts (#1535, C# twin: LowerSortable): no element of its own, its CHILD marked as the
 * list the sortable controller finds, and the controller's custom events turned into the C# callbacks.
 */
function lowerSortable(
  node: SortableNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  child.attributes['data-eq-sort'] = node.group ?? '';
  child.attributes['data-eq-sort-id'] = node.id;
  child.attributes['data-eq-sort-axis'] = node.axis === 'horizontal' ? 'x' : 'y';
  if (node.label) {
    child.attributes['data-eq-sort-label'] = node.label;
    // A named list is a labelled group to a reader, unless what it marks already says what it is (a
    // tree's host). C# twin: LowerSortable.
    if (child.attributes['role'] === undefined) {
      child.attributes['role'] = 'group';
      if (child.attributes['aria-label'] === undefined) child.attributes['aria-label'] = node.label;
    }
  }
  if (node.nests) child.attributes['data-eq-sort-nests'] = '1';
  // A list whose items have depths (#1594): how far across the axis one depth is indented. C# twin: LowerSortable.
  // A finite indent above 0, the rule SortPlacement.HasDepths states (the lowering cannot import the twin).
  if (node.indent !== undefined && Number.isFinite(node.indent) && node.indent > 0)
    child.attributes['data-eq-sort-indent'] = num(node.indent);
  if (node.enabled === false) child.attributes['data-eq-sort-off'] = '1';
  // The words a reader hears while the keyboard sorts (#1564), which the controller reads from the list the item
  // was picked up from. A list with none says nothing. C# twin: LowerSortable.
  const words = node.announcements;
  if (words) {
    child.attributes['data-eq-sort-say-instructions'] = words.instructions;
    child.attributes['data-eq-sort-say-picked-up'] = words.pickedUp;
    child.attributes['data-eq-sort-say-moved'] = words.moved;
    child.attributes['data-eq-sort-say-moved-into'] = words.movedInto;
    child.attributes['data-eq-sort-say-refused'] = words.refused;
    child.attributes['data-eq-sort-say-dropped'] = words.dropped;
    child.attributes['data-eq-sort-say-dropped-into'] = words.droppedInto;
    child.attributes['data-eq-sort-say-put-back'] = words.putBack;
  }
  // The list's own look of a carried item (#1602), each member it sets, which the controller lays over the browser's
  // theme when it lifts an item from this list. A list with no style of its own writes none. C# twin: LowerSortable.
  const own = node.style;
  if (own) {
    if (own.liftedOpacity != null) child.attributes['data-eq-sort-look-lifted'] = num(own.liftedOpacity);
    if (own.copyOpacity != null) child.attributes['data-eq-sort-look-copy-opacity'] = num(own.copyOpacity);
    if (own.copyElevation != null) child.attributes['data-eq-sort-look-copy-elevation'] = String(own.copyElevation);
    if (own.maxLean != null) child.attributes['data-eq-sort-look-lean'] = num(own.maxLean);
  }
  const dropped = node.onDropped;
  child.events['eq-sort-dropped'] = ((ev: Event) =>
    dropped((ev as CustomEvent<SortDropValue>).detail)) as unknown as EventHandler;
  if (node.onHovered) {
    const hovered = node.onHovered;
    child.events['eq-sort-hovered'] = ((ev: Event) =>
      hovered((ev as CustomEvent<SortDropValue | null>).detail ?? null)) as unknown as EventHandler;
  }
  if (node.accepts) {
    const accepts = node.accepts;
    child.events['eq-sort-accepts'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: SortDropValue; accepted: boolean }>).detail;
      question.accepted = accepts(question.drop);
    }) as unknown as EventHandler;
  }
  installSortableController();
  return child;
}

/** The elements that take the keyboard's focus of their own. */
const FOCUSABLE_TAGS = new Set(['button', 'a', 'input', 'select', 'textarea']);

/**
 * An area items are carried over (#2117, C# twin: LowerDropZone): no element of its own, its CHILD marked as the zone
 * the zone controller finds, and the controller's custom events turned into the C# callbacks.
 */
function lowerDropZone(
  node: DropZoneNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  child.attributes['data-eq-zone'] = node.group ?? '';
  child.attributes['data-eq-zone-id'] = node.id;
  // The app's steps, which the controller snaps a place to and the keyboard moves by. An axis without one writes
  // nothing. C# twin: LowerDropZone.
  const across = node.step?.width ?? 0;
  const down = node.step?.height ?? 0;
  if (across > 0) child.attributes['data-eq-zone-step-x'] = num(across);
  if (down > 0) child.attributes['data-eq-zone-step-y'] = num(down);
  if (node.label) {
    child.attributes['data-eq-zone-label'] = node.label;
    // A named zone is a labelled group to a reader, unless what it marks already says what it is. C# twin:
    // LowerDropZone.
    if (child.attributes['role'] === undefined) {
      child.attributes['role'] = 'group';
      if (child.attributes['aria-label'] === undefined) child.attributes['aria-label'] = node.label;
    }
  }
  if (node.enabled === false) child.attributes['data-eq-zone-off'] = '1';
  // The words a reader hears while the keyboard carries an item, which the controller reads from the zone the item was
  // picked up from. A zone with none says nothing. C# twin: LowerDropZone.
  const words = node.announcements;
  if (words) {
    child.attributes['data-eq-zone-say-instructions'] = words.instructions;
    child.attributes['data-eq-zone-say-picked-up'] = words.pickedUp;
    child.attributes['data-eq-zone-say-moved'] = words.moved;
    child.attributes['data-eq-zone-say-refused'] = words.refused;
    child.attributes['data-eq-zone-say-dropped'] = words.dropped;
    child.attributes['data-eq-zone-say-put-back'] = words.putBack;
  }
  const dropped = node.onDropped;
  child.events['eq-zone-dropped'] = ((ev: Event) =>
    dropped((ev as CustomEvent<ZoneDropValue>).detail)) as unknown as EventHandler;
  if (node.onHovered) {
    const hovered = node.onHovered;
    child.events['eq-zone-hovered'] = ((ev: Event) =>
      hovered((ev as CustomEvent<ZoneDropValue | null>).detail ?? null)) as unknown as EventHandler;
  }
  if (node.accepts) {
    const accepts = node.accepts;
    child.events['eq-zone-accepts'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: ZoneDropValue; accepted: boolean }>).detail;
      question.accepted = accepts(question.drop);
    }) as unknown as EventHandler;
  }
  if (node.describes) {
    const describes = node.describes;
    child.events['eq-zone-describes'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: ZoneDropValue; said: string }>).detail;
      question.said = describes(question.drop);
    }) as unknown as EventHandler;
  }
  installDropZoneController();
  return child;
}

/**
 * One item carried over a zone (#2117, C# twin: LowerDragItem): its child marked with the item's id, and a target for
 * the pointer, which `none` from a transparent layer above would otherwise take away.
 */
function lowerDragItem(
  node: DragItemNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-zone-item'] = node.id;
  if (node.name) child.attributes['data-eq-zone-name'] = node.name;
  if (node.enabled === false) child.attributes['data-eq-zone-item-off'] = '1';
  // The keyboard carries an item from its focus: one that takes none of its own becomes a Tab stop (the C# twin decides
  // by the same tags).
  else if (child.attributes['tabindex'] === undefined && !FOCUSABLE_TAGS.has(child.tag))
    child.attributes['tabindex'] = '0';
  installDropZoneController();
  return child;
}

/**
 * One item a pointer picks up (#1535, C# twin: LowerSortableItem): its child marked with the item's id,
 * and a target for the pointer, which `none` from a transparent row above would otherwise take away.
 */
function lowerSortableItem(
  node: SortableItemNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-sort-item'] = node.id;
  // The name the keyboard's steps say, when the item has one of its own (#1538; C# twin: LowerSortableItem).
  if (node.name) child.attributes['data-eq-sort-name'] = node.name;
  // The item's depth in a list whose items have depths (#1594); 0, the top, is written as nothing.
  if (node.depth !== undefined && node.depth > 0) child.attributes['data-eq-sort-depth'] = String(node.depth);
  if (node.enabled === false) child.attributes['data-eq-sort-off'] = '1';
  // The keyboard sorts an item from its focus (#1536): one that takes none of its own becomes a Tab stop
  // (the C# twin decides by the same tags).
  else if (child.attributes['tabindex'] === undefined && !FOCUSABLE_TAGS.has(child.tag))
    child.attributes['tabindex'] = '0';
  installSortableController();
  return child;
}
