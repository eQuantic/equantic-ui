/**
 * eQuantic.UI Runtime - Main Entry Point
 */

// Core
export { Component, HtmlElement } from './core/types';
export { DynamicElement } from './core/dynamic-element';
export type { IComponent, HtmlNode, RenderContext, EventHandler } from './core/types';
export type { ICanvasPainter } from './shared/nodes';
// The C# `BuildContext` mirror — transpiled components declare `build(context: BuildContext)`, so the
// name must resolve here exactly as it does in shared/runtime-exports.
export type { RenderContext as BuildContext } from './core/types';
export { CalendarNames } from './shared/calendar-names';
export { CultureCalendar } from './shared/culture-calendar';

export { StatelessComponent, StatefulComponent } from './core/component';
// The C# `eQuantic.UI.Primitives.UiComponent` base surfaces in transpiled signatures (e.g. the
// reconciler's `AdoptConfig(UiComponent next)`): the component that IS a node, as in C#, between
// the web `Component` (which `HtmlElement` extends) and the stateless and stateful kinds.
export { UiComponent } from './core/component';
export {
  ServiceProvider,
  ServiceCollectionBuilder,
  getRootServiceProvider,
  configureServices,
  resetServiceProvider,
} from './core/service-provider';
export type { ServiceKey } from './core/service-provider';
export { ServiceLifetime } from './core/service-provider';
export { HtmlStyle } from './core/html-style';

// Server Actions
export {
  ServerActionsClient,
  getServerActionsClient,
  configureServerActions,
  resetServerActionsClient,
} from './core/server-actions';
export type { ServerActionResponse } from './core/server-actions';

// Utils
export { format, stringFormat } from './utils/format';
export { round } from './utils/dotnet-math';
export { Decimal, dec } from './utils/decimal';
export {
  CancellationToken,
  CancellationTokenRegistration,
  CancellationTokenSource,
} from './utils/cancellation';
export { long } from './utils/long';
export {
  DateTime,
  dateTime,
  TimeSpan,
  timeSpan,
  DateOnly,
  dateOnly,
  TimeOnly,
  timeOnly,
  DateTimeOffset,
  dateTimeOffset,
} from './utils/datetime';
export { StringBuilder, stringBuilder } from './utils/string-builder';
export {
  Queue,
  queue,
  // The VOCABULARY Stack (spec A3) owns the bare name — the data structure stays reachable as
  // CollectionStack and through $eq.collections (the form emitted code actually uses).
  Stack as CollectionStack,
  stack,
  LinkedList,
  LinkedListNode,
  linkedList,
  linkedListNode,
} from './utils/collections';
export { Dictionary, dictionary, type Pair } from './utils/dictionary';
export { HashSet, hashSet } from './utils/hash-set';
export {
  SortedSet,
  sortedSet,
  SortedMap,
  sortedDictionary,
  sortedList,
  defaultCompare,
} from './utils/sorted';
export { liftArith, liftCmp } from './utils/nullable';
export { equals } from './utils/equals';
export { $eq } from './eq';
export {
  installCulture,
  activeCulture,
  activeTextDirection,
  setCulture,
  setCultureInvalidator,
  setCultureCatalogLoader,
} from './utils/culture';

// Every vocabulary enum, NAMED: a transpiled component declares its own enum property with the
// union rather than a bare string, which is what lets it forward that property into a vocabulary
// slot. Generated from the C# enums — see enums.generated.ts.
export type * from './shared/enums.generated';

// Shared abstract vocabulary (write-once components) — client-side lowering to HtmlNode.
export { lowerVisualNode, tokenValue } from './shared/lowering';
export type { LoweringContext } from './shared/lowering';
export type {
  VisualNodeValue,
  BoxNode,
  FlexNodeValue,
  TextNode,
  PressableNode,
  FlexibleNode,
  SpacerNode,
  ComponentNode,
  ColorTokenValue,
  ColorValue,
  CurveValue,
} from './shared/nodes';
// Vocabulary classes — what eqc-transpiled shared components instantiate (imports from
// "@equantic/runtime" routed by the compiler's runtime-provided-type discovery).
export {
  VisualNode,
  Box,
  BoxStyle,
  Row,
  Column,
  Grid,
  GridTrack,
  AdaptiveNode,
  LayoutId,
  Anchored,
  StyleDiff,
  ShadowSpec,
  TextRun,
  TransitionSpec,
  StyleChannels,
  Shortcut,
  KeyChord,
  KeyModifiers,
  PointerButtons,
  Pinned,
  Text,
  Pressable,
  TableSpans,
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
  Hoverable,
  DropTarget,
  ContextTarget,
  Flexible,
  Spacer,
  Stack,
  Positioned,
  Icon,
  Vector,
  CanvasPointer,
  Drawing,
  VectorDrawing,
  VectorGradient,
  VectorPaint,
  VectorShape,
  VectorStop,
  IconGlyph,
  Image,
  ScrollView,
  LoopMotion,
  OpacityMask,
  GlobalKey,
  GridPattern,
  Pattern,
  ArtworkPattern,
  DrawingPattern,
  ImagePattern,
  TileLength,
  OpacityGradient,
  LinearOpacityGradient,
  RadialOpacityGradient,
  OpacityStop,
  RadialExtent,
  LinearGradient,
  RadialGradient,
  InFlow,
  InheritedComponent,
  Theme,
  Directionality,
  InView,
  Simulated,
  TextEntry,
  Overlay,
  Presence,
  DragDismiss,
  Link,
  Spinner,
  CuratedIcons,
  Draggable,
  SafeArea,
} from './shared/vocabulary';
export { CameraPreview } from './shared/camera-preview-node';
export { Canvas } from './shared/canvas-node';
export { CodeSurface } from './shared/code-surface-node';
export { CustomMultiChildLayout, CustomSingleChildLayout } from './shared/custom-layout-nodes';
export { LayoutBuilder } from './shared/layout-builder-node';
export { Listener } from './shared/listener-node';
export { RawGestureDetector } from './shared/raw-gesture-detector-node';
export { SheetSurface } from './shared/sheet-surface-node';
export { Sortable, SortableItem } from './shared/sortable-nodes';
export { TableViewport, TableViewCell } from './shared/table-nodes';
export { WebFrame } from './shared/web-frame-node';
export { DropZone, DragItem } from './shared/zone-nodes';
export { VisualNodeExtensions } from './shared/visual-node-extensions';
export {
  Color,
  ColorToken,
  SizeValue,
  EdgeInsets,
  BoxConstraints,
  ContextRequest,
  PointerEvent,
  CornerRadii,
  FaceName,
  FluidSize,
  FontFamily,
  FontFile,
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
  TypeStyle,
  VariantColors,
  WebContent,
  ZoneAnnouncements,
  ZoneDrop,
} from './shared/value-types';
export type { AppTheme } from './shared/value-types';
export { ContentStyle } from './shared/content-style';

export {
  ComponentContext,
  setPhotonTheme,
  getPhotonTheme,
  setPhotonDensity,
  pointerDensity,
  rememberDensity,
  densityForHydration,
  settleDensity,
  getPhotonDensity,
  detectPhotonDensity,
  photonComponentContext,
  ambientLoweringContext,
} from './shared/photon-context';
export { DataPalette, DivergingScale, StatusScale } from './shared/data-palette';
export { SheetTheme } from './shared/sheet-theme';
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
} from './shared/theme-slots';
// The vocabulary's interface defaults, which an app's twin delegates to where eqc has the
// interface's signature and not its body (#414).
export { IAppTheme, ICodeCompletionProvider, ICodeLanguage, ICodeSignatureProvider } from './shared/interface-defaults';
export { materializeTheme } from './shared/theme-bridge';
export { watchFaces } from './shared/face-declarations';
export type { ThemeData } from './shared/theme-bridge';
export { VisualNodeComponent } from './shared/visual-node-component';
// The shared component LIBRARY (write-once) — transpiled modules embedded in the runtime, byte-pinned
// to the live eqc output (SharedComponentTranspilationTests). `using eQuantic.UI.Components`
// in app code routes imports here; the standard web components keep their per-app ./modules, so the
// deliberate name reuse never collides.
export * from './shared/components';
// Generated design system (tokens + theme — values from the C# single source, never hand-written).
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
} from './shared/design-system.generated';
export { Navigator } from './router/navigator';
export { DevelopmentNotices } from './shared/development-notices';
export { StyleBuilder } from './utils/style-builder';
export { ClassBuilder, joinClasses, whenClass } from './utils/class-builder';

// DOM
export { Router } from './router/router';
export type {
  RouterOptions,
  NavigateHandler,
  PrefetchHandler,
  NavigationGuard,
  PendingNavigation,
  GuardResult,
} from './router/router';
export { matchRoute, matchPattern } from './router/route-table';
export type { RouteEntry, RouteMatch } from './router/route-table';
export { getCurrentRoute, setCurrentRoute, setCurrentRouteFrom } from './router/current-route';
export { Reconciler, getReconciler, resetReconciler } from './dom/reconciler';
export type { HydrationResult } from './dom/reconciler';
export { RenderManager } from './dom/renderer';

// Components - No longer exported here. Standard components are dynamically generated.

/**
 * Mount a component to a DOM element
 */
export function mount(component: { mount(container: HTMLElement): void }, selector: string): void {
  const container = document.querySelector(selector);
  if (!container) {
    throw new Error(`Container not found: ${selector}`);
  }
  component.mount(container as HTMLElement);
}

/**
 * Create and mount a component
 */
export function createApp<T extends import('./core/component').StatefulComponent>(
  ComponentClass: new () => T,
  selector: string,
): T {
  const component = new ComponentClass();
  mount(component, selector);
  return component;
}

/**
 * Configuration object set by the server in window.__EQ_CONFIG
 */
export interface EqConfig {
  page?: string | null;
  /**
   * The module of the app's layout (C# `UseLayout<TLayout>()`), when it declared one: every write-once
   * page is shown inside it, and it stays mounted across client navigations (`core/layout-host.ts`).
   * Absent for an app without one.
   */
  layout?: string | null;
  version?: string;
  /** The SDK's version, in Development alone: what the error overlay's report names (#1108). */
  sdkVersion?: string | null;
  ssr?: boolean;
  /**
   * The density the server rendered the page at (#623): hydration lowers at it, so the served
   * markup is adopted as it is, and then switches the whole page to the browser's own at once.
   */
  density?: 'compact' | 'comfortable';
  /**
   * How the theme is remembered — `false` when the app turned it off (a consent banner, a policy
   * that forbids a cookie before it is granted). Absent means the defaults.
   *
   * It arrives from the SERVER because the server is what READS this cookie while the browser is
   * what writes it: configure the two separately and a drifted name fails silently, with the server
   * reading a cookie nobody writes.
   */
  themeCookie?: { name: string; days: number } | false;
  /**
   * Whether the server streams rebuilds at `/_equantic/hmr`, which it decides once: in Development,
   * under `dotnet watch`, or as the app's `HotReload` says. The boot listens, and replays a page's
   * state after a reload, only then.
   */
  hotReload?: boolean;
  /** Client route table (generated from `[Page]` attributes) — enables SPA navigation. */
  routes?: import('./router/route-table').RouteEntry[];
  /**
   * Whether the server serves events (`UseServerEvents`). `false` refuses every subscription at once,
   * with an error that says so, rather than opening a stream nothing answers.
   */
  serverEvents?: boolean;
  /**
   * The origins of the pages allowed to frame this one and talk to it (`AllowFrameHostOrigins`,
   * #2078): `IFrameHost` hears a message from one of them alone, and posts to them alone. Absent when
   * the app allowed none.
   */
  frameHosts?: string[];
}

declare global {
  interface Window {
    __EQ_CONFIG?: EqConfig;
    __EQ_DEV__?: boolean;
  }
}

// What a browser can do, registered under the C# interface names — see shared/devices.
export { registerDeviceCapabilities } from './shared/devices/register';
export { UiDispatcher } from './shared/devices/ui-dispatcher';
export { AppLifecycleRelay } from './shared/devices/app-lifecycle';
export { RouteValues } from './shared/route-values';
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
} from './shared/primitive-values';
export { PickedFile } from './shared/picked-file';
export { Upload } from './shared/upload';
export { WebPhotoLibrary } from './shared/devices/photo-library';
export { WebFilePicker } from './shared/devices/file-picker';
export { WebBiometrics } from './shared/devices/biometrics';
export type { PickedImage } from './shared/devices/photo-library';

// The bases an app's custom layout delegate extends (#1556).
export { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './shared/layout-delegates';
