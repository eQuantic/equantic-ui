/**
 * What a node kind's lowering is, and where the walk finds it: the types the table and the walk share, and the
 * lookup that table fills. A leaf: it imports types only, so the walk and every family can import it without a cycle.
 */

import type { HtmlNode } from '../../core/types';
import type { ElementFrame } from '../element-frame';
import type { LoweredRecord } from '../lowered-records';
import type { PartsMark } from '../naming-parts';
import type { AdaptiveNodeValue, AdjustableNode, AnchoredNode, AnimatedBuilderValue, BorderCutoutNode, BoxNode, CameraPreviewNode, CanvasNodeValue, CodeSurfaceNode, ColorTokenValue, ComponentNode, ContentStyleValue, ContextTargetNode, ControlNode, CustomMultiChildLayoutValue, CustomSingleChildLayoutValue, DescriptionPartNode, DragDismissNode, DraggableNode, DragItemNode, DrawingNode, DropTargetNode, DropZoneNode, ExcludeSemanticsNode, FlexibleNode, FlexNodeValue, FocusScopeValueNode, FocusValueNode, GridNode, GroupNode, HeroNode, HeroPictureNode, HoverableNode, IconNode, ImageNode, InFlowNode, InheritedNode, InViewNode, LabelPartNode, LayoutBuilderValue, LayoutIdValue, LinkNode, ListenerNode, LiveRegionNode, LoopMotionNode, MeasuredNode, MergeSemanticsNode, NavigableNode, OpacityMaskNode, OverlayNode, PinnedNode, PositionedNode, PresenceNode, PressableNode, ProgressNode, RawGestureDetectorNode, SafeAreaNode, ScrollViewNode, SemanticsNode, SheetSurfaceNode, ShortcutNode, SimulatedNode, SortableItemNode, SortableNode, SpacerNode, SpinnerNode, StackNode, TableViewCellNode, TableViewportNode, TextEntryNode, TextNode, VectorNode, WebFrameNode } from '../nodes';
import type { NodeKind } from '../node-kinds.generated';
import type { STRATEGIES } from './strategies';

export interface LoweringContext {
  /** The TextPrimary token of the nearest theme, a section's inside one: a field's text and a caret's ink. */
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
  /**
   * True while a box above has a foreground at rest, a simulated state's included (C# `WebLoweringVisitor`'s
   * `_underForeground`, #2310): what names no colour inherits it, across a section's edge too, so a section below writes no
   * ink of its own. Part of what a lowered record keeps, as `content` is.
   */
  underForeground?: boolean;
  /**
   * The box above whose border states a cutout, which claims the `BorderCutout`s below it (C# `WebLoweringVisitor`'s
   * claim, #3011); a layer is a box of its own, so it starts with none.
   */
  cutout?: CutoutClaim | null;
  /**
   * Whether the tree is drawn APART from the page (`tree-apart.ts`): what a Hero's builder answers (#1561). A Hero in it
   * is its child and flies nowhere, since no screen gives way to it.
   */
  apart?: boolean;
  /**
   * Whether the tree stands in a layer the page keeps and does not show: a closed dialog, sheet or menu with a motion, which
   * Photon does not have at all. A Hero in it is on no screen (#1561).
   */
  offstage?: boolean;
}

/** What a box that states a cutout learns from the marks below it (C# `CutoutClaim`). */
export interface CutoutClaim {
  claimed: boolean;
  padding: number;
  /** The component the last mark was lowered in, which the box decides by and so is lowered with (lowered-records.ts). */
  within?: LoweredRecord | null;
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
  animatedBuilder: AnimatedBuilderValue;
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
  focus: FocusValueNode;
  focusScope: FocusScopeValueNode;
  grid: GridNode;
  group: GroupNode;
  control: ControlNode;
  hero: HeroNode;
  heroPicture: HeroPictureNode;
  hoverable: HoverableNode;
  icon: IconNode;
  image: ImageNode;
  inFlow: InFlowNode;
  inView: InViewNode;
  inherited: InheritedNode;
  labelPart: LabelPartNode;
  borderCutout: BorderCutoutNode;
  layoutBuilder: LayoutBuilderValue;
  layoutId: LayoutIdValue;
  link: LinkNode;
  listener: ListenerNode;
  liveRegion: LiveRegionNode;
  loopMotion: LoopMotionNode;
  measured: MeasuredNode;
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
export interface LoweringStrategy<K extends NodeKind> {
  lower: (node: NodeOfKind<K>, context: LoweringContext, horizontalAxis: boolean | null, path: string) => HtmlNode | null;
  settle?: (node: NodeOfKind<K>, lowered: HtmlNode, mark: PartsMark, path: string) => void;
  /**
   * Its element is all the node says: lowering it declares nothing to the pass (a shortcut, a layer, an observer, a
   * part of a name), keeps no state at its position and writes no id read off its path. A component that holds nothing
   * else is not lowered again while nothing in it built (`standing`, lowered-records.ts). Absent, it always is.
   */
  readonly stands?: true;
}

/**
 * A kind whose lowering rides its node's class: the module that registers it when it loads (`owner`, a path under
 * `src/` without its extension). The kind is in the table so the vocabulary's completeness is still checked, and
 * the strategy arrives with the class, so a page whose code builds no such node never loads its lowering.
 */
export interface DeferredLowering {
  readonly owner: string;
}

/** The entry of a kind whose lowering `owner` registers. */
export function deferredTo(owner: string): DeferredLowering {
  return { owner };
}

/** What the table holds for a kind: its strategy, or the module that brings it. */
export type TableEntry<K extends NodeKind> = LoweringStrategy<K> | DeferredLowering;

/** True for an entry that names an owner, which a strategy (it has `lower`) never does. */
export function isDeferred(entry: TableEntry<NodeKind>): entry is DeferredLowering {
  return 'owner' in entry;
}

/**
 * The kinds the table declares deferred, derived from the table itself: `registerLowering` cannot register a core
 * kind, and a kind cannot be both.
 */
export type DeferredKind = { [K in NodeKind]: (typeof STRATEGIES)[K] extends DeferredLowering ? K : never }[NodeKind];

/**
 * A strategy as the walk calls it, once the node's kind has picked it. The table above is what proves each one takes
 * the node of its own kind; the walk holds only a kind it read off the node, so it hands the node over as `never`.
 */
interface PickedStrategy {
  lower: (node: never, context: LoweringContext, horizontalAxis: boolean | null, path: string) => HtmlNode | null;
  settle?: (node: never, lowered: HtmlNode, mark: PartsMark, path: string) => void;
  readonly stands?: true;
}

const strategies = new Map<string, PickedStrategy>();
const owners = new Map<string, string>();

/**
 * Fills the lookup with the table `strategies.ts` declares: every kind the vocabulary declares, or `tsc` fails. A
 * deferred kind notes its owner and keeps what its owner already registered, since a module that registers can run
 * before the table does.
 */
export function installStrategies(table: { [K in NodeKind]: TableEntry<K> }): void {
  for (const [kind, entry] of Object.entries(table) as [string, TableEntry<NodeKind>][]) {
    if (isDeferred(entry)) owners.set(kind, entry.owner);
    else strategies.set(kind, entry as PickedStrategy);
  }
}

/**
 * A deferred kind's owner module calls this when it loads. The same strategy twice is accepted (a module evaluated
 * again), another one for a kind that has one throws: two lowerings for one kind would be the page's choice of the
 * last to load.
 */
export function registerLowering<K extends DeferredKind>(kind: K, strategy: LoweringStrategy<K>): void {
  const registered = strategies.get(kind);
  if (registered !== undefined && registered !== (strategy as PickedStrategy)) {
    throw new Error(`The node kind '${kind}' already has a lowering, and a second one was registered for it.`);
  }
  strategies.set(kind, strategy as PickedStrategy);
}

/**
 * The strategy of a kind, or undefined for a string that is none the vocabulary declares. A deferred kind whose owner
 * has not loaded throws, naming the kind and the module that registers it: nothing is drawn in its place.
 */
export function strategyOf(kind: string): PickedStrategy | undefined {
  const strategy = strategies.get(kind);
  if (strategy !== undefined) return strategy;
  const owner = owners.get(kind);
  if (owner !== undefined) {
    throw new Error(`The node kind '${kind}' was lowered before its lowering loaded: ${owner} registers it, and no module this page loaded has imported it.`);
  }
  return undefined;
}
