import { linkAt } from '../dom/press-owner';
import { setNavigationHandler } from './navigator';
import { bookmarkTarget } from '../shared/bookmark-target';
import { type RouteEntry, type RouteMatch, matchRoute } from './route-table';
import { setCurrentRouteFrom } from './current-route';

/**
 * Called when the router activates a route — load the page's bundle and render it into the app root.
 * Provided by the host (`boot.ts`), which knows the module path and mount mechanics; keeping it injected
 * leaves the {@link Router} itself free of framework/DOM-loading concerns and easy to test.
 *
 * `isCurrent()` lets the (async) handler bail out before it renders if a newer navigation has started in
 * the meantime — guarding against a slow load clobbering a more recent one (out-of-order navigations).
 *
 * `drawing()` is the handler's to call right before it draws the page: from there the page on screen is this
 * one, so what it does as it mounts (going to a part of itself, say) is done within it. A handler that never
 * calls it draws, for the router, when it is done.
 *
 * It answers `false` when what it left on screen is not the page (an error in its place): no address is that one's,
 * so the next move, within the page or not, asks for it again.
 */
export type NavigateHandler = (
  match: RouteMatch,
  url: URL,
  isCurrent: () => boolean,
  drawing: () => void,
) => void | boolean | Promise<void | boolean>;

/**
 * Called to warm a matched route ahead of navigation (hover/focus prefetch). The host loads the page
 * bundle so a later click resolves from cache. Best-effort: failures are swallowed by the router.
 */
export type PrefetchHandler = (match: RouteMatch, url: URL) => void | Promise<void>;

/** The navigation a guard is being asked to approve. */
export interface PendingNavigation {
  match: RouteMatch;
  url: URL;
}

/**
 * What a guard decides for a pending navigation:
 *  - `true`/`undefined` → allow (continue to the next guard, then navigate);
 *  - `false` → cancel (stay put — the URL is left unchanged);
 *  - a string → redirect to that href instead.
 */
export type GuardResult = boolean | string | void;

/**
 * A navigation guard runs BEFORE a forward navigation commits (before `pushState`/render), so a cancel
 * leaves the URL untouched. Receives the pending navigation and the current location. May be async (e.g.
 * to check an auth token). Guards run in registration order; the first to cancel or redirect wins.
 */
export type NavigationGuard = (
  to: PendingNavigation,
  from: URL,
) => GuardResult | Promise<GuardResult>;

export interface RouterOptions {
  routes: readonly RouteEntry[];
  onNavigate: NavigateHandler;
  /**
   * Optional: warm a route's bundle on hover/focus of an eligible link marked `data-prefetch`. Without
   * it, prefetch is simply disabled (navigation still works).
   */
  onPrefetch?: PrefetchHandler;
  /** Navigation guards consulted before a forward navigation commits (can cancel or redirect). */
  guards?: readonly NavigationGuard[];
  /** The window to bind to — injectable so tests can drive a happy-dom window. Defaults to `window`. */
  win?: Window;
}

/**
 * Where to scroll after a navigation renders: the top of the page, a BOOKMARK named by the URL's
 * fragment, or a restored position (back/forward).
 */
type ScrollTarget =
  | 'top'
  | { hash: string; whenMissing: 'top' | 'keep' }
  | { x: number; y: number };

/**
 * Where a URL says its page should START. A fragment names a bookmark; anything else is the top. One
 * answer for both directions: a link to `/guide#install` arrives there, and so does a `popstate` for an
 * entry the BROWSER pushed, which carries no position of ours.
 */
function startOf(url: URL, whenMissing: 'top' | 'keep'): ScrollTarget {
  return url.hash.length > 1 ? { hash: url.hash, whenMissing } : 'top';
}

/** The part of an address that says which PAGE it is: a fragment names a place in it, and changes no page. */
const pageAddress = (url: URL | Location): string => url.pathname + url.search;

/** A navigation under way: from the moment it is asked for until its page has scrolled to where it starts. */
interface Arrival {
  /** The address it leads to. */
  to: URL;
  /** Where its page starts. A page that goes to a part of itself as it mounts replaces it. */
  scroll: ScrollTarget;
  /** Whether its page is the one on screen: before that, the page it leaves still is. */
  drawn: boolean;
}

interface HistoryScrollState {
  eqScroll?: { x: number; y: number };
}

/**
 * Client-side router (Phase 2). Turns internal navigation into SPA navigation: it intercepts eligible
 * same-origin `<a>` clicks, pushes a History entry, and asks the host to render the matched page — no
 * full reload — and re-renders on `popstate` (back/forward). It also publishes the active route's
 * params/query (so `context.Route` works), updates `document.title`, and manages scroll position
 * (reset to top on a forward navigation, restored on back/forward). Links that don't match a known
 * route, or that aren't SPA-eligible (external, `target=_blank`, modified click, `download`,
 * `rel=external`, `data-native`, hash-only), are left to the browser, so server-rendered/non-SPA pages
 * keep working.
 *
 * A move WITHIN the page on screen is not a navigation, whichever way it comes: a link to a bookmark, Back
 * over one, or code that goes to one. The page keeps its instance and what it holds, and only the scroll
 * follows the address.
 */
export class Router {
  private readonly routes: readonly RouteEntry[];
  private readonly onNavigate: NavigateHandler;
  private readonly onPrefetch?: PrefetchHandler;
  private readonly win: Window;
  private readonly linkListener: (e: MouseEvent) => void;
  private readonly clickListener: (e: MouseEvent) => void;
  private readonly popListener: (e: PopStateEvent) => void;
  private readonly prefetchListener: (e: Event) => void;
  private started = false;
  /** Monotonic navigation id — the host's handler compares against it to ignore superseded loads. */
  private navToken = 0;
  /**
   * Where the page ON SCREEN stands, its fragment included. The bar's address is another matter: a forward
   * navigation moves it before its page has loaded, and a traversal before it tells us, so what `location`
   * says never answers whether the page would change. Null when an error stands in a page's place.
   */
  private at: URL | null;
  /** The navigation under way, or null when the page on screen is where the reader is. */
  private arrival: Arrival | null = null;
  /** Hrefs already handed to the prefetch handler, so repeated hovers don't reload the same bundle. */
  private readonly prefetched = new Set<string>();
  /** Where the link of each click leads, read before a press of that click redraws the page (#2747). */
  private readonly led = new WeakMap<Event, { url: URL; keepsPosition: boolean }>();
  /** Guards consulted before each forward navigation commits. */
  private readonly guards: NavigationGuard[];

  constructor(options: RouterOptions) {
    this.routes = options.routes;
    this.onNavigate = options.onNavigate;
    this.onPrefetch = options.onPrefetch;
    this.guards = options.guards ? [...options.guards] : [];
    this.win = options.win ?? window;
    this.at = new URL(this.win.location.href);
    this.linkListener = (e) => this.noteLink(e);
    this.clickListener = (e) => this.onClick(e);
    this.popListener = (e) => void this.dispatch(this.win.location.href, e.state);
    this.prefetchListener = (e) => this.onPrefetchEvent(e);
  }

  /** Begins intercepting navigation. Idempotent. */
  start(): void {
    if (this.started) return;
    this.started = true;
    this.at = new URL(this.win.location.href);
    // Programmatic navigation (the C# Navigator seam) routes through THIS router while it runs, so
    // a component that navigates by logic gets the same SPA swap a link click does.
    setNavigationHandler((href) => void this.navigate(href));
    // Own scroll restoration so it stays in sync with our async page swaps (default 'auto' restores
    // before the new page has rendered).
    if ('scrollRestoration' in this.win.history) {
      this.win.history.scrollRestoration = 'manual';
    }
    // Followed in the bubble phase: a control inside the link takes the press first, and says so by preventing the default
    // (#2747). A pressable around one link runs first too, and may draw another link in its place, so the one that was
    // clicked is read on the way down.
    this.win.document.addEventListener('click', this.linkListener, true);
    this.win.document.addEventListener('click', this.clickListener);
    this.win.addEventListener('popstate', this.popListener);
    // Hover/focus prefetch (only when a handler was provided). pointerover/focusin both bubble, so a
    // single delegated listener covers every link, including SSR-rendered ones, with no per-element wiring.
    if (this.onPrefetch) {
      this.win.document.addEventListener('pointerover', this.prefetchListener, true);
      this.win.document.addEventListener('focusin', this.prefetchListener, true);
    }
  }

  /** Stops intercepting navigation. */
  stop(): void {
    if (!this.started) return;
    this.started = false;
    setNavigationHandler(null);
    this.win.document.removeEventListener('click', this.linkListener, true);
    this.win.document.removeEventListener('click', this.clickListener);
    this.win.removeEventListener('popstate', this.popListener);
    this.win.document.removeEventListener('pointerover', this.prefetchListener, true);
    this.win.document.removeEventListener('focusin', this.prefetchListener, true);
  }

  /**
   * Warm a route's page bundle ahead of navigation. Resolves the href against the route table and, for a
   * not-yet-prefetched same-origin match that isn't the current page, hands it to the prefetch handler
   * exactly once. Safe to call repeatedly; unmatched/external hrefs are ignored.
   */
  prefetch(href: string): void {
    if (!this.onPrefetch) return;
    const url = new URL(href, this.win.location.href);
    if (url.origin !== this.win.location.origin) return;
    const key = url.pathname + url.search;
    if (this.prefetched.has(key)) return;
    if (url.pathname === this.win.location.pathname) return; // already here
    const match = matchRoute(this.routes, url.pathname);
    if (!match) return;
    this.prefetched.add(key);
    void Promise.resolve(this.onPrefetch(match, url)).catch(() => this.prefetched.delete(key));
  }

  private onPrefetchEvent(e: Event): void {
    const anchor = (e.target as Element | null)?.closest?.('a') as HTMLAnchorElement | null;
    if (!anchor || !anchor.hasAttribute('data-prefetch') || !this.isEligible(anchor)) return;
    this.prefetch(anchor.href);
  }

  /**
   * Programmatic navigation. A SAME-ORIGIN href that matches a route pushes a History entry and
   * renders it (SPA); one that names a part of the page on screen goes there and keeps the page, as a
   * link to it does; anything else — another origin, or a path no route claims — hands off to a full
   * browser navigation. Returns whether it was handled in-SPA.
   */
  async navigate(href: string): Promise<boolean> {
    const url = new URL(href, this.win.location.href);

    // ANOTHER ORIGIN is another site, whatever its path happens to say. The click path refuses one
    // (see onClick); this one matched on the PATHNAME alone, so `Navigator.Go("https://
    // ui.equantic.tech/docs")` found the local /docs route and rendered it — the reader stayed on
    // this site looking at the wrong page, with the address bar agreeing. A link to a documentation
    // site is exactly the shape that hits it.
    if (url.origin !== this.win.location.origin) {
      this.win.location.assign(href);
      return false;
    }

    if (url.href.includes('#') && this.staysOnPage(url)) {
      // The browser's own move, which takes the focus and `:target` along with the scroll, and answers with
      // the `popstate` a link's click does. From the address as the browser holds it: `/plans?#prices` is this
      // page's to the router and another document to the browser, which would load it.
      this.saveScroll();
      const [here] = this.win.location.href.split('#', 1);
      this.win.location.assign(here + url.href.slice(url.href.indexOf('#')));
      return true;
    }

    const match = matchRoute(this.routes, url.pathname);
    if (!match) {
      this.win.location.assign(href);
      return false;
    }
    await this.goForward(match, url);
    return true;
  }

  /** Register a navigation guard at runtime (consulted before each forward navigation). */
  addGuard(guard: NavigationGuard): void {
    this.guards.push(guard);
  }

  /**
   * A forward navigation. With no guards registered this stays synchronous up to `pushState` (so the URL
   * updates immediately, as callers expect). When guards exist they're consulted first — asynchronously,
   * since a guard may be async — and a cancel leaves the URL untouched while a redirect navigates elsewhere.
   */
  private goForward(match: RouteMatch, url: URL, keepPosition = false): Promise<void> {
    if (this.guards.length === 0) {
      return this.commitForward(match, url, keepPosition);
    }
    return this.goForwardGuarded(match, url, keepPosition);
  }

  private async goForwardGuarded(
    match: RouteMatch,
    url: URL,
    keepPosition: boolean,
  ): Promise<void> {
    const decision = await this.runGuards(match, url);
    if (decision === false) return; // cancelled — leave the URL untouched
    if (typeof decision === 'string') {
      await this.navigate(decision); // redirect
      return;
    }
    return this.commitForward(match, url, keepPosition); // decision === true → allowed
  }

  /**
   * Commit an approved forward navigation: save outgoing scroll, push the entry, render, and start
   * the new page at its top — unless the link asked to KEEP THE READER'S POSITION.
   *
   * Arriving at the top is right for a link that takes you somewhere else, and wrong for one that
   * swaps a panel beside a list you were half-way down. A documentation sidebar is the case that
   * names it: the shell is preserved, a couple of hundred nodes are patched, and then everything
   * jumps to the top — which is indistinguishable, to a reader, from the page having reloaded.
   */
  private commitForward(match: RouteMatch, url: URL, keepPosition = false): Promise<void> {
    const stay: ScrollTarget = { x: this.win.scrollX, y: this.win.scrollY };
    this.saveScroll();
    this.win.history.pushState(null, '', url.pathname + url.search + url.hash);
    // A fragment naming nothing on a page you are ARRIVING at still starts at the top, because a
    // new page does: keeping the last page's offset would be a scroll position that belongs to
    // something the reader is no longer looking at.
    return this.activate(match, url, keepPosition ? stay : startOf(url, 'top'));
  }

  /**
   * Run guards in order against a pending navigation. Returns `true` (allow), `false` (cancel), or a
   * redirect href string. The first guard to cancel or redirect short-circuits the rest.
   */
  private async runGuards(match: RouteMatch, url: URL): Promise<true | false | string> {
    if (this.guards.length === 0) return true;
    const to: PendingNavigation = { match, url };
    const from = new URL(this.win.location.href);
    for (const guard of this.guards) {
      const result = await Promise.resolve(guard(to, from));
      if (result === false) return false;
      if (typeof result === 'string') return result;
    }
    return true;
  }

  /** Whether the URL is the page on screen's, and the browser's address too: no other page is on its way. */
  private staysOnPage(url: URL): boolean {
    const page = pageAddress(url);
    return (
      this.at !== null && page === pageAddress(this.at) && page === pageAddress(this.win.location)
    );
  }

  /** Whether the navigation under way draws the page on screen again, asked for by the app, and has not yet. */
  private redraws(): boolean {
    const { arrival, at } = this;
    return (
      arrival !== null &&
      !arrival.drawn &&
      at !== null &&
      pageAddress(arrival.to) === pageAddress(at)
    );
  }

  /**
   * What `popstate` asks for. The browser fires it for Back and Forward, and for a move to a fragment of the
   * page as well (a link's, the address bar's), and it has already moved the address: the page it leads to is
   * compared with the one on screen, and the same one stays.
   */
  private async dispatch(href: string, state: unknown): Promise<void> {
    const url = new URL(href, this.win.location.href);
    const saved = (state as HistoryScrollState | null)?.eqScroll;
    if (this.staysOnPage(url)) {
      this.stay(url, saved);
      return;
    }
    const match = matchRoute(this.routes, url.pathname);
    if (!match) {
      // The URL has ALREADY moved — the browser did that before telling us — so returning here
      // leaves the reader looking at the previous page under the new address, with nothing on
      // screen to say so. Measured on a live site by traversing back to `/careers/%`: the address
      // bar said one thing and the document was still the other. The click path answers this by
      // letting the browser fetch what it cannot route, and the server has a 404 page; a traversal
      // has no such fallback unless it asks for one, so it asks.
      this.win.location.reload();
      return;
    }
    // A saved position wins: a real back/forward returns the reader where they were, hash or no
    // hash. Only an entry with nothing saved falls through to what the URL asks for — which is the
    // case a FRAGMENT navigation lands in, because the browser pushed that entry rather than
    // commitForward, so it carries no eqScroll of ours.
    await this.activate(match, url, saved ?? startOf(url, 'top'));
  }

  /**
   * Keeps the page on screen and moves its scroll. Nothing navigated, so the document says nothing
   * (`eq:navigate`), and the route and the title are still this page's: the next one says its own when it is
   * drawn.
   */
  private stay(url: URL, saved: ScrollTarget | undefined): void {
    const from = this.at;
    const redrawn = this.redraws();
    this.at = url;
    if (this.arrival && (this.arrival.drawn || redrawn)) {
      // The page is mounting, or is on its way to be drawn again, which the move does not undo: it lands there once
      // it has, and a part it does not hold leaves it at its top.
      this.arrival.to = url;
      this.arrival.scroll = saved ?? startOf(url, 'top');
      if (!redrawn) return;
    } else if (this.arrival) {
      // The reader came back before the next page was drawn: its load is let go. What they came back to never
      // left the screen, and stands where they left it, whatever its entry holds.
      this.navToken++;
      this.arrival = null;
      if (url.href === from?.href) return;
    }
    this.applyScroll(saved ?? startOf(url, 'keep'));
  }

  /**
   * Begins rendering a matched route: stamps a fresh navigation id (so a later navigation supersedes
   * this one), hands off to the host handler with a staleness check, and applies the scroll once it renders
   * (if still current). The route and the title are published as the page is drawn, never while it loads: the
   * page on screen goes on building until then, with its own.
   */
  private async activate(match: RouteMatch, url: URL, scroll: ScrollTarget): Promise<void> {
    const token = ++this.navToken;
    const isCurrent = () => token === this.navToken;
    const arrival: Arrival = { to: url, scroll, drawn: false };
    this.arrival = arrival;
    const drawing = () => {
      if (arrival.drawn) return;
      arrival.drawn = true;
      this.at = arrival.to;
      setCurrentRouteFrom(match, url);
      if (match.title) this.win.document.title = match.title;
    };
    const drew = await Promise.resolve(this.onNavigate(match, url, isCurrent, drawing));
    // A page that sent the reader on as it mounted is what they see while the next one loads: it lands too.
    const overtaken = !isCurrent();
    if (overtaken && !(arrival.drawn && this.arrival?.drawn === false)) return;
    drawing();
    if (drew === false) this.at = null;
    if (!overtaken) this.arrival = null;
    this.applyScroll(arrival.scroll);
    if (overtaken) return;
    // The one navigation signal the DOCUMENT carries — the extension point for anything that is
    // not the framework (analytics installers, most obviously: a SPA navigation is a page view no
    // tag manager can see on its own). Fired only for the navigation that WON: a stale token is a
    // navigation that was overtaken mid-flight, and it was never a page view.
    this.win.document.dispatchEvent(
      new CustomEvent('eq:navigate', {
        detail: { path: url.pathname, search: url.search, title: this.win.document.title },
      }),
    );
  }

  /**
   * Stores the current scroll position on the current History entry, for restoration on back/forward. The entry
   * of a navigation under way takes none: the window is still where the page before it stood, unless it is the
   * same page, on its way to be drawn again.
   */
  private saveScroll(): void {
    if (this.arrival && !this.redraws()) return;
    const state = (this.win.history.state as HistoryScrollState | null) ?? {};
    this.win.history.replaceState(
      { ...state, eqScroll: { x: this.win.scrollX, y: this.win.scrollY } },
      '',
    );
  }

  private applyScroll(scroll: ScrollTarget): void {
    if (scroll === 'top') {
      this.win.scrollTo(0, 0);
      return;
    }
    if ('hash' in scroll) {
      // `scrollIntoView` honours `scroll-margin-top` exactly as a fragment navigation does, so the
      // room a bookmark keeps under pinned chrome stays declarative — the router never learns the
      // header's height, and never has to.
      //
      // A fragment nobody can decode is the same answer as one naming nothing, rather than an
      // exception thrown through a navigation.
      const target = bookmarkTarget(scroll.hash, this.win.document);
      if (target) target.scrollIntoView();
      // `#top` with nothing of that name is the top of the document, as the browser reads it.
      else if (scroll.whenMissing === 'top' || scroll.hash.toLowerCase() === '#top')
        this.win.scrollTo(0, 0);
      return;
    }
    this.win.scrollTo(scroll.x, scroll.y);
  }

  private noteLink(e: MouseEvent): void {
    const anchor = linkAt(e.target as Element | null);
    if (!anchor || !this.isEligible(anchor)) return;
    this.led.set(e, {
      url: new URL(anchor.href, this.win.location.href),
      keepsPosition: anchor.hasAttribute('data-eq-keep-position'),
    });
  }

  private onClick(e: MouseEvent): void {
    if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) {
      return;
    }
    const link = this.led.get(e);
    if (!link) return;

    const { url } = link;
    if (url.origin !== this.win.location.origin) return; // external

    // Hash-only / same-path link (e.g. "#section", "/here#top" while already on /here): the browser moves the
    // scroll and the focus, and its `popstate` keeps the page (see dispatch). Only intercept real path changes.
    // Where the reader stands goes on the entry they leave, or Back over the link has nowhere to return them.
    if (pageAddress(url) === pageAddress(this.win.location)) {
      this.saveScroll();
      return;
    }

    const match = matchRoute(this.routes, url.pathname);
    if (!match) return; // unknown route → let the browser navigate (server fallthrough)

    e.preventDefault();
    // The LINK decides where the new page starts (Link.KeepsPosition → data-eq-keep-position).
    void this.goForward(match, url, link.keepsPosition);
  }

  /** Whether an anchor opts into (rather than out of) SPA interception. */
  private isEligible(a: HTMLAnchorElement): boolean {
    if (!a.getAttribute('href')) return false;
    const target = a.getAttribute('target');
    if (target && target !== '_self') return false;
    if (a.hasAttribute('download')) return false;
    if (a.hasAttribute('data-native')) return false;
    const rel = a.getAttribute('rel');
    if (rel && /(^|\s)external(\s|$)/.test(rel)) return false;
    return true;
  }
}
