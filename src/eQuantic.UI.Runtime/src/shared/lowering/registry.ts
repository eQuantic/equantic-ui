/**
 * What a node kind's lowering is, and where the walk finds it: the types the table and the walk share, and the
 * lookup that table fills. A leaf: it imports types only, so the walk and every family can import it without a cycle.
 */

import type { HtmlNode } from '../../core/types';
import type { ElementFrame } from '../element-frame';
import type { PartsMark } from '../naming-parts';
import type { AdaptiveNodeValue, AdjustableNode, AnchoredNode, BoxNode, CameraPreviewNode, CanvasNodeValue, CodeSurfaceNode, ColorTokenValue, ComponentNode, ContentStyleValue, ContextTargetNode, CustomMultiChildLayoutValue, CustomSingleChildLayoutValue, DescriptionPartNode, DragDismissNode, DragItemNode, DraggableNode, DrawingNode, DropTargetNode, DropZoneNode, ExcludeSemanticsNode, FlexNodeValue, FlexibleNode, GridNode, GroupNode, HoverableNode, IconNode, ImageNode, InFlowNode, InViewNode, InheritedNode, LabelPartNode, LayoutBuilderValue, LayoutIdValue, LinkNode, ListenerNode, LiveRegionNode, LoopMotionNode, MergeSemanticsNode, NavigableNode, OpacityMaskNode, OverlayNode, PinnedNode, PositionedNode, PresenceNode, PressableNode, ProgressNode, RawGestureDetectorNode, SafeAreaNode, ScrollViewNode, SemanticsNode, SheetSurfaceNode, ShortcutNode, SimulatedNode, SortableItemNode, SortableNode, SpacerNode, SpinnerNode, StackNode, TableViewCellNode, TableViewportNode, TextEntryNode, TextNode, VectorNode, WebFrameNode } from '../nodes';
import type { NodeKind } from '../node-kinds.generated';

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
export interface LoweringStrategy<K extends NodeKind> {
  lower: (node: NodeOfKind<K>, context: LoweringContext, horizontalAxis: boolean | null, path: string) => HtmlNode | null;
  settle?: (node: NodeOfKind<K>, lowered: HtmlNode, mark: PartsMark, path: string) => void;
}

/**
 * A strategy as the walk calls it, once the node's kind has picked it. The table above is what proves each one takes
 * the node of its own kind; the walk holds only a kind it read off the node, so it hands the node over as `never`.
 */
interface PickedStrategy {
  lower: (node: never, context: LoweringContext, horizontalAxis: boolean | null, path: string) => HtmlNode | null;
  settle?: (node: never, lowered: HtmlNode, mark: PartsMark, path: string) => void;
}

const strategies = new Map<string, PickedStrategy>();

/** Fills the lookup with the table `strategies.ts` declares: every kind the vocabulary declares, or `tsc` fails. */
export function installStrategies(table: { [K in NodeKind]: LoweringStrategy<K> }): void {
  for (const [kind, strategy] of Object.entries(table)) strategies.set(kind, strategy as PickedStrategy);
}

/** The strategy of a kind, or undefined for a string that is none the vocabulary declares. */
export function strategyOf(kind: string): PickedStrategy | undefined {
  return strategies.get(kind);
}
