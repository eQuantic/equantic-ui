/**
 * The table: every node kind the vocabulary declares has an entry, or `tsc` fails naming it. An entry is the kind's
 * strategy, which calls the function of the family that lowers it.
 */

import type { NodeKind } from '../node-kinds.generated';
import { componentStrategy, inheritedStrategy } from './tree';
import { adaptiveStrategy, anchoredStrategy, boxStrategy, flexStrategy, flexibleStrategy, gridStrategy, layoutIdStrategy, pinnedStrategy, positionedStrategy, safeAreaStrategy, scrollViewStrategy, spacerStrategy, stackStrategy } from './containers';
import { adjustableStrategy, contextTargetStrategy, dragDismissStrategy, draggableStrategy, dropTargetStrategy, groupStrategy, hoverableStrategy, inFlowStrategy, inViewStrategy, linkStrategy, liveRegionStrategy, loopMotionStrategy, navigableStrategy, opacityMaskStrategy, presenceStrategy, pressableStrategy, progressStrategy, shortcutStrategy, simulatedStrategy, controlStrategy } from './interaction';
import { textEntryStrategy, textStrategy } from './text';
import { drawingStrategy, iconStrategy, imageStrategy, spinnerStrategy, vectorStrategy } from './graphics';
import { borderCutoutStrategy, descriptionPartStrategy, excludeSemanticsStrategy, labelPartStrategy, mergeSemanticsStrategy, semanticsStrategy } from './semantics';
import { deferredTo, installStrategies, type TableEntry } from './registry';

/**
 * Every kind the vocabulary declares, or `tsc` fails naming the one with no entry: the browser's half of "one door per
 * node", which was the `assertNever` of a switch (docs/VOCABULARY-DISPATCH-PLAN.md). The C# realizers get the same
 * guarantee from a visitor, which the client cannot have because class names do not survive bundling.
 *
 * An entry is the kind's strategy, or `deferredTo(owner)` for a kind only some pages show: its lowering is a module
 * of its own that the node's class module (the owner) imports and that registers it when it loads, so this file
 * imports none of them and a page that builds no such node never loads its lowering (`lowering-strategies.spec.ts`
 * holds that, and that each owner registers its kind).
 */
export const STRATEGIES = {
  box: boxStrategy,
  row: flexStrategy,
  column: flexStrategy,
  text: textStrategy,
  textEntry: textEntryStrategy,
  overlay: deferredTo('shared/overlay-nodes'),
  pressable: pressableStrategy,
  flexible: flexibleStrategy,
  spacer: spacerStrategy,
  sheetSurface: deferredTo('shared/sheet-surface-node'),
  scrollView: scrollViewStrategy,
  tableViewport: deferredTo('shared/table-nodes'),
  tableViewCell: deferredTo('shared/table-nodes'),
  loopMotion: loopMotionStrategy,
  measured: deferredTo('shared/measured-node'),
  presence: presenceStrategy,
  dragDismiss: dragDismissStrategy,
  draggable: draggableStrategy,
  link: linkStrategy,
  cameraPreview: deferredTo('shared/camera-preview-node'),
  webFrame: deferredTo('shared/web-frame-node'),
  codeSurface: deferredTo('shared/code-surface-node'),
  image: imageStrategy,
  icon: iconStrategy,
  vector: vectorStrategy,
  canvas: deferredTo('shared/canvas-node'),
  layoutBuilder: deferredTo('shared/layout-builder-node'),
  animatedBuilder: deferredTo('shared/animated-builder-node'),
  hero: deferredTo('shared/hero-node'),
  heroPicture: deferredTo('shared/hero-node'),
  customMultiChildLayout: deferredTo('shared/custom-layout-nodes'),
  customSingleChildLayout: deferredTo('shared/custom-layout-nodes'),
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
  control: controlStrategy,
  mergeSemantics: mergeSemanticsStrategy,
  excludeSemantics: excludeSemanticsStrategy,
  labelPart: labelPartStrategy,
  borderCutout: borderCutoutStrategy,
  descriptionPart: descriptionPartStrategy,
  semantics: semanticsStrategy,
  navigable: navigableStrategy,
  hoverable: hoverableStrategy,
  dropTarget: dropTargetStrategy,
  contextTarget: contextTargetStrategy,
  listener: deferredTo('shared/listener-node'),
  rawGestureDetector: deferredTo('shared/raw-gesture-detector-node'),
  focus: deferredTo('shared/focus-nodes'),
  focusScope: deferredTo('shared/focus-nodes'),
  sortable: deferredTo('shared/sortable-nodes'),
  sortableItem: deferredTo('shared/sortable-nodes'),
  dropZone: deferredTo('shared/zone-nodes'),
  dragItem: deferredTo('shared/zone-nodes'),
  simulated: simulatedStrategy,
  opacityMask: opacityMaskStrategy,
  inFlow: inFlowStrategy,
  inherited: inheritedStrategy,
  inView: inViewStrategy,
  positioned: positionedStrategy,
  component: componentStrategy,
} satisfies { [K in NodeKind]: TableEntry<K> };

installStrategies(STRATEGIES);
