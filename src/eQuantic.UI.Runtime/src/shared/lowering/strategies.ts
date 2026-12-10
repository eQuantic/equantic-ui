/**
 * The table: every node kind the vocabulary declares has an entry, or `tsc` fails naming it. An entry is the kind's
 * strategy, which calls the function of the family that lowers it.
 */

import type { VisualNodeValue } from '../nodes';
import type { NodeKind } from '../node-kinds.generated';
import { lowerCameraPreview, lowerCanvas, lowerCodeSurface, lowerCustomLayout, lowerDragItem, lowerDropZone, lowerInherited, lowerLayoutBuilder, lowerListener, lowerRawGestureDetector, lowerSheetSurface, lowerSortable, lowerSortableItem, lowerTableViewport, lowerWebFrame } from './families';
import { adaptiveStrategy, anchoredStrategy, boxStrategy, flexStrategy, flexibleStrategy, gridStrategy, layoutIdStrategy, overlayStrategy, pinnedStrategy, positionedStrategy, safeAreaStrategy, scrollViewStrategy, spacerStrategy, stackStrategy } from './containers';
import { adjustableStrategy, contextTargetStrategy, dragDismissStrategy, draggableStrategy, dropTargetStrategy, groupStrategy, hoverableStrategy, inFlowStrategy, inViewStrategy, linkStrategy, liveRegionStrategy, loopMotionStrategy, navigableStrategy, opacityMaskStrategy, presenceStrategy, pressableStrategy, progressStrategy, shortcutStrategy, simulatedStrategy } from './interaction';
import { textEntryStrategy, textStrategy } from './text';
import { drawingStrategy, iconStrategy, imageStrategy, spinnerStrategy, vectorStrategy } from './graphics';
import { descriptionPartStrategy, excludeSemanticsStrategy, labelPartStrategy, mergeSemanticsStrategy, semanticsStrategy } from './semantics';
import { installStrategies, type LoweringStrategy } from './registry';
import { frameOf, lowerNode } from './walk';

/**
 * Every kind the vocabulary declares, or `tsc` fails naming the one with no entry: the browser's half of "one door per
 * node", which was the `assertNever` of a switch (docs/VOCABULARY-DISPATCH-PLAN.md). The C# realizers get the same
 * guarantee from a visitor, which the client cannot have because class names do not survive bundling.
 */
const STRATEGIES = {
  box: boxStrategy,
  row: flexStrategy,
  column: flexStrategy,
  text: textStrategy,
  textEntry: textEntryStrategy,
  overlay: overlayStrategy,
  pressable: pressableStrategy,
  flexible: flexibleStrategy,
  spacer: spacerStrategy,
  sheetSurface: { lower: (node, context, horizontalAxis, path) => lowerSheetSurface(node, context, horizontalAxis, path) },
  scrollView: scrollViewStrategy,
  tableViewport: { lower: (node, context, _horizontalAxis, path) => lowerTableViewport(node, context, path) },
  // Outside a viewport a cell has nothing to be placed against: it is its child (C# twin).
  tableViewCell: { lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') },
  loopMotion: loopMotionStrategy,
  presence: presenceStrategy,
  dragDismiss: dragDismissStrategy,
  draggable: draggableStrategy,
  link: linkStrategy,
  cameraPreview: { lower: (node) => lowerCameraPreview(node) },
  webFrame: { lower: (node, context) => lowerWebFrame(node, context) },
  codeSurface: { lower: (node, context, _horizontalAxis, path) => lowerCodeSurface(node, context, path) },
  image: imageStrategy,
  icon: iconStrategy,
  vector: vectorStrategy,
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
  layoutId: layoutIdStrategy,
  drawing: drawingStrategy,
  spinner: spinnerStrategy,
  stack: stackStrategy,
  grid: gridStrategy,
  adaptive: adaptiveStrategy,
  shortcut: shortcutStrategy,
  pinned: pinnedStrategy,
  safeArea: safeAreaStrategy,
  anchored: anchoredStrategy,
  adjustable: adjustableStrategy,
  progress: progressStrategy,
  liveRegion: liveRegionStrategy,
  group: groupStrategy,
  mergeSemantics: mergeSemanticsStrategy,
  excludeSemantics: excludeSemanticsStrategy,
  labelPart: labelPartStrategy,
  descriptionPart: descriptionPartStrategy,
  semantics: semanticsStrategy,
  navigable: navigableStrategy,
  hoverable: hoverableStrategy,
  dropTarget: dropTargetStrategy,
  contextTarget: contextTargetStrategy,
  listener: { lower: (node, context, _horizontalAxis, path) => lowerListener(node, context, path) },
  rawGestureDetector: { lower: (node, context, _horizontalAxis, path) => lowerRawGestureDetector(node, context, path) },
  sortable: { lower: (node, context, horizontalAxis, path) => lowerSortable(node, context, horizontalAxis, path) },
  sortableItem: { lower: (node, context, horizontalAxis, path) => lowerSortableItem(node, context, horizontalAxis, path) },
  dropZone: { lower: (node, context, horizontalAxis, path) => lowerDropZone(node, context, horizontalAxis, path) },
  dragItem: { lower: (node, context, horizontalAxis, path) => lowerDragItem(node, context, horizontalAxis, path) },
  simulated: simulatedStrategy,
  opacityMask: opacityMaskStrategy,
  inFlow: inFlowStrategy,
  // An inherited component holds a value for its subtree and draws nothing of its own: every pass
  // draws its child as if it were not there (the C# `WebLoweringVisitor`). Who depends on its value
  // is the element engine's to track, which drives the browser from E3b.
  inherited: { lower: (node, context, horizontalAxis, path) => lowerInherited(node, context, horizontalAxis, path) },
  inView: inViewStrategy,
  positioned: positionedStrategy,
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

installStrategies(STRATEGIES);
