/**
 * eQuantic.UI Runtime - Main Entry Point
 */

// Everything an eqc-transpiled module imports from "@equantic/runtime" — the vocabulary, the value types, the
// themes, the design system and the device capabilities — is listed ONCE, in the aggregator the twins import from.
// The entry takes it from there and lists only what a page's own code reaches beyond it, so a name added for a twin
// reaches the package by the one line that adds it. The shared component library is not in it: each twin is a module
// of the runtime's set, which a page imports from the entry the manifest names (#2196).
export * from './shared/runtime-exports';

// Core
export type { IComponent, HtmlNode, RenderContext, EventHandler } from './core/types';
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
export type { ServerActionOptions, ServerActionResponse } from './core/server-actions';

// Utils
export { format, stringFormat } from './utils/format';
export { round } from './utils/dotnet-math';
export { dec } from './utils/decimal';
export { long } from './utils/long';
export { dateTime, timeSpan, dateOnly, timeOnly, dateTimeOffset } from './utils/datetime';
export { stringBuilder } from './utils/string-builder';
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
export {
  installCulture,
  activeCulture,
  activeTextDirection,
  setCulture,
  setCultureInvalidator,
  setCultureCatalogLoader,
} from './utils/culture';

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
export type { AppTheme } from './shared/value-types';

export {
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
export { materializeTheme } from './shared/theme-bridge';
export { watchFaces } from './shared/face-declarations';
export type { ThemeData } from './shared/theme-bridge';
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
export { WebFilePicker } from './shared/devices/file-picker';
export { WebBiometrics } from './shared/devices/biometrics';
