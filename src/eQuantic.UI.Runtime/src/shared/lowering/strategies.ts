/**
 * The table: every node kind the vocabulary declares has an entry, or `tsc` fails naming it. An entry is the kind's
 * strategy, which calls the function of the family that lowers it.
 */

import { boundaryLowered, containerLowered, controlLowered, otherLowered } from '../naming-parts';
import type { PressableNode, VisualNodeValue } from '../nodes';
import type { NodeKind } from '../node-kinds.generated';
import { lowerAdaptive, lowerAnchored, lowerBox, lowerCameraPreview, lowerCanvas, lowerCodeSurface, lowerCustomLayout, lowerDragItem, lowerDropZone, lowerFlex, lowerFlexible, lowerGrid, lowerInherited, lowerLayoutBuilder, lowerListener, lowerOverlay, lowerPinned, lowerRawGestureDetector, lowerSafeArea, lowerScrollView, lowerSheetSurface, lowerSortable, lowerSortableItem, lowerSpacer, lowerStack, lowerTableViewport, lowerWebFrame, placeChild } from './families';
import { adjustableStrategy, contextTargetStrategy, dragDismissStrategy, draggableStrategy, dropTargetStrategy, groupStrategy, hoverableStrategy, inFlowStrategy, inViewStrategy, linkStrategy, liveRegionStrategy, loopMotionStrategy, navigableStrategy, opacityMaskStrategy, presenceStrategy, pressableStrategy, progressStrategy, shortcutStrategy, simulatedStrategy } from './interaction';
import { textEntryStrategy, textStrategy } from './text';
import { drawingStrategy, iconStrategy, imageStrategy, spinnerStrategy, vectorStrategy } from './graphics';
import { descriptionPartStrategy, excludeSemanticsStrategy, labelPartStrategy, mergeSemanticsStrategy, semanticsStrategy } from './semantics';
import { installStrategies, type LoweringStrategy } from './registry';
import { comboboxOf } from './styles';
import { frameOf, lowerNode, walkState } from './walk';

const flexStrategy: LoweringStrategy<'row' | 'column'> = {
  lower: (node, context, _horizontalAxis, path) => lowerFlex(node, context, path),
};

/**
 * Every kind the vocabulary declares, or `tsc` fails naming the one with no entry: the browser's half of "one door per
 * node", which was the `assertNever` of a switch (docs/VOCABULARY-DISPATCH-PLAN.md). The C# realizers get the same
 * guarantee from a visitor, which the client cannot have because class names do not survive bundling.
 */
const STRATEGIES = {
  box: { lower: (node, context, _horizontalAxis, path) => lowerBox(node, context, path) },
  row: flexStrategy,
  column: flexStrategy,
  text: textStrategy,
  textEntry: textEntryStrategy,
  overlay: {
    lower: (node, context, _horizontalAxis, path) => lowerOverlay(node, context, path),
    settle: (node, lowered, mark) => {
      if (node.modal !== false && node.open !== false) containerLowered(mark, lowered);
      else boundaryLowered(mark);
    },
  },
  pressable: pressableStrategy,
  flexible: { lower: (node, context, horizontalAxis, path) => lowerFlexible(node, context, horizontalAxis, path) },
  spacer: { lower: (node, _context, horizontalAxis) => lowerSpacer(node, horizontalAxis) },
  sheetSurface: { lower: (node, context, horizontalAxis, path) => lowerSheetSurface(node, context, horizontalAxis, path) },
  scrollView: { lower: (node, context, horizontalAxis, path) => lowerScrollView(node, context, horizontalAxis, path) },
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
  // Outside a custom layout an id says nothing, and the node is its child's.
  layoutId: { lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') },
  drawing: drawingStrategy,
  spinner: spinnerStrategy,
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
  shortcut: shortcutStrategy,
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

installStrategies(STRATEGIES);
