/**
 * GENERATED — do not edit. Every wire kind the C# vocabulary declares
 * (eQuantic.UI.Primitives, VisualNode.NodeKind), plus the abstract families' kinds.
 * Regenerate: EQ_UPDATE_NODE_KINDS_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (NodeKindTsGeneratorTests pins this file byte-for-byte against the generator).
 *
 * This union is what makes the browser's dispatch exhaustive: the lowering table is typed
 * over it, so a kind added here with no strategy or owner is a build error. The list is what a
 * test can walk, because the union is erased at run time; the union is derived from it, so the
 * two cannot disagree.
 */

export const NODE_KINDS = [
  'adaptive', 'adjustable', 'anchored', 'animatedBuilder', 'borderCutout', 'box', 'cameraPreview',
  'canvas', 'codeSurface', 'column', 'contextTarget', 'control', 'customMultiChildLayout',
  'customSingleChildLayout', 'descriptionPart', 'dragDismiss', 'dragItem', 'draggable', 'drawing',
  'dropTarget', 'dropZone', 'excludeSemantics', 'flexible', 'focus', 'focusScope', 'grid', 'group',
  'hero', 'heroPicture', 'hoverable', 'icon', 'image', 'inFlow', 'inView', 'labelPart',
  'layoutBuilder', 'layoutId', 'link', 'listener', 'liveRegion', 'loopMotion', 'measured',
  'mergeSemantics', 'navigable', 'opacityMask', 'overlay', 'pinned', 'positioned', 'presence',
  'pressable', 'progress', 'rawGestureDetector', 'row', 'safeArea', 'scrollView', 'semantics',
  'sheetSurface', 'shortcut', 'simulated', 'sortable', 'sortableItem', 'spacer', 'spinner', 'stack',
  'tableViewCell', 'tableViewport', 'text', 'textEntry', 'vector', 'webFrame', 'component',
  'inherited',
] as const;

export type NodeKind = (typeof NODE_KINDS)[number];
