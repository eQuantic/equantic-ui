/**
 * Internal aggregator of every symbol eqc-transpiled modules import from "@equantic/runtime".
 * The transpiled shared-library components built with this runtime, as modules of its set
 * (shared/components/*.ts), import from HERE instead of "@equantic/runtime" — importing the package
 * name from inside its own build would be a self-referential cycle. App-emitted modules keep the package import; the
 * library's twins are the same pinned bytes with only the import source rewritten (see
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
  Control,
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
  Presence,
  DragDismiss,
  Link,
  Spinner,
  Anchored,
  Grid,
  GridTrack,
  StyleDiff,
  ShadowSpec,
  Border,
  BorderSide,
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
// No node class whose lowering is `deferredTo` its owner module is exported from here: the module of the node's class owns the
// lowering, and a page that builds no such node never loads either (#2196). Its twins import the class from its file, and a
// page's module from the runtime's set, where the manifest names the entry the class is in.
export { DynamicElement } from '../core/dynamic-element';
export { Navigator } from '../router/navigator';
export { DevelopmentNotices } from './development-notices';
export {
  Color,
  ColorToken,
  SizeValue,
  EdgeInsets,
  // A distance as the theme's scale states it, and the scale (C# `Space`, `SpaceScale`): the twin's class, which the
  // generated design system's constants of the same name (design-system.generated.ts) do not shadow here.
  Space,
  SpaceScale,
  LayoutMetrics,
  ResolvedInsets,
  CornerRadii,
  FluidSize,
  FontFamily,
  FontFile,
  ThemeValues,
  TypeScale,
  TypeScaling,
  TypeStop,
  TypeStyle,
  VariantColors,
} from './value-types';
export { ComponentContext } from './photon-context';
export { ContentStyle } from './content-style';

export { DataPalette, DivergingScale, StatusScale } from './data-palette';
export { ReferenceTones } from './reference-tones';
export { SheetTheme } from './sheet-theme';
export {
  SizeLadder,
  DensityLadder,
  ControlsTheme,
  ButtonTheme,
  ColorRoleExtensions,
  PartDiff,
  PartStyle,
  ThemeBrush,
  ThemeColor,
  ThemeShadow,
  ThemeBorder,
  ThemeBorderSide,
  VariantStyles,
  SizeStyles,
  IconButtonStyles,
  ChipStyles,
  AppThemeExtensions,
  IconButtonTheme,
  InputTheme,
  SelectionControlsTheme,
  CheckboxParts,
  CheckboxTheme,
  RadioParts,
  RadioTheme,
  SwitchParts,
  SwitchTheme,
  SliderTheme,
  StepperParts,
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
// Same promise, same failure shape: a page writing BoxStyle.Transform or one of these values names
// it, and eqc routes every Primitives name here.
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
  Brush,
  Gradient,
  GradientLine,
  GradientStop,
  LayeredBrush,
  SolidBrush,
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
// interface's name, and an embedded twin imports from this aggregator, not from index (found in review,
// #418). export-parity.spec.ts holds every one of them here.
export { IAppTheme, ICodeCompletionProvider, ICodeLanguage, ICodeSignatureProvider } from './interface-defaults';

// The shared component LIBRARY is not here (#2196). Its twins are the modules of the runtime's set, each imported from its
// file by a twin that needs it and by a page from the entry of the manifest that names it; a hand-written module of the core
// imports the few it reaches from their files. A roster here, hand-kept, had fallen thirteen components behind, and a barrel
// generated from the directory carried every one of them into every page.
//
// What is re-exported below is the one exception, and the library's own generated file names it (`aggregated` in
// modules.generated.json, held by runtime-set.spec.ts): the classes that extend `Element`, which `Element` itself reads. A
// base and its derived classes import each other, and a base that took them from their files would be evaluated after them,
// meeting `extends` on a base that is not defined yet. The base takes them from here instead, a binding it reads only when
// it runs.
//
// The element engine the lowering builds through is imported from its files, in the order the cycle needs (the owner of the
// elements, then what it builds), and handed to the lowering once those modules have loaded: element-engine.ts says why the
// lowering cannot import it.
import { BuildOwner } from './components/BuildOwner';
import { ComponentElement } from './components/ComponentElement';
import { ElementIds } from './components/ElementIds';
import { NodeElement } from './components/NodeElement';
import { registerElementEngine } from './element-engine';
export { ComponentElement, NodeElement };
export { InheritedElement } from './components/InheritedElement';
// The focus nodes are the same case (#1897): `FocusNode` asks whether a node is a scope, so it reads `FocusScopeNode`, which
// extends it, from here.
export { FocusScopeNode } from './components/FocusScopeNode';
registerElementEngine({ BuildOwner, ComponentElement, ElementIds, NodeElement });
// The refusal a Server Action's validation answers with (#1984), built as the vocabulary's twin: the
// bridge sits in core, under the twins, so they are handed to it here, once loaded.
import { FieldError } from './components/FieldError';
import { ServerValidationException } from './components/ServerValidationException';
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

// The bases an app's custom layout delegate extends (#1556).
export { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';
