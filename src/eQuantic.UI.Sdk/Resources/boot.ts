// eQuantic.UI Client Runtime
// Handles dynamic imports and component mounting

export * from '../../eQuantic.UI.Runtime/src/index';

// A type, which no byte of the bundle carries: the dev loop's code is the dev runtime's alone (DevLoop).
import type { PageState } from '../../eQuantic.UI.Runtime/src/dev/hot-reload-state';
import {
  getReconciler,
  Router,
  matchRoute,
  setCurrentRouteFrom,
  densityForHydration,
  pointerDensity,
  rememberDensity,
  setPhotonDensity,
  settleDensity,
  setPhotonTheme,
  materializeTheme,
  watchFaces,
  type EqConfig,
  type HtmlNode,
  type NavigationGuard,
  type ThemeData,
} from '../../eQuantic.UI.Runtime/src/index';
import {
  installCulture,
  setCultureInvalidator,
  type CultureFormat,
} from '../../eQuantic.UI.Runtime/src/utils/culture';
import { settleAppMode } from '../../eQuantic.UI.Runtime/src/utils/app-mode';
import { settleReducedMotion } from '../../eQuantic.UI.Runtime/src/utils/reduced-motion';
import { settleTypeScale } from '../../eQuantic.UI.Runtime/src/utils/type-scale';
import { EscapeHatchPage, UiComponent, componentIdentity } from '../../eQuantic.UI.Runtime/src/core/component';
import { LayoutHost, type LayoutClass } from '../../eQuantic.UI.Runtime/src/core/layout-host';
import { buildPage } from '../../eQuantic.UI.Runtime/src/core/service-provider';
import {
  applyPageState,
  fetchPageState,
  leaveForRefusal,
  warmPageState,
} from '../../eQuantic.UI.Runtime/src/router/page-state';
import { Component } from '../../eQuantic.UI.Runtime/src/core/types';
import type { HydrationDifference, HydrationResult } from '../../eQuantic.UI.Runtime/src/dom/reconciler';
import { routerDisagrees } from '../../eQuantic.UI.Runtime/src/router/page-agreement';
import {
  anyThresholdNoted,
  documentHoldsEveryArm,
  holdOneArm,
  setAdaptiveInvalidator,
} from '../../eQuantic.UI.Runtime/src/shared/adaptive-window';

// --- Constants ---
const APP_ROOT_ID = 'app';
const MODULE_PATH_PREFIX = '/_equantic/';

// --- Types ---
interface MountableComponent {
  mount?(root: HTMLElement): void;
  getVirtualNode?(): HtmlNode;
  /** Hydrate SSR markup and take ownership of the tree (so SPA-nav diffs can use getCurrentTree). */
  hydrate?(root: HTMLElement): HydrationResult | void;
  /** SPA-nav mount that reconciles against the outgoing page's tree (preserves a shared shell). */
  mountReconcile?(root: HTMLElement, previousNode: HtmlNode | null): HtmlNode;
  /** The tree currently reflected in the DOM — the diff baseline when navigating away. */
  getCurrentTree?(): HtmlNode | null;
  /** Release lifecycle ownership on nav-away without touching the (now-reconciled) DOM. */
  disposeQuietly?(): void;
}

/**
 * What the first load did with the server's markup, written on `window.__EQ_HYDRATION__` once the page
 * is on screen (#1775): the page the server drew and the one the router chose for the URL, whether the
 * markup was adopted, and what the client's tree said differently. A page's test reads it to fail on a
 * page that breaks only once it hydrates; nothing in the runtime reads it back.
 */
interface HydrationRecord {
  page: string;
  routed: string | null;
  hydrated: boolean;
  /** Why the markup was drawn over rather than adopted, when it was. */
  drewOver: string[];
  warnings: string[];
  differences: HydrationDifference[];
}

/** The page the router chose for the URL the document was served at, for the record. */
let routedAtLoad: string | null = null;

function recordHydration(record: Omit<HydrationRecord, 'routed'>): void {
  (window as unknown as { __EQ_HYDRATION__?: HydrationRecord }).__EQ_HYDRATION__ = { ...record, routed: routedAtLoad };
}

// --- Helpers ---

/**
 * Every page mounts through ONE door. A write-once page is a component and mounts itself. A page
 * written as DOM — an escape-hatch `HtmlElement`, routed with `MapPage<T>` — is hosted by
 * `EscapeHatchPage`, which gives it the hydrate, mount and reconcile every component page has. It
 * used to fall through to a `render()` that takes no container and attaches nothing: SSR drew the
 * page, and the browser left it frozen, with no handler and no client-side navigation (#279).
 */
function asPage(instance: object): MountableComponent {
  const page = instance as MountableComponent;
  if (typeof page.mount === 'function' || typeof page.hydrate === 'function' || typeof page.mountReconcile === 'function') {
    return page;
  }
  return instance instanceof Component ? (new EscapeHatchPage(instance) as unknown as MountableComponent) : page;
}

/**
 * The document a page is shown in: inside the app's layout when it declared one and the page is a
 * write-once component (`LayoutHost`, #1129), or the page itself (`asPage`), as in an app without one.
 * A page written as DOM is no node a layout can place, and the server renders it alone too.
 */
function documentFor(instance: object, Layout: LayoutClass | null): MountableComponent {
  return Layout && instance instanceof UiComponent ? new LayoutHost(Layout, instance) : asPage(instance);
}

/**
 * Whether the app's layout frames a page: it declared one and the page is a write-once component. A
 * page written as DOM is shown alone, as `documentFor` shows it and as the server renders it.
 */
function framedByLayout(Page: new () => MountableComponent, config: EqConfig): boolean {
  return !!config.layout && Page.prototype instanceof UiComponent;
}

/** The page a document shows: the one in the layout's slot, the one behind the escape hatch, or itself. */
function pageOf(document: MountableComponent | null): object | null {
  if (document instanceof LayoutHost) return document.page;
  if (document instanceof EscapeHatchPage) return document.page;
  return document;
}

/** The app's layout, when the configuration names one: its module is loaded as a page's is. */
async function loadLayoutModule(config: EqConfig): Promise<LayoutClass | null> {
  if (!config.layout) return null;
  return (await loadPageModule(config.layout, config)) as unknown as LayoutClass | null;
}

function isDev(): boolean {
  return typeof window !== 'undefined' && window.__EQ_DEV__ === true;
}

/** Whether the server streams rebuilds at /_equantic/hmr: its own decision, sent in the configuration. */
function hotReloads(): boolean {
  return typeof window !== 'undefined' && window.__EQ_CONFIG?.hotReload === true;
}

/**
 * What only a development page runs: the error overlay, and the capture and replay of a page's fields
 * around a hot reload. The runtime the server serves to every page carries none of it; the one it serves
 * in Development or under hot reload (`runtime.dev.js`, whose entry is `boot.dev.ts`) installs it before
 * the boot runs, and the server decides which runtime a page imports (#1359). Every production page used
 * to download the overlay and the hot-reload client, about 30 KB it never ran.
 */
export interface DevLoop {
  installErrorOverlay(): void;
  showBuildErrors(errors: string[]): void;
  capturePageState(page: object): PageState;
  restorePageState(page: object, saved: PageState): Set<string>;
  replayPageState(page: object, saved: PageState, key: string): void;
}

/** The dev loop, when the runtime that carries it installed it. */
let devLoop: DevLoop | null = null;

/** Installs the dev loop: the dev runtime's entry calls it as it loads, before any boot. */
export function installDevLoop(loop: DevLoop): void {
  devLoop = loop;
}

// --- Initialization ---
let initialized = false;

/**
 * The page component currently mounted in the root. SPA navigation diffs the next page against this one's
 * tree (so a shared layout shell is preserved) and disposes it without tearing down the reconciled DOM.
 */
let currentComponent: MountableComponent | null = null;

/** True when THIS boot re-entered through a hot-reload refresh — see initHotReload. */
let hmrReplay = false;

/** The page fields the refresh carried across, by the root's key, for the page this boot builds. */
let hmrState: Record<string, PageState> | null = null;

/**
 * Whether the markup the server sent agrees with the page's modules, which hydration adopts as it is.
 * False only after a hot reload the server's markup does not hold: rendered by code older than the
 * modules the rebuild wrote, as when no edit reaches the server on a save (#1275).
 */
let servedMarkupAgrees = true;

/**
 * Bootstraps the eQuantic application
 */
export async function boot(): Promise<void> {
  if (initialized) return;
  initialized = true;

  // Phase 3 hot reload replay: the page's fields, captured just before the HMR reload, re-enter before
  // it builds (replayPageState), each rebuilt by the spec its value had, and the server-data door
  // (window.__INITIAL_STATE__) adopts none of the fields the replay decided on the first render.
  //
  // BOTH HALVES OF HOT RELOAD ASK THE SERVER whether it streams rebuilds, the one decision that also
  // maps the stream. Asking nothing, a production page paid on every load: a request to
  // /_equantic/hmr the server had not mapped, so a 404 in the console of every shipped app (#240),
  // plus a sessionStorage marker read on a page that can never have written one. Asking isDev()
  // matched the server only while the app left HotReload unset: set either way, one half ran without
  // the other, and under dotnet watch outside Development, where the server streams rebuilds since
  // #627, the page would never have listened.
  if (hotReloads()) {
    try {
      const saved = sessionStorage.getItem('__eq_hmr__');
      if (saved) {
        sessionStorage.removeItem('__eq_hmr__');
        hmrReplay = true;
        const parsed = JSON.parse(saved) as {
          url: string;
          pages: Record<string, PageState>;
          hydrate?: boolean;
        };
        // What the stream said when it asked for this reload: whether the server holds the edit.
        servedMarkupAgrees = parsed.hydrate === true;
        // The captured fields stay out of the server's payload: copied in, the first render's
        // adoption wrote back a field the replay had left at its initializer, and the root's own
        // server members went with the entry they replaced (Copilot's second round on #672).
        if (parsed.url === location.href) hmrState = parsed.pages;
      }
    } catch {
      /* best effort */
    }

    initHotReload();
  }

  // The Next.js-style error modal, in the only language the developer wrote: an uncaught error's
  // JS stack walks back through the two source maps to the C# file and line, code frame included.
  if (isDev()) devLoop?.installErrorOverlay();

  // A desktop browser is driven by a POINTER: the controls tighten to the density a native
  // desktop app has. Read once at boot, from what the browser says about the pointer, and left for
  // the server, which cannot see the pointer, so the next request renders at it (#623).
  const ownDensity = pointerDensity();
  if (ownDensity) {
    setPhotonDensity(ownDensity);
    rememberDensity(ownDensity);
  }

  if (isDev()) {
    console.log('eQuantic.UI Runtime initializing...');
  }

  const root = document.getElementById(APP_ROOT_ID);
  if (!root) {
    console.error(`Root element #${APP_ROOT_ID} not found`);
    return;
  }

  // Read BEFORE anything can touch the root: whether the server sent a rendered page is what
  // decides, further down, that a failure degrades instead of blanking what the reader can see.
  const servedContent = root.children.length > 0;

  try {
    const config = window.__EQ_CONFIG ?? {};
    const pageName = resolvePageName(config);

    if (!pageName) {
      recordHydration({ page: '', hydrated: false, drewOver: ['the document names no page'], warnings: [], differences: [] });
      renderNoPage(root);
      return;
    }

    // Apply the app-selected theme (SSR→client bridge) BEFORE hydration, so client renders and
    // subsequent setState re-renders resolve the same colors/shape the server baked into the markup.
    // The server emits window.__EQ_THEME__ = ThemeBridge.SerializeJson(options.Theme); absent it, the
    // runtime keeps its default photonTheme.
    const themeData = (window as unknown as { __EQ_THEME__?: ThemeData }).__EQ_THEME__;
    if (themeData) {
      if (isDev()) {
        console.log('[eQuantic.UI] Applying app theme from __EQ_THEME__');
      }
      setPhotonTheme(materializeTheme(themeData));
    }
    // The faces the document declares, the theme's and the page's: one that fails to load takes its
    // family back whole, as every shell resolves a family (#1056).
    watchFaces();

    // Track L D4: install the request's culture BEFORE hydration — the client must resolve exactly
    // the strings the server rendered and write every number and date as it wrote them, or the
    // SSR-identity contract breaks. The server emits window.__EQ_CULTURE__ next to the theme, on
    // every page: the format culture always travels, its strings only when the app has some (#471).
    const cultureData = (window as unknown as {
      __EQ_CULTURE__?: {
        name?: string;
        formatName?: string;
        strings?: Record<string, string>;
        // The catalogs the build wrote, so a switch asks for no file that is not there (#825).
        catalogs?: string[];
        // How the format culture writes a number and a date, and what its calendar is called, from
        // .NET's own NumberFormatInfo and DateTimeFormatInfo, when the server writes it here; a named
        // culture's comes in window.__EQ_CULTURE_FORMAT__ instead (#2292). Shipped rather than derived: the
        // server's ICU and the browser's do not always agree (ar-EG abbreviates Sunday with the
        // definite article in one and without it in the other), and text that differs between the
        // SSR HTML and the hydrated tree is a flicker nobody catches.
        format?: CultureFormat;
        // Which way the UI culture's text runs, from .NET's TextInfo.IsRightToLeft: what a component
        // with no Directionality above it reads, and what a switch writes on <html dir>.
        rightToLeft?: boolean;
      };
    }).__EQ_CULTURE__;
    if (cultureData) {
      const formatName = cultureData.formatName ?? cultureData.name ?? '';
      // A named format culture's data is the file the shell links for it, the same for every page in it, which has run
      // by now: a deferred script in the head runs before this module (#2292). It is taken only for the culture it
      // names, so a file that does not match the page never formats it, and the page then formats through Intl.
      const linked = (window as unknown as { __EQ_CULTURE_FORMAT__?: { name?: string; format?: CultureFormat } })
        .__EQ_CULTURE_FORMAT__;
      installCulture(
        cultureData.name ?? '',
        formatName,
        cultureData.strings ?? {},
        cultureData.format ?? (linked?.name === formatName ? linked.format : undefined),
        cultureData.catalogs,
        cultureData.rightToLeft,
      );
    }

    // Track L D6: switching culture RE-RENDERS, it never reloads — and the culture store is a leaf
    // module that must not reach the component tree itself, so boot hands it the invalidation.
    // The mounted page re-renders through its own scheduler, which is the same path setState uses:
    // state survives, the DOM is reconciled, and only the text that changed is touched.
    setCultureInvalidator(() => {
      const page = currentComponent as unknown as { _scheduleRender?: () => void } | null;
      page?._scheduleRender?.();
    });


    // Seed the active route from the initial URL before mounting, so SSR hydration sees the same
    // route params/query the server rendered with (a param page would otherwise mismatch).
    if (config.routes && config.routes.length > 0) {
      const initialUrl = new URL(window.location.href);
      const initialMatch = matchRoute(config.routes, initialUrl.pathname);
      if (initialMatch) setCurrentRouteFrom(initialMatch, initialUrl);
      // The router answers every navigation to this URL from here on: a page it chooses that the
      // server did not draw shows the server's data for another page (#1778).
      routedAtLoad = initialMatch?.page ?? null;
      routerDisagrees(initialUrl.pathname, pageName, routedAtLoad, isDev());
    }

    // HYDRATION lowers at the density the server rendered at, so it adopts the served markup as it
    // is; then the whole page switches to the browser's own at once (#623). Lowered at the browser's
    // from the start, each component kept the server's density until it next re-rendered, and then
    // snapped: under a mouse a page showed a mix of both.
    const hydrating = servedContent && config.ssr !== false && servedMarkupAgrees;
    const atHydration = densityForHydration(config.density, hydrating, ownDensity);
    if (atHydration) setPhotonDensity(atHydration);
    const renderPage = () =>
      (currentComponent as unknown as { _scheduleRender?: () => void } | null)?._scheduleRender?.();
    // The app's mode moved, by its switch or by the system's: what shows the mode builds, and nothing else (#2613).
    const showMode = () =>
      (currentComponent as unknown as { _appModeChanged?: () => void } | null)?._appModeChanged?.();
    // A page drawn here rather than adopted holds one arm of each adaptive node from its first render,
    // and builds at the browser's answer for less motion (#499) and in its system's mode from it.
    if (!hydrating) {
      holdOneArm();
      settleReducedMotion(renderPage);
      settleTypeScale(renderPage);
      settleAppMode(showMode);
    }
    await loadAndMountPage(root, pageName, config);
    settleDensity(ownDensity, renderPage);
    // Hydration built with motion as the server wrote the page, so it adopted the markup as it is; the
    // whole page now renders once at the browser's answer when it asks for less motion, and again on every
    // change it reports (#499). No cookie: the server cannot build at it, and the page corrects itself here.
    settleReducedMotion(renderPage);
    // The same for the person's text size: the server built the page at the platform's default, and the type
    // itself is right from the first byte, so what settles is what a component computes from it (#343).
    settleTypeScale(renderPage);
    // The same for the mode, on a page that follows the system: the server built it light, and what shows the mode
    // builds once at the browser's answer.
    settleAppMode(showMode);
    // A served page hydrates with every arm of its adaptive nodes, as the server wrote them behind their
    // gates; then the document holds the one arm each window resolves, as Photon does, so the arms it
    // hides stop running, and renders again when the window crosses a threshold (#1783).
    setAdaptiveInvalidator(renderPage);
    if (documentHoldsEveryArm()) {
      holdOneArm();
      // A page with no adaptive node of more than one arm holds the same tree either way.
      if (anyThresholdNoted()) renderPage();
    }

    // Phase 2: when the server provided a route table, enable client-side (SPA) navigation —
    // internal link clicks swap the page bundle in place instead of triggering a full reload.
    if (config.routes && config.routes.length > 0) {
      // Apps register navigation guards by pushing them onto window.__eqGuards (a guard can cancel a
      // navigation by returning false, or redirect by returning an href) — e.g. an auth gate on a
      // protected route. Read once at boot; runtime additions go through router.addGuard.
      const guards = (window as unknown as { __eqGuards?: NavigationGuard[] }).__eqGuards;

      const router = new Router({
        routes: config.routes,
        onNavigate: (match, url, isCurrent, drawing) =>
          // The same STRING the hover warmed under, or the click looks in the wrong drawer and
          // fetches a second time — which made a warmed navigation the slower one.
          navigateToPage(root, match.page, config, isCurrent, drawing, url.pathname + url.search, url.hash),
        // Hover/focus prefetch: warm the page bundle so a click navigates instantly. loadPageModule's
        // dynamic import is cached by the browser, so the later navigation resolves without a round-trip.
        onPrefetch: (match, url) => {
          void loadPageModule(match.page, config);
          // …and the page's server data with it. Both halves of a navigation warm together, or the
          // click still waits for the half that did not.
          warmPageState(url.pathname + url.search);
        },
        guards: Array.isArray(guards) ? guards : undefined,
      });
      router.start();
      (window as unknown as { __eqRouter?: Router }).__eqRouter = router;
    }
  } catch (error) {
    // A page's test is told now rather than after it waited for a record that never comes (#1775).
    const hydration = (window as unknown as { __EQ_HYDRATION__?: HydrationRecord }).__EQ_HYDRATION__;
    if (!hydration) {
      recordHydration({ page: window.__EQ_CONFIG?.page ?? '', hydrated: false, drewOver: [`the boot failed: ${String(error)}`], warnings: [], differences: [] });
    }
    // Same rule as loadAndMountPage: what the server rendered stays. By the time boot throws, the
    // reader is already looking at the page, and swapping it for a 500 is the client making the
    // page worse than it found it.
    if (servedContent && !isDev()) {
      console.error('eQuantic.UI: boot failed. Serving the server-rendered page as-is.', error);
      return;
    }
    renderError(root, error as Error);
  }
}

/**
 * Resolves the page name from config or query string
 */
function resolvePageName(config: EqConfig): string | null {
  // 1. Server injection (preferred)
  if (config.page) {
    return config.page;
  }

  return null;
}

/**
 * Dynamically imports a page bundle and returns its exported component class. Returns `null` when the
 * bundle can't be loaded (missing route → 404); throws when the bundle loads but doesn't export the
 * expected class (a build/contract error).
 */
async function loadPageModule(
  pageName: string,
  config: EqConfig,
): Promise<(new () => MountableComponent) | null> {
  const cacheBuster = config.version ? `?v=${config.version}` : '';
  const modulePath = `${MODULE_PATH_PREFIX}${pageName}.js${cacheBuster}`;

  if (isDev()) {
    console.log(`Loading module: ${modulePath}`);
  }

  let module: Record<string, unknown>;
  try {
    module = await import(modulePath);
  } catch (error) {
    // A missing page module and a BROKEN one are different failures that used to look identical:
    // swallowing the error rendered "404 — the resource does not exist" for a module that exists
    // and threw while evaluating (a missing runtime companion member, say), sending the developer
    // hunting for a routing bug. Only a genuine 404 is a missing page; anything else is re-thrown
    // so renderError shows the real cause.
    // Match the MESSAGE, never the type: a module that throws while evaluating usually throws a
    // TypeError too ("X is not a function"), so `instanceof TypeError` would misfile exactly the
    // case this distinction exists for. Only the fetch/resolve failures mean "no such page".
    const missing = /failed to fetch dynamically imported module|error loading dynamically imported module|failed to resolve module/i
      .test(String((error as Error)?.message ?? error));
    if (missing) return null;
    throw error;
  }

  const ComponentClass = module[pageName] as new () => MountableComponent;
  if (!ComponentClass) {
    throw new Error(`Module '${pageName}' does not export class '${pageName}'`);
  }
  return ComponentClass;
}

/** Full client mount (no hydration): clears the root and renders the component into it. */
function mountComponent(root: HTMLElement, component: MountableComponent, pageName: string): void {
  root.innerHTML = '';
  if (typeof component.mount === 'function') {
    component.mount(root);
  } else {
    renderMountError(root, pageName);
  }
  if (isDev()) {
    console.log(`Mounted: ${pageName}`);
  }
}

/**
 * Initial load: hydrates the SSR HTML when present (attaching event listeners to the server-rendered
 * markup), otherwise does a full client mount.
 */
async function loadAndMountPage(
  root: HTMLElement,
  pageName: string,
  config: EqConfig,
): Promise<void> {
  const hasSSRContent = root.children.length > 0;
  if (!hasSSRContent) {
    root.innerHTML = '<div class="eq-loading">Loading...</div>';
  }

  // The page's module and the layout's at once: neither waits for the other.
  const [ComponentClass, Layout] = await Promise.all([
    loadPageModule(pageName, config),
    loadLayoutModule(config),
  ]);
  if (!ComponentClass || (!Layout && framedByLayout(ComponentClass, config))) {
    const missing = ComponentClass ? config.layout! : pageName;
    // DEGRADE, never destroy. The server rendered this page correctly and it is on screen: a
    // bundle that did not arrive costs interactivity, not content. Replacing it with a 404 tells
    // the reader the page does not exist while they are looking at it — and a chunk lost to a CDN
    // hiccup or a deploy race is exactly when that happens.
    //
    // In DEV the loud page stays, because there it is the feature: a developer whose page silently
    // renders without behaving would hunt for hours. isDev() is the same seam the error overlay
    // and the boot logs already use.
    recordHydration({ page: pageName, hydrated: false, drewOver: [`'${missing}' did not load`], warnings: [], differences: [] });
    if (hasSSRContent && !isDev()) {
      console.error(
        `eQuantic.UI: '${missing}' did not load. Serving the server-rendered page without ` +
          `interactivity — nothing on it will respond.`,
      );
      return;
    }
    render404(root, missing);
    return;
  }

  const component = documentFor(buildPage(ComponentClass), Layout);
  const hydrates =
    hasSSRContent && config.ssr !== false && !!component.getVirtualNode && servedMarkupAgrees;
  // In Development the boot says why it draws over what the server sent, as it says that it hydrates:
  // a save that drew over could not be told apart from one whose server lacked the edit (#1373).
  const why = hydrates
    ? []
    : ([
        !hasSSRContent && 'the server sent no markup',
        config.ssr === false && 'the server did not render the page',
        !component.getVirtualNode && 'the page has no tree to hydrate',
        !servedMarkupAgrees && "the rebuild said the server's markup lacks the edit",
      ].filter(Boolean) as string[]);
  if (!hydrates && isDev()) console.log(`Drawing over: ${pageName} (${why.join('; ')})`);

  // A hot reload's replay hands the page the fields it held before the refresh. The server-data door
  // above takes only what the hydration manifest lists, and a write-once page's own state is in none
  // of it, so its counter went back to its initializer (#664).
  let replay: (() => void) | null = null;
  if (hmrReplay && hmrState) {
    const page: object = pageOf(component)!;
    const key = `${componentIdentity(page)}#0`;
    const saved = hmrState[key];
    // Once: the fields are the ones the page held before this reload, and nothing later may be handed them.
    hmrState = null;
    // Under a layout the page is a position of the document's owner, and nothing hands it data by its
    // root's key: its fields are restored on the instance once the document is drawn, either way.
    if (saved && (hydrates || component instanceof LayoutHost)) {
      // AFTER the page hydrates: the server rendered it with its own state, so the fields the reload
      // carried are a change made since, which the next render draws. Restored before it, they built
      // a tree the server's markup did not hold (#1275).
      replay = () => {
        devLoop?.restorePageState(page, saved);
        (component as unknown as { _scheduleRender?: () => void })._scheduleRender?.();
      };
    } else if (saved) devLoop?.replayPageState(page, saved, key);
  }

  // Hydration: attach events to existing SSR HTML. Prefer the component's own hydrate() so its render
  // manager owns the tree — that lets the first SPA navigation away diff against it (getCurrentTree) and
  // preserve a shared shell. Fall back to a direct reconciler hydrate for older component shapes.
  // After a hot-reload refresh whose server did not take the edit, the SSR HTML is the one thing
  // KNOWN to be stale: rendered by code older than the page bundle that just loaded. Hydration
  // ADOPTS the DOM it finds, which kept the pre-edit pixels on screen and made the whole feature
  // read as broken ("I saved, it reloaded, nothing changed"). Such a boot renders CLIENT-side: the
  // new code paints, with the fields the replay handed the page above (replayPageState). When the
  // server took the edit, which dotnet watch makes the ordinary case, the markup agrees and is
  // hydrated (#1275). The method is asked again only so the compiler sees it is there.
  // The page the document shows from HERE, before it mounts: what its components ask for as they mount (a mode, a
  // culture) is told to this page, and it was told to none (#2613).
  currentComponent = component;
  if (hydrates && component.getVirtualNode) {
    if (isDev()) {
      console.log(`Hydrating: ${pageName}`);
    }
    let result: HydrationResult | void;
    if (typeof component.hydrate === 'function') {
      result = component.hydrate(root);
    } else {
      result = getReconciler().hydrateRoot(root, component.getVirtualNode());
      if (!result.success && isDev()) {
        console.warn('Hydration warnings:', result.warnings);
      }
    }
    recordHydration({
      page: pageName,
      hydrated: result?.success ?? true,
      drewOver: result && !result.success ? ["the client's tree did not match the server's markup"] : [],
      warnings: result?.warnings ?? [],
      differences: result?.differences ?? [],
    });
    replay?.();
    return;
  }

  mountComponent(root, component, pageName);
  recordHydration({ page: pageName, hydrated: false, drewOver: why, warnings: [], differences: [] });
  replay?.();
}

/**
 * Client-side (SPA) navigation: loads the target page bundle and reconciles it into the root against the
 * outgoing page's tree — no hydration (there is no fresh SSR content on a client navigation), no full
 * reload. Reconciling (rather than wiping + remounting) is what makes a shared layout shell persist: the
 * reconciler keeps the shell's DOM and only patches the changed content. What a page's own components and
 * scroll views keep goes with the page; a layout's stays (`UseLayout`). The outgoing page is disposed
 * *after* the swap, without tearing down the (now-reconciled) DOM.
 *
 * The outgoing page stays on screen until the new bundle has loaded and rendered — no "Loading…" flash —
 * which also means we must not blow the root away up front.
 *
 * Answers `false` when an error stands in the page's place, or the server is to say what does.
 */
async function navigateToPage(
  root: HTMLElement,
  pageName: string,
  config: EqConfig,
  isCurrent?: () => boolean,
  drawing?: () => void,
  url?: string,
  fragment?: string,
): Promise<boolean> {
  let drawn = false;
  try {
    // The bundle and the page's SERVER DATA at the same time — the fetch is not on the critical
    // path behind the import, and neither is behind the other. The STATE is awaited first: a refusal
    // decides the navigation whatever happens to the bundle, which may fail to load for a visitor the
    // page refuses (#673). The bundle's failure, if it comes, is reported where it is awaited.
    const bundle = loadPageModule(pageName, config);
    bundle.catch(() => {});
    const layout = loadLayoutModule(config);
    layout.catch(() => {});
    const payload = await fetchPageState(url);
    // A newer navigation started while this was loading — don't clobber it.
    if (isCurrent && !isCurrent()) return true;
    // The page the server resolves for this URL, which the router did not choose, sent its own data
    // (#1778): said in development, where it can still be fixed.
    if (url !== undefined) routerDisagrees(url.split(/[?#]/)[0], payload?.page, pageName, isDev());
    // The server REFUSED this route (#673): the page requires an authorization the visitor does not
    // have, and it is loaded in full instead of rendered (leaveForRefusal says how), fragment and all.
    if (leaveForRefusal(payload, url === undefined ? undefined : url + (fragment ?? ''))) return false;
    const ComponentClass = await bundle;
    const Layout = await layout;
    if (isCurrent && !isCurrent()) return true;
    // Nothing waits from here on: the page this navigation leads to is the one on screen.
    drawn = true;
    drawing?.();
    // A page the layout frames is never shown without it: a layout whose module did not arrive is the
    // missing module, as it is on a first load. A document already in the layout keeps the one it holds.
    const unframed = !!ComponentClass && !Layout && framedByLayout(ComponentClass, config)
      && !(currentComponent instanceof LayoutHost);
    if (!ComponentClass || unframed) {
      render404(root, ComponentClass ? config.layout! : pageName);
      currentComponent = null;
      return false;
    }

    // Seeded BEFORE the instance is built: adoptServerState reads this on the first render, which
    // is the same door the SSR payload comes through on a full load. Without it a navigated-to page
    // renders the empty state it was written to show while its data loads — and nothing loads it.
    applyPageState(payload);

    const previous = currentComponent;
    const instance = buildPage(ComponentClass);

    if (previous instanceof LayoutHost && instance instanceof UiComponent) {
      // THE LAYOUT STAYS (#1129): the document shows the next page in the layout's slot. The layout keeps
      // its instance and its state, the old page unmounts before the new one mounts, and the DOM is
      // patched under the one owner of the document.
      previous.show(instance);
    } else {
      const next = documentFor(instance, Layout);
      // The page the document shows from here, as on a first load: a mode or a culture its components ask for as they
      // mount is this page's to draw, and it was told to the one that leaves (#2613).
      currentComponent = next;
      if (typeof next.mountReconcile === 'function') {
        // Diff the new page against the outgoing tree (captured now, so it reflects any state the outgoing
        // page rendered while the bundle loaded). A shared shell is preserved; only changed content patches.
        const previousTree = previous?.getCurrentTree?.() ?? null;
        try {
          next.mountReconcile(root, previousTree);
        } finally {
          // The page that leaves is let go whatever its successor does: nothing else holds it from here, so one that
          // throws as it mounts would leave this one's timers and subscriptions running until the tab closes.
          previous?.disposeQuietly?.();
        }
      } else {
        // Fallback for component shapes without reconcile support: clean remount.
        mountComponent(root, next, pageName);
      }
    }

    if (isDev()) {
      console.log(`Navigated: ${pageName}`);
    }
    return true;
  } catch (error) {
    // A load that was let go, or overtaken, fails for nobody: another page is on screen, and stays.
    if (!drawn && isCurrent && !isCurrent()) return true;
    renderError(root, error as Error);
    return false;
  }
}

// --- UI Renderers ---
//
// These are the pages that render when there is NO app page to render — an unknown route, a boot
// crash, an app with no pages yet. They can't lean on any stylesheet (the app may not have one),
// so each payload carries its own <style>: theme tokens first (`var(--eq-color-*)`, present when
// the app selected a theme), OS-scheme fallbacks otherwise. An app takes over the 404 entirely by
// declaring `[Page("/404")]` — the server SSRs it for unknown routes and this code never runs.

const STATUS_PAGE_CSS = `
  .eq-status-page { --eq-fb-bg: #fafafa; --eq-fb-fg: #171717; --eq-fb-muted: #666; --eq-fb-line: #e5e5e5; }
  @media (prefers-color-scheme: dark) {
    .eq-status-page { --eq-fb-bg: #0a0a0a; --eq-fb-fg: #ededed; --eq-fb-muted: #999; --eq-fb-line: #2e2e2e; }
  }
  .eq-status-page {
    min-height: 100vh; margin: 0; display: flex; align-items: center; justify-content: center;
    background: var(--eq-color-background, var(--eq-fb-bg));
    color: var(--eq-color-text-primary, var(--eq-fb-fg));
    font-family: system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif;
    -webkit-font-smoothing: antialiased; text-align: center; padding: 24px;
  }
  .eq-status-page__code {
    font-size: 24px; font-weight: 600; margin: 0; padding-right: 23px; line-height: 49px;
    border-right: 1px solid var(--eq-color-border, var(--eq-fb-line));
  }
  .eq-status-page__body { padding-left: 24px; text-align: left; max-width: 32rem; }
  .eq-status-page__title { font-size: 14px; font-weight: 400; margin: 0; line-height: 49px; }
  .eq-status-page__detail {
    font-size: 13px; margin: 4px 0 0;
    color: var(--eq-color-text-muted, var(--eq-fb-muted));
    overflow-wrap: anywhere;
  }
  .eq-status-page__detail code { font-family: ui-monospace, 'SF Mono', Menlo, monospace; font-size: 12px; }
  .eq-status-page__link {
    display: inline-block; margin-top: 10px; font-size: 13px;
    color: var(--eq-color-link, inherit); text-decoration: underline; text-underline-offset: 3px;
  }
  .eq-status-page pre {
    text-align: left; font-size: 12px; line-height: 1.6; margin: 10px 0 0; padding: 12px 14px;
    font-family: ui-monospace, 'SF Mono', Menlo, monospace; white-space: pre-wrap; overflow-wrap: anywhere;
    background: var(--eq-color-surface-subtle, transparent);
    border: 1px solid var(--eq-color-border, var(--eq-fb-line)); border-radius: 8px;
  }
`;

/** The one shape all status pages share: a code, a title, and optional detail/actions. */
function renderStatusPage(
  root: HTMLElement,
  code: string,
  title: string,
  detailHtml: string,
): void {
  root.innerHTML = `
    <style>${STATUS_PAGE_CSS}</style>
    <div class="eq-status-page">
      <h1 class="eq-status-page__code">${escapeHtml(code)}</h1>
      <div class="eq-status-page__body">
        <h2 class="eq-status-page__title">${escapeHtml(title)}</h2>
        ${detailHtml}
      </div>
    </div>
  `;
}

function renderNoPage(root: HTMLElement): void {
  const isHome = window.location.pathname === '/' || window.location.pathname === '';

  if (isHome) {
    renderStatusPage(
      root,
      'eQ',
      'Welcome to eQuantic.UI',
      `<p class="eq-status-page__detail">No default page configured — declare a component with <code>[Page("/")]</code> to take this spot.</p>`,
    );
  } else {
    render404(root, window.location.pathname);
  }
}

function render404(root: HTMLElement, resource: string): void {
  renderStatusPage(
    root,
    '404',
    'This page could not be found.',
    `<p class="eq-status-page__detail"><code>${escapeHtml(resource)}</code></p>
     <a href="/" class="eq-status-page__link">Go home</a>`,
  );
}

function renderError(root: HTMLElement, error: Error): void {
  console.error('Runtime Error:', error);
  renderStatusPage(
    root,
    '500',
    'Application error.',
    `<pre>${escapeHtml(error.message)}</pre>
     <a href="/" class="eq-status-page__link">Go home</a>`,
  );
}

function renderMountError(root: HTMLElement, pageName: string): void {
  renderStatusPage(
    root,
    '!',
    `'${pageName}' loaded but cannot mount.`,
    `<p class="eq-status-page__detail">The component was created but exposes no <code>mount()</code> or <code>render()</code> method.</p>`,
  );
}

function escapeHtml(unsafe: string): string {
  return unsafe
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;');
}

/**
 * Phase 3 hot reload (v1): listen on the SSE endpoint the server maps when it streams rebuilds, the
 * page's ONE source of reloads (#1275). It says three things:
 * - `server`, first on every connection: which run of the server this is. A page that reconnects to
 *   another run reloads, since the server restarted (dotnet watch's answer to an edit it cannot
 *   apply) and its markup and modules are both the new build's.
 * - `rebuilt`: the modules are new, and `hydrate` when the server's markup holds the edit too, or
 *   `mount` when the page must draw over it.
 * - `failed`: the errors of a rebuild that did not compile, shown over the page.
 * A reload captures the live page state first, and the boot replays it into the page (replayPageState).
 * dotnet watch's own refresh script, which reloaded the page a second time with the old modules, is
 * kept out of the page by the server while this runs. Called only when the server said it streams.
 */
function initHotReload(): void {
  if (typeof EventSource === 'undefined') return;
  try {
    const source = new EventSource('/_equantic/hmr');
    // No close-on-error: EventSource RECONNECTS by itself after a transient drop, which is the
    // whole point of the API — closing on the first hiccup left hot reload silently dead minutes
    // into every session. A server restarted without the endpoint answers 404, and the browser
    // abandons a non-200 stream on its own (readyState CLOSED, no retries) — nothing leaks.
    let run: string | null = null;
    source.addEventListener('server', (event) => {
      const named = (event as MessageEvent<string>).data;
      if (run !== null && run !== named) reloadForEdit(true);
      run = named;
    });
    source.addEventListener('rebuilt', (event) =>
      reloadForEdit((event as MessageEvent<string>).data === 'hydrate'),
    );
    source.addEventListener('failed', (event) => {
      try {
        devLoop?.showBuildErrors(JSON.parse((event as MessageEvent<string>).data) as string[]);
      } catch {
        /* the errors are in the terminal that runs the server as well */
      }
    });
  } catch {
    /* no SSE in this host */
  }
}

/** Whether this page has asked for its reload: a second event before it lands asks for nothing. */
let reloading = false;

/**
 * Reloads the page for an edit, with what it holds: the marker tells the next boot to replay the
 * page's fields, and whether the server's markup holds the edit, so it hydrates or draws over it.
 */
function reloadForEdit(hydrate: boolean): void {
  if (reloading) return;
  reloading = true;
  // The marker is written UNCONDITIONALLY: it is what tells the next boot whether the server's markup
  // can be hydrated. Gating it on captured state left every write-once page (which keeps no _state
  // bag) hydrating old HTML after the reload — the pixels never changed, and the whole feature read
  // as broken.
  let data: PageState = { fields: {}, specs: {} };
  // The PAGE, not its host: an escape-hatch page is mounted through EscapeHatchPage, and what it
  // holds — and the key it is named by — are the hosted page's own. Its fields are what crosses,
  // the ones its C# declares: a `_state` bag, which this read before, is something no write-once
  // page has (#664).
  const pageRoot: object | null = pageOf(currentComponent);
  try {
    if (pageRoot && devLoop) data = devLoop.capturePageState(pageRoot);
  } catch {
    /* reload without state rather than not at all */
  }
  try {
    // UNDER THE ROOT'S KEY, because __INITIAL_STATE__ is keyed by component now: any component
    // the page composes may declare server data, so a flat map cannot say whose field is whose.
    // The captured bag is the root page's, and the root is the first component expanded — `#0` —
    // named by its identity, the same one the walk reads (#278).
    const rootKey = `${pageRoot ? componentIdentity(pageRoot) : ''}#0`;
    sessionStorage.setItem(
      '__eq_hmr__',
      JSON.stringify({ url: location.href, pages: { [rootKey]: data }, hydrate }),
    );
  } catch {
    /* private mode etc. — the reload still shows the new code, by hydrating the server's markup */
  }
  location.reload();
  // A reload the browser did not perform (a prompt to leave, cancelled) leaves this page listening.
  setTimeout(() => {
    reloading = false;
  }, 3000);
}
