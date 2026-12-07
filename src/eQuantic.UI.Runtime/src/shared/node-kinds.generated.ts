/**
 * GENERATED — do not edit. Every wire kind the C# vocabulary declares
 * (eQuantic.UI.Primitives, VisualNode.NodeKind), plus the abstract families' kinds.
 * Regenerate: EQ_UPDATE_NODE_KINDS_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (NodeKindTsGeneratorTests pins this file byte-for-byte against the generator).
 *
 * This union is what makes the browser's dispatch exhaustive: `lowerNodeKind`
 * ends in assertNever, so a kind added here with no case is a build error.
 */

export type NodeKind =
  'adaptive' | 'adjustable' | 'anchored' | 'box' | 'cameraPreview' | 'canvas' | 'codeSurface'
  | 'column' | 'contextTarget' | 'customMultiChildLayout' | 'customSingleChildLayout'
  | 'descriptionPart' | 'dragDismiss' | 'dragItem' | 'draggable' | 'drawing' | 'dropTarget'
  | 'dropZone' | 'excludeSemantics' | 'flexible' | 'focus' | 'focusScope' | 'grid' | 'group'
  | 'hoverable' | 'icon' | 'image' | 'inFlow' | 'inView' | 'labelPart' | 'layoutBuilder'
  | 'layoutId' | 'link' | 'listener' | 'liveRegion' | 'loopMotion' | 'mergeSemantics' | 'navigable'
  | 'opacityMask' | 'overlay' | 'pinned' | 'positioned' | 'presence' | 'pressable' | 'progress'
  | 'rawGestureDetector' | 'row' | 'safeArea' | 'scrollView' | 'sheetSurface' | 'shortcut'
  | 'simulated' | 'sortable' | 'sortableItem' | 'spacer' | 'spinner' | 'stack' | 'tableViewCell'
  | 'tableViewport' | 'text' | 'textEntry' | 'vector' | 'webFrame' | 'component' | 'inherited';
