/**
 * Internal aggregator of every symbol eqc-transpiled modules import from "@equantic/runtime".
 * The transpiled shared-library components EMBEDDED in this runtime (shared/components/*.ts) import
 * from HERE instead of "@equantic/runtime" — importing the package name from inside its own bundle
 * would be a self-referential cycle. App-emitted modules keep the package import; the embedded
 * copies are the same pinned bytes with only the import source rewritten (see
 * SharedComponentTranspilationTests).
 *
 * The package's entry (index.ts) is `export *` of this module and lists only what a page's own code
 * reaches beyond it: a name is added to the list HERE, once, and reaches both doors.
 */

// Every vocabulary enum as its string union — what a transpiled component's own enum property is
// declared with (see enums.generated.ts).
export type * from './enums.generated';

export { $eq } from '../eq';
export type { ICanvasPainter } from './nodes';
export { Component, HtmlElement } from '../core/types';
// The C# `UiComponent` base as it surfaces in transpiled signatures (AdoptConfig, composition): the
// component that IS a node, between the web `Component` and the two kinds, as in C#.
export { UiComponent } from '../core/component';
export type { RenderContext as BuildContext } from '../core/types';
export { StatelessComponent, StatefulComponent } from '../core/component';
export {
  VisualNode,
  Box,
  BoxStyle,
  Row,
  Column,
  Text,
  Pressable,
  TableSpans,
  Hoverable,
  DropTarget,
  ContextTarget,
  Flexible,
  Spacer,
  Stack,
  Positioned,
  Icon,
  IconGlyph,
  Adjustable,
  Progress,
  LiveRegion,
  Group,
  MergeSemantics,
  ExcludeSemantics,
  Semantics,
  LabelPart,
  DescriptionPart,
  RangeValue,
  Navigable,
  Image,
  ScrollView,
  LoopMotion,
  OpacityMask,
  LinearGradient,
  TextEntry,
  Overlay,
  Presence,
  DragDismiss,
  Link,
  Spinner,
  Anchored,
  Grid,
  GridTrack,
  StyleDiff,
  ShadowSpec,
  TextRun,
  TransitionSpec,
  StyleChannels,
  Shortcut,
  KeyChord,
  KeyModifiers,
  PointerButtons,
  CuratedIcons,
  Draggable,
  SafeArea,
  Pinned,
  AdaptiveNode,
  LayoutId,
  Vector,
  CanvasPointer,
  Drawing,
  VectorDrawing,
  VectorGradient,
  VectorPaint,
  VectorShape,
  VectorStop,
} from './vocabulary';
export { CameraPreview } from './camera-preview-node';
export { Canvas } from './canvas-node';
// The code surface's node class is not here: its module owns the surface's lowering, and a page that builds no code
// editor never loads either (#2196). Its twins import it from its file, and a page's module from the set's entry of it.
export { CustomMultiChildLayout, CustomSingleChildLayout } from './custom-layout-nodes';
export { LayoutBuilder } from './layout-builder-node';
export { Listener } from './listener-node';
export { RawGestureDetector } from './raw-gesture-detector-node';
export { SheetSurface } from './sheet-surface-node';
export { Sortable, SortableItem } from './sortable-nodes';
export { TableViewport, TableViewCell } from './table-nodes';
export { WebFrame } from './web-frame-node';
export { DropZone, DragItem } from './zone-nodes';
export { DynamicElement } from '../core/dynamic-element';
export { Navigator } from '../router/navigator';
export { DevelopmentNotices } from './development-notices';
export {
  Color,
  ColorToken,
  SizeValue,
  EdgeInsets,
  CornerRadii,
  FluidSize,
  FontFamily,
  FontFile,
  TypeStyle,
  VariantColors,
} from './value-types';
export { ComponentContext } from './photon-context';
export { ContentStyle } from './content-style';

export { DataPalette, DivergingScale, StatusScale } from './data-palette';
export { SheetTheme } from './sheet-theme';
export {
  SizeLadder,
  DensityLadder,
  ControlsTheme,
  ButtonTheme,
  AppThemeExtensions,
  DensityPair,
  IconButtonTheme,
  InputTheme,
  SelectionControlsTheme,
  SegmentedTheme,
  ChipTheme,
  ModalTheme,
  MenuTheme,
  NoticeTheme,
  ProgressTheme,
  CardTheme,
  NavigationTheme,
  ListTheme,
  TableTheme,
  BadgeTheme,
  CalendarTheme,
  MarkdownTheme,
  SortableTheme,
} from './theme-slots';
// Primitives types route to @equantic/runtime implicitly, so a page reading its route needs this
// name to resolve here or it dies at hydration on an unresolvable import.
export { RouteValues } from './route-values';
// Same promise, same failure shape: a page writing BoxStyle.Transform / .Pattern / .Glow names
// these, and eqc routes every Primitives name here.
export {
  BoxConstraints,
  ContextRequest,
  PointerEvent,
  FaceName,
  // A page hearing a frame, or posting to one, names these (#2078).
  FrameMessage,
  FramePost,
  Point,
  Rect,
  ScrollRequest,
  Size,
  SortAnnouncements,
  SortDrop,
  TableOffset,
  TableRange,
  TableScrollRequest,
  TextEdit,
  TextEditingValue,
  TextReading,
  Transform2D,
  TreePlace,
  ZoneAnnouncements,
  ZoneDrop,
} from './value-types';
// A page placing a WebFrame names this to say WHICH form its content is; same implicit promise.
export { WebContent } from './value-types';
export {
  ArtworkPattern,
  Directionality,
  DrawingPattern,
  GlobalKey,
  GridPattern,
  ImagePattern,
  InFlow,
  InheritedComponent,
  InView,
  LinearOpacityGradient,
  OpacityGradient,
  OpacityStop,
  Pattern,
  RadialExtent,
  RadialGradient,
  RadialOpacityGradient,
  Simulated,
  Theme,
  TileLength,
} from './vocabulary';
export { VisualNodeExtensions } from './visual-node-extensions';
// The Primitives VALUE types a page can name — same implicit promise, see primitive-values.ts.
export {
  FileFilter,
  GeoLocation,
  ImageData,
  MotionReading,
  MotionSpec,
  MotionVector,
  NetworkState,
  PasskeyResult,
  ServerConnection,
  ServerTopic,
  ServerTopicRefusal,
  SpringSpec,
  UploadedFile,
  UploadPolicy,
  WindowSizeClasses,
} from './primitive-values';
// A file a person chose, which a page names in the handler a picker or a drop area calls.
export { PickedFile } from './picked-file';
// A file on its way to the server, which a page names when it holds one to show its progress.
export { Upload } from './upload';
export {
  Space,
  Radius,
  IconSize,
  Touch,
  Motion,
  Curve,
  Sizing,
  photonTheme,
  PhotonTheme,
} from './design-system.generated';
export { VisualNodeComponent } from './visual-node-component';

// The shared component LIBRARY itself — embeds that compose other embeds (List → ListItem/Divider,
// EmptyState → Button) resolve those names through this aggregator too. The module cycle
// (components/X → runtime-exports → components/X) is benign: ESM live bindings only dereference at
// build()/render() time, never during module evaluation.
// The roster is the GENERATED barrel, never a hand-kept list: a list fell thirteen components
// behind, and each of them transpiled, embedded, and then failed to import.
// The .NET-compat value types a twin can NAME in an annotation (`selected: DateOnly | null`).
// The values are built through `$eq.time.*`, but the TYPE has to resolve or the generated module
// does not compile — and a page that does not compile is a page that does not render.
export { DateTime, DateOnly, TimeOnly, TimeSpan, DateTimeOffset } from '../utils/datetime';
export { Decimal } from '../utils/decimal';
// A culture's `NumberFormatInfo` is its data under .NET's names, which a transpiled method names as a type (#1765).
export type { NumberFormatData as NumberFormatInfo } from '../utils/culture';
// The cancellation pair, built through `$eq.cancellation` and NAMED by a twin's annotations.
export {
  CancellationToken,
  CancellationTokenRegistration,
  CancellationTokenSource,
} from '../utils/cancellation';
// The builder, built through `$eq.text.stringBuilder` and NAMED by a field or a parameter that holds one.
export { StringBuilder } from '../utils/string-builder';
export { CalendarNames } from './calendar-names';
export { CultureCalendar } from './culture-calendar';
// The vocabulary's interface defaults (#414): a twin that relies on one delegates to it by the
// interface's name, and an embedded twin imports from this barrel, not from index (found in review,
// #418). export-parity.spec.ts holds every one of them here.
export { IAppTheme, ICodeCompletionProvider, ICodeLanguage, ICodeSignatureProvider } from './interface-defaults';
export * from './components';
// The element engine the lowering builds through, handed to it once every module above has loaded:
// element-engine.ts says why the lowering cannot import it.
import { BuildOwner, ComponentElement, ElementIds, NodeElement } from './components';
import { registerElementEngine } from './element-engine';
registerElementEngine({ BuildOwner, ComponentElement, ElementIds, NodeElement });
// The refusal a Server Action's validation answers with (#1984), built as the vocabulary's twin: the
// bridge sits in core, under the twins, so they are handed to it here, once loaded.
import { FieldError, ServerValidationException } from './components';
import { registerValidationRefusal } from '../core/server-actions';
registerValidationRefusal(
  (title, errors) => new ServerValidationException(title, errors.map(([path, message]) => new FieldError(path, message))),
);

// ---- Device capabilities ---------------------------------------------------------------------
// A capability is a service on both sides: C# takes it through a constructor, and here it is
// registered under the interface's own name so a transpiled page resolves the same thing.
export { WebPhotoLibrary } from './devices/photo-library';
export { registerDeviceCapabilities } from './devices/register';
// The process's dispatcher, null where there is one thread: a twin that asks for it runs at once.
export { UiDispatcher } from './devices/ui-dispatcher';
// The twin of the C# relay every target reports its lifecycle through (#1566).
export { AppLifecycleRelay } from './devices/app-lifecycle';
export type { PickedImage } from './devices/photo-library';

// The bases an app's custom layout delegate extends (#1556).
export { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';
