import { describe, it, expect, beforeEach, afterEach, vi, type Mock } from 'vitest';
import { matchRoute, matchPattern, type RouteEntry } from './route-table';
import {
  Navigator,
  Router,
  getCurrentRoute,
  type RouteMatch,
  type NavigationGuard,
} from '../index';
import type { NavigateHandler, PrefetchHandler } from './router';

describe('matchPattern / matchRoute', () => {
  const routes: RouteEntry[] = [
    { pattern: '/', page: 'Home' },
    { pattern: '/counter', page: 'Counter' },
    { pattern: '/users/new', page: 'NewUser' },
    { pattern: '/users/{id:int}', page: 'User' },
  ];

  it('matches static routes', () => {
    expect(matchRoute(routes, '/')).toEqual({ page: 'Home', params: {} });
    expect(matchRoute(routes, '/counter')).toEqual({ page: 'Counter', params: {} });
  });

  it('matches literals case-insensitively', () => {
    expect(matchRoute(routes, '/Counter')?.page).toBe('Counter');
  });

  it('captures route parameters (decoded)', () => {
    expect(matchRoute(routes, '/users/42')).toEqual({ page: 'User', params: { id: '42' } });
    expect(matchPattern('/users/{id}', '/users/a%20b')).toEqual({ id: 'a b' });
  });

  it('prefers a static route over a parameterised one', () => {
    expect(matchRoute(routes, '/users/new')?.page).toBe('NewUser');
  });

  /**
   * A path segment is user input, and `decodeURIComponent` throws on a malformed escape. `/users/%`
   * raised a URIError from inside the click handler and the popstate handler alike — a URL nobody
   * can decode now matches no route, which is the answer an unknown path already gets.
   */
  it('treats a malformed escape as no match rather than throwing', () => {
    expect(() => matchPattern('/users/{id}', '/users/%')).not.toThrow();
    expect(matchPattern('/users/{id}', '/users/%')).toBeNull();
    expect(matchRoute(routes, '/users/%')).toBeNull();
    expect(matchRoute(routes, '/users/%E0%A4%A')).toBeNull();
    // A well-formed escape still decodes, so the guard cannot be "give up on percent signs".
    expect(matchPattern('/users/{id}', '/users/a%20b')).toEqual({ id: 'a b' });
  });

  // A captured segment named `__proto__` is swallowed by the setter on a plain `{}` rather than
  // stored, which is why this record is built with no prototype. The RouteValues specs cover their
  // own copy of that guard and would stay green if this one regressed — two fixes, and this is the
  // one nothing was asking about. Follow-up from #137's review.
  it('a captured parameter named __proto__ is captured like any other', () => {
    const captured = matchPattern('/docs/{__proto__}', '/docs/x');

    expect(captured).not.toBeNull();
    expect(Object.prototype.hasOwnProperty.call(captured!, '__proto__')).toBe(true);
    expect(captured!['__proto__']).toBe('x');
  });

  it('returns null for unknown / wrong-arity paths', () => {
    expect(matchRoute(routes, '/missing')).toBeNull();
    expect(matchRoute(routes, '/users/1/extra')).toBeNull();
    expect(matchPattern('/a/{x}', '/a')).toBeNull();
  });

  it('honors inline constraints (:int rejects non-numeric, :guid the shape)', () => {
    const intRoutes: RouteEntry[] = [{ pattern: '/users/{id:int}', page: 'User' }];
    expect(matchRoute(intRoutes, '/users/42')?.params).toEqual({ id: '42' });
    expect(matchRoute(intRoutes, '/users/-7')?.params).toEqual({ id: '-7' });
    expect(matchRoute(intRoutes, '/users/abc')).toBeNull();
    const guidRoutes: RouteEntry[] = [{ pattern: '/t/{id:guid}', page: 'T' }];
    expect(matchRoute(guidRoutes, '/t/123')).toBeNull();
    expect(matchRoute(guidRoutes, '/t/3f2504e0-4f89-41d3-9a0c-0305e82c3301')?.params.id).toBe(
      '3f2504e0-4f89-41d3-9a0c-0305e82c3301',
    );
  });

  it('accepts unknown constraints (server validates)', () => {
    const r: RouteEntry[] = [{ pattern: '/p/{slug:minlength(2)}', page: 'P' }];
    expect(matchRoute(r, '/p/hello')?.params).toEqual({ slug: 'hello' });
  });
});

describe('Router (happy-dom)', () => {
  let onNavigate: Mock<NavigateHandler>;
  let router: Router;
  const routes: RouteEntry[] = [
    { pattern: '/', page: 'Home' },
    { pattern: '/counter', page: 'Counter', title: 'Counter — App' },
    { pattern: '/users/{id}', page: 'User' },
  ];

  beforeEach(() => {
    // Fully reset the happy-dom URL between tests (a prior SPA nav leaves it on another path).
    const hd = (window as unknown as { happyDOM?: { setURL?: (u: string) => void } }).happyDOM;
    if (hd?.setURL) hd.setURL('http://localhost:3000/');
    else window.history.replaceState(null, '', '/');
    document.body.innerHTML = '';
    onNavigate = vi.fn<NavigateHandler>();
    router = new Router({ routes, onNavigate, win: window });
    router.start();
  });

  afterEach(() => router.stop());

  describe('navigate(href) and another origin', () => {
    // `location.assign` is the WINDOW's, shared by every test in this worker — replacing it and
    // walking away makes some later test fail for a reason it has nothing to do with. The whole
    // DESCRIPTOR goes back, not just the value: defineProperty defaults the fields you leave out,
    // so putting back `{ value, configurable }` would pin `writable` and `enumerable` to false for
    // good. Where there was no own descriptor, the override is deleted and the prototype's shows
    // through again.
    const originalAssign = Object.getOwnPropertyDescriptor(window.location, 'assign');
    afterEach(() => {
      if (originalAssign) Object.defineProperty(window.location, 'assign', originalAssign);
      else delete (window.location as unknown as Record<string, unknown>).assign;
    });

    /** The window's own `location.assign`, watched — the router calls it to leave the SPA. */
    function watchAssign() {
      const assign = vi.fn();
      Object.defineProperty(window.location, 'assign', { value: assign, configurable: true });
      return assign;
    }

    it('leaves the site when the href names another origin, even if the PATH matches a route', async () => {
      // The shape the site hit: a documentation link whose path happens to be one of ours. Matching
      // on pathname alone rendered the LOCAL page and kept the reader here, quietly.
      const assign = watchAssign();

      const handled = await router.navigate('https://ui.equantic.tech/counter');

      expect(handled).toBe(false);
      expect(assign).toHaveBeenCalledWith('https://ui.equantic.tech/counter');
      expect(onNavigate).not.toHaveBeenCalled();
    });

    it('still navigates in-SPA for the same origin, spelled absolutely', async () => {
      const assign = watchAssign();

      const handled = await router.navigate('http://localhost:3000/counter');

      expect(handled).toBe(true);
      expect(assign).not.toHaveBeenCalled();
      expect(onNavigate).toHaveBeenCalled();
    });

    it('still navigates in-SPA for a relative href', async () => {
      const assign = watchAssign();

      const handled = await router.navigate('/counter');

      expect(handled).toBe(true);
      expect(assign).not.toHaveBeenCalled();
    });

    it('leaves the site for another origin whose path matches nothing either', async () => {
      const assign = watchAssign();

      await router.navigate('https://example.com/nowhere');

      expect(assign).toHaveBeenCalledWith('https://example.com/nowhere');
    });
  });

  function anchor(attrs: Record<string, string>): HTMLAnchorElement {
    const a = document.createElement('a');
    for (const [k, v] of Object.entries(attrs)) a.setAttribute(k, v);
    a.textContent = 'link';
    document.body.appendChild(a);
    return a;
  }

  function click(a: HTMLElement): MouseEvent {
    const e = new window.MouseEvent('click', { bubbles: true, cancelable: true, button: 0 });
    a.dispatchEvent(e);
    return e;
  }

  it('announces a committed navigation on the document — the analytics extension point', async () => {
    const seen: Array<{ path: string; title: string }> = [];
    const listen = (e: Event) => {
      const detail = (e as CustomEvent<{ path: string; search: string; title: string }>).detail;
      seen.push({ path: detail.path, title: detail.title });
    };
    document.addEventListener('eq:navigate', listen);

    await router.navigate('/counter');

    document.removeEventListener('eq:navigate', listen);
    expect(seen).toEqual([{ path: '/counter', title: 'Counter — App' }]);
  });

  it('intercepts an internal matched link → SPA nav (no reload), pushes history', () => {
    const e = click(anchor({ href: '/counter' }));
    expect(e.defaultPrevented).toBe(true);
    expect(onNavigate).toHaveBeenCalledTimes(1);
    const [match] = onNavigate.mock.calls[0];
    expect(match.page).toBe('Counter');
    expect(window.location.pathname).toBe('/counter');
  });

  it('leaves a link alone whose click a control inside it took (#2747)', () => {
    const link = anchor({ href: '/counter' });
    const button = link.appendChild(document.createElement('button'));
    button.addEventListener('click', (event) => event.preventDefault());

    click(button);
    expect(onNavigate).not.toHaveBeenCalled();
    expect(window.location.pathname).not.toBe('/counter');
  });

  it('follows the link that was clicked, whatever the press around it draws in its place (#2747)', () => {
    const row = document.body.appendChild(document.createElement('div'));
    const link = anchor({ href: '/users/2', 'data-eq-keep-position': '' });
    row.appendChild(link);
    row.addEventListener('click', () => link.setAttribute('href', '/users/3'), { once: true });
    expect(click(link).defaultPrevented).toBe(true);
    expect(window.location.pathname).toBe('/users/2');
  });

  it('leaves a link alone whose click is on a box the browser ticks, and follows it from any other field (#2747)', () => {
    const link = anchor({ href: '/users/5' });
    // The tests' DOM opens a link as the click passes it, before the router hears the click: here it only passes.
    link.dispatchEvent = HTMLElement.prototype.dispatchEvent;
    link.innerHTML = '<input type="checkbox"><input type="file"><input type="text">';
    const [box, file, text] = link.querySelectorAll('input');

    expect(click(box).defaultPrevented).toBe(false);
    expect(click(file).defaultPrevented).toBe(false);
    expect(onNavigate).not.toHaveBeenCalled();
    expect(click(text).defaultPrevented).toBe(true);
    expect(onNavigate).toHaveBeenCalledOnce();
  });

  it('passes captured params to the navigation handler', () => {
    click(anchor({ href: '/users/7' }));
    const [match] = onNavigate.mock.calls[0];
    expect(match.page).toBe('User');
    expect(match.params).toEqual({ id: '7' });
  });

  it('ignores unknown routes (lets the browser/server handle it)', () => {
    const e = click(anchor({ href: '/not-a-route' }));
    expect(e.defaultPrevented).toBe(false);
    expect(onNavigate).not.toHaveBeenCalled();
  });

  it('ignores SPA-ineligible links (target, download, rel=external, data-native)', () => {
    expect(click(anchor({ href: '/counter', target: '_blank' })).defaultPrevented).toBe(false);
    expect(click(anchor({ href: '/counter', download: '' })).defaultPrevented).toBe(false);
    expect(click(anchor({ href: '/counter', rel: 'external' })).defaultPrevented).toBe(false);
    expect(click(anchor({ href: '/counter', 'data-native': '' })).defaultPrevented).toBe(false);
    expect(onNavigate).not.toHaveBeenCalled();
  });

  it('ignores hash-only / same-path links (lets the browser scroll, no re-mount)', () => {
    const hd = (window as unknown as { happyDOM?: { setURL?: (u: string) => void } }).happyDOM;
    if (hd?.setURL) hd.setURL('http://localhost:3000/counter');
    else window.history.replaceState(null, '', '/counter');
    // A pure hash link and a same-path link with a hash, while already on /counter.
    expect(click(anchor({ href: '#section' })).defaultPrevented).toBe(false);
    expect(click(anchor({ href: '/counter#top' })).defaultPrevented).toBe(false);
    expect(onNavigate).not.toHaveBeenCalled();
  });

  it('ignores modified clicks (ctrl/meta/shift/alt, non-left button)', () => {
    const a = anchor({ href: '/counter' });
    const e = new window.MouseEvent('click', {
      bubbles: true,
      cancelable: true,
      button: 0,
      metaKey: true,
    });
    a.dispatchEvent(e);
    expect(e.defaultPrevented).toBe(false);
    expect(onNavigate).not.toHaveBeenCalled();
  });

  it('programmatic navigate() pushes history and renders a matched route', async () => {
    const handled = await router.navigate('/users/9');
    expect(handled).toBe(true);
    expect(window.location.pathname).toBe('/users/9');
    expect(onNavigate).toHaveBeenCalledTimes(1);
  });

  it('re-renders the current URL on popstate (back/forward)', async () => {
    window.history.pushState(null, '', '/counter');
    onNavigate.mockClear();
    window.dispatchEvent(new window.PopStateEvent('popstate'));
    // microtask: the handler awaits onNavigate
    await Promise.resolve();
    expect(onNavigate).toHaveBeenCalledTimes(1);
    const [match] = onNavigate.mock.calls[0];
    expect(match.page).toBe('Counter');
  });

  it('updates document.title from the matched route', async () => {
    await router.navigate('/counter');
    expect(document.title).toBe('Counter — App');
  });

  it('race-guard: a superseded navigation is told it is no longer current', () => {
    const seen: Array<{ page: string; isCurrent: () => boolean }> = [];
    const r = new Router({
      routes,
      win: window,
      onNavigate: (m, _u, isCurrent) => {
        // never resolves — both navigations stay in flight
        seen.push({ page: m.page, isCurrent });
        return new Promise<void>(() => {});
      },
    });
    r.start();
    void r.navigate('/counter'); // first (slower)
    void r.navigate('/users/5'); // second (newer) supersedes it
    r.stop();
    expect(seen).toHaveLength(2);
    expect(seen[0].isCurrent()).toBe(false); // first is stale
    expect(seen[1].isCurrent()).toBe(true); // second is current
  });

  it('publishes route params and query to the current route (context.Route)', async () => {
    await router.navigate('/users/9?tab=info');
    expect(getCurrentRoute().param('id')).toBe('9');
    expect(getCurrentRoute().query('tab')).toBe('info');
    // NULL, not undefined: the route is `RouteValues` on both sides of the seam now, and the C#
    // `Param` answers `null`. A twin that says `undefined` where its subject says `null` is a twin
    // a page can tell apart with `=== null`.
    expect(getCurrentRoute().param('missing')).toBeNull();
  });

  it('resets scroll to top on a forward navigation', async () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    await router.navigate('/counter');
    expect(scrollTo).toHaveBeenCalledWith(0, 0);
    scrollTo.mockRestore();
  });

  /**
   * A link may ask to KEEP THE READER'S POSITION. Arriving at the top is right for a link that takes
   * you somewhere else, and wrong for one that swaps a panel beside a list you were half-way down —
   * a documentation sidebar being the case that names it. The shell survives the navigation either
   * way; what changes is whether the reader loses their place in it.
   */
  it('keeps the position when the link asked to', async () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    Object.defineProperty(window, 'scrollY', { value: 640, configurable: true });

    const a = anchor({ href: '/counter', 'data-eq-keep-position': '' });
    a.click();
    await Promise.resolve();
    await Promise.resolve();

    expect(scrollTo).toHaveBeenCalledWith(0, 640);
    expect(scrollTo).not.toHaveBeenCalledWith(0, 0);
    scrollTo.mockRestore();
  });

  /**
   * THE DEFECT THAT MADE `Bookmark` USELESS on a hydrated page. Chrome fires `popstate` for a
   * same-document fragment navigation, so the `#section` click the router deliberately steps aside
   * for comes back through `dispatch` a moment later. That entry was pushed by the BROWSER, so it
   * carries none of our saved position, and the old default sent the page to the top — undoing the
   * in-page scroll the router had just declined to intercept.
   */
  it('honours the fragment on a popstate the browser pushed, instead of going to the top', async () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    const target = document.createElement('div');
    target.id = 'rights';
    const scrollIntoView = vi.fn();
    target.scrollIntoView = scrollIntoView;
    document.body.appendChild(target);

    window.history.pushState(null, '', '/counter#rights');
    window.dispatchEvent(new window.PopStateEvent('popstate'));
    await Promise.resolve();
    await Promise.resolve();

    expect(scrollIntoView).toHaveBeenCalled();
    expect(scrollTo).not.toHaveBeenCalledWith(0, 0);
    scrollTo.mockRestore();
    target.remove();
  });

  /** A real back/forward returns the reader where they were, hash or no hash. */
  it('prefers a saved position over the fragment on a genuine traversal', async () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    const target = document.createElement('div');
    target.id = 'rights';
    const scrollIntoView = vi.fn();
    target.scrollIntoView = scrollIntoView;
    document.body.appendChild(target);

    window.history.pushState({ eqScroll: { x: 0, y: 900 } }, '', '/counter#rights');
    // The listener reads the EVENT's state, which is what a browser hands it on a traversal.
    window.dispatchEvent(
      new window.PopStateEvent('popstate', { state: { eqScroll: { x: 0, y: 900 } } }),
    );
    await Promise.resolve();
    await Promise.resolve();

    expect(scrollTo).toHaveBeenCalledWith(0, 900);
    expect(scrollIntoView).not.toHaveBeenCalled();
    scrollTo.mockRestore();
    target.remove();
  });

  /** And the forward half, which was wrong the same way: `/guide#install` ignored its fragment. */
  it('honours the fragment on a forward navigation to another page', async () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    const target = document.createElement('div');
    target.id = 'install';
    const scrollIntoView = vi.fn();
    target.scrollIntoView = scrollIntoView;
    document.body.appendChild(target);

    await router.navigate('/counter#install');

    expect(scrollIntoView).toHaveBeenCalled();
    expect(scrollTo).not.toHaveBeenCalledWith(0, 0);
    scrollTo.mockRestore();
    target.remove();
  });

  /**
   * Arriving at ANOTHER page still starts at the top when its fragment names nothing — a new page
   * does, and keeping the last one's offset would be a position belonging to something the reader
   * is no longer looking at. The opposite of the traversal rule below, and the two are not the same
   * question: one changed the document, the other did not.
   */
  it('starts a forward navigation at the top when its fragment names no element', async () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => {});

    await router.navigate('/counter#nothing-here');

    expect(scrollTo).toHaveBeenCalledWith(0, 0);
    scrollTo.mockRestore();
  });

  describe('within the page on screen (#3145)', () => {
    let scrollTo: Mock<typeof window.scrollTo>;
    let scrolledTo: Mock<() => void>;
    let announced: Mock<() => void>;

    /** The address the browser reached, and the event it fires once it has. */
    const reached = async (href: string, state: unknown = null) => {
      window.history.pushState(state, '', href);
      window.dispatchEvent(new window.PopStateEvent('popstate', { state }));
      await Promise.resolve();
      await Promise.resolve();
    };
    const scrolled = (y: number) =>
      Object.defineProperty(window, 'scrollY', { value: y, configurable: true });

    beforeEach(async () => {
      scrollTo = vi
        .spyOn(window, 'scrollTo')
        .mockImplementation(() => {}) as unknown as typeof scrollTo;
      const part = document.createElement('div');
      part.id = 'part';
      scrolledTo = vi.fn();
      part.scrollIntoView = scrolledTo;
      document.body.appendChild(part);
      await router.navigate('/counter');
      onNavigate.mockClear();
      scrollTo.mockClear();
      announced = vi.fn();
      document.addEventListener('eq:navigate', announced);
    });

    afterEach(() => {
      scrollTo.mockRestore();
      document.removeEventListener('eq:navigate', announced);
      scrolled(0);
    });

    it('a popstate for a part of the page goes there and keeps the page', async () => {
      await reached('/counter#part');

      expect(scrolledTo).toHaveBeenCalledTimes(1);
      expect(onNavigate).not.toHaveBeenCalled();
      expect(announced).not.toHaveBeenCalled();
    });

    it('Back over a link to a part returns the reader where they pressed it', async () => {
      const kept = vi.spyOn(window.history, 'replaceState');
      scrolled(700);
      click(anchor({ href: '#part' }));
      expect(kept).toHaveBeenCalledExactlyOnceWith({ eqScroll: { x: 0, y: 700 } }, '');
      kept.mockRestore();

      await reached('/counter#part');
      await reached('/counter', { eqScroll: { x: 0, y: 700 } });

      expect(scrollTo).toHaveBeenCalledExactlyOnceWith(0, 700);
      expect(onNavigate).not.toHaveBeenCalled();
    });

    it('an address whose query differs is another page', async () => {
      await reached('/counter?from=5#part');

      expect(onNavigate).toHaveBeenCalledTimes(1);
      expect(announced).toHaveBeenCalledTimes(1);
      // …and it is the page on screen from there.
      await reached('/counter?from=5');
      expect(onNavigate).toHaveBeenCalledTimes(1);
      await reached('/counter');
      expect(onNavigate).toHaveBeenCalledTimes(2);
    });

    it('leaves the position when the fragment names nothing on it', async () => {
      await reached('/counter#nothing-here');

      expect(scrollTo).not.toHaveBeenCalled();
    });

    it('goes to the top of the page for #top, which names no element', async () => {
      await reached('/counter#top');

      expect(scrollTo).toHaveBeenCalledExactlyOnceWith(0, 0);
    });

    it('Back before the next page is drawn lets its load go and keeps the page', async () => {
      const said = document.title;
      const own = getCurrentRoute();
      let asked!: () => boolean;
      let loaded!: () => void;
      onNavigate.mockImplementationOnce((_match, _url, isCurrent) => {
        asked = isCurrent;
        return new Promise<void>((resolve) => (loaded = resolve));
      });
      void router.navigate('/users/7');
      // The page on screen may build while the next one loads: it reads its own route, and its menu its own place.
      expect(getCurrentRoute()).toBe(own);
      expect(Navigator.of(null).location).toBe('/counter');
      expect(document.title).toBe(said);

      // Its entry holds an older place, or none: the page never left, and stands where it stands.
      await reached('/counter', { eqScroll: { x: 0, y: 40 } });
      loaded();
      await Promise.resolve();
      await Promise.resolve();

      expect(asked(), 'the page still loading is not drawn').toBe(false);
      expect(onNavigate).toHaveBeenCalledTimes(1);
      expect(getCurrentRoute()).toBe(own);
      expect(document.title).toBe(said);
      expect(scrollTo).not.toHaveBeenCalled();
      expect(announced).not.toHaveBeenCalled();
    });

    it('Back past the entry it was left at, before the next page is drawn, goes to that place', async () => {
      await reached('/counter#part');
      onNavigate.mockImplementationOnce(() => new Promise<void>(() => {}));
      void router.navigate('/users/7');

      await reached('/counter', { eqScroll: { x: 0, y: 700 } });

      expect(scrollTo).toHaveBeenCalledExactlyOnceWith(0, 700);
      expect(onNavigate).toHaveBeenCalledTimes(1);
    });

    it('the entry of a page still loading takes no position of the page on screen', () => {
      onNavigate.mockImplementationOnce(() => new Promise<void>(() => {}));
      void router.navigate('/users/7');

      const kept = vi.spyOn(window.history, 'replaceState');
      scrolled(700);
      click(anchor({ href: '#part' }));

      expect(kept).not.toHaveBeenCalled();
      kept.mockRestore();
    });

    it('code that goes to a part of the page leaves the move to the browser, and keeps the page', async () => {
      const assign = vi.spyOn(window.location, 'assign').mockImplementation(() => {});
      scrolled(700);

      expect(await router.navigate('#part')).toBe(true);

      expect(assign).toHaveBeenCalledExactlyOnceWith('http://localhost:3000/counter#part');
      expect(window.history.state).toEqual({ eqScroll: { x: 0, y: 700 } });
      expect(onNavigate).not.toHaveBeenCalled();
      assign.mockRestore();
    });

    it('an empty query is the page on screen, which the browser is never asked to load', async () => {
      const assign = vi.spyOn(window.location, 'assign').mockImplementation(() => {});

      expect(await router.navigate('/counter?#part')).toBe(true);

      expect(assign).toHaveBeenCalledExactlyOnceWith('http://localhost:3000/counter#part');
      assign.mockRestore();
    });

    it('a move within a page the app asked to draw again goes there, and the page is still drawn', async () => {
      let asked!: () => boolean;
      let loaded!: () => void;
      onNavigate.mockImplementationOnce((_match, _url, isCurrent) => {
        asked = isCurrent;
        return new Promise<void>((resolve) => (loaded = resolve));
      });
      const redraw = router.navigate('/counter');
      const kept = vi.spyOn(window.history, 'replaceState');
      scrolled(700);
      click(anchor({ href: '#part' }));
      expect(kept, 'what is on screen is the page of this entry').toHaveBeenCalledExactlyOnceWith(
        { eqScroll: { x: 0, y: 700 } },
        '',
      );
      kept.mockRestore();

      await reached('/counter#part');
      expect(scrolledTo).toHaveBeenCalledTimes(1);
      expect(asked(), 'the load goes on').toBe(true);
      loaded();
      await redraw;

      expect(announced).toHaveBeenCalledTimes(1);
      expect(scrolledTo, 'the page drawn again stands at the part').toHaveBeenCalledTimes(2);
      expect(scrollTo).not.toHaveBeenCalled();
    });

    it('a page that did not come is asked for again by a move within it', async () => {
      onNavigate.mockImplementationOnce(() => Promise.resolve(false));
      await router.navigate('/users/7');

      await reached('/users/7#part');
      expect(onNavigate).toHaveBeenCalledTimes(2);

      await reached('/users/7');
      expect(onNavigate, 'it came, and stays').toHaveBeenCalledTimes(2);
    });

    it('a page that sends the reader on as it mounts stands at its own top while the next one loads', async () => {
      scrolled(900);
      onNavigate.mockImplementationOnce(async (_match, _url, _isCurrent, drawing) => {
        await Promise.resolve();
        drawing();
        onNavigate.mockImplementationOnce(() => new Promise<void>(() => {}));
        void router.navigate('/users/7?all=1');
      });
      await router.navigate('/users/7');

      expect(scrollTo).toHaveBeenCalledExactlyOnceWith(0, 0);
      expect(announced, 'overtaken, it was no page view').not.toHaveBeenCalled();

      await reached('/users/7');
      expect(onNavigate, 'Back keeps it').toHaveBeenCalledTimes(2);
      expect(scrollTo).toHaveBeenCalledTimes(1);
    });

    describe('a page that goes to a part of itself as it mounts', () => {
      /** Opens `/users/7` from a page scrolled to 900, and answers what was written on its entry. */
      const opened = async (holdsThePart: boolean) => {
        const assign = vi.spyOn(window.location, 'assign').mockImplementation((href) => {
          window.history.pushState(null, '', href);
          window.dispatchEvent(new window.PopStateEvent('popstate', { state: null }));
        });
        scrolled(900);
        let entry: unknown;
        onNavigate.mockImplementation(async (_match, _url, _isCurrent, drawing) => {
          await Promise.resolve();
          drawing();
          // The part is not in the document yet: the page is mounting.
          const part = document.getElementById('part')!;
          part.remove();
          const kept = vi.spyOn(window.history, 'replaceState');
          void router.navigate('#part');
          entry = kept.mock.calls;
          kept.mockRestore();
          await Promise.resolve();
          if (holdsThePart) document.body.appendChild(part);
        });
        await router.navigate('/users/7');
        assign.mockRestore();
        return entry;
      };

      it('is drawn once, and lands there', async () => {
        await opened(true);

        expect(onNavigate).toHaveBeenCalledTimes(1);
        expect(getCurrentRoute().param('id')).toBe('7');
        expect(scrolledTo).toHaveBeenCalledTimes(1);
        expect(scrollTo, 'the top the navigation would have started at').not.toHaveBeenCalled();
        expect(announced).toHaveBeenCalledTimes(1);
      });

      it('writes no place of the page before it on its entry', async () => {
        expect(await opened(true)).toEqual([]);
      });

      it('starts at its top when it holds no such part', async () => {
        await opened(false);

        expect(scrolledTo).not.toHaveBeenCalled();
        expect(scrollTo).toHaveBeenCalledExactlyOnceWith(0, 0);
      });
    });
  });

  /**
   * A traversal to a URL the router cannot match leaves the reader on the previous page under the
   * new address — the browser moved the URL before telling us, and returning silently means the
   * document and the address bar disagree with nothing on screen to say so. Measured live on
   * `/careers/%`: the title was still the previous document's. The click path already defers to the
   * browser for what it cannot route, and the server has a 404 page; a traversal asks for the same.
   */
  it('lets the server answer a traversal it cannot route, instead of leaving a stale page', async () => {
    const reload = vi.spyOn(window.location, 'reload').mockImplementation(() => {});
    try {
      window.history.pushState(null, '', '/no-such-route');
      window.dispatchEvent(new window.PopStateEvent('popstate'));
      await Promise.resolve();
      await Promise.resolve();

      expect(reload).toHaveBeenCalled();
      expect(onNavigate).not.toHaveBeenCalled();
    } finally {
      reload.mockRestore();
      window.history.replaceState(null, '', '/');
    }
  });

  it('sets manual scroll restoration when supported', () => {
    if ('scrollRestoration' in window.history) {
      expect(window.history.scrollRestoration).toBe('manual');
    }
  });

  it('stop() detaches the listeners', () => {
    router.stop();
    click(anchor({ href: '/counter' }));
    expect(onNavigate).not.toHaveBeenCalled();
  });
});

describe('Router prefetch (happy-dom)', () => {
  let onPrefetch: Mock<PrefetchHandler>;
  let router: Router;
  const routes: RouteEntry[] = [
    { pattern: '/', page: 'Home' },
    { pattern: '/counter', page: 'Counter' },
  ];

  beforeEach(() => {
    const hd = (window as unknown as { happyDOM?: { setURL?: (u: string) => void } }).happyDOM;
    if (hd?.setURL) hd.setURL('http://localhost:3000/');
    else window.history.replaceState(null, '', '/');
    document.body.innerHTML = '';
    onPrefetch = vi.fn<PrefetchHandler>();
    router = new Router({ routes, onNavigate: vi.fn<NavigateHandler>(), onPrefetch, win: window });
    router.start();
  });

  afterEach(() => router.stop());

  function link(href: string, attrs: Record<string, string> = {}): HTMLAnchorElement {
    const a = document.createElement('a');
    a.setAttribute('href', href);
    for (const [k, v] of Object.entries(attrs)) a.setAttribute(k, v);
    a.textContent = 'link';
    document.body.appendChild(a);
    return a;
  }

  const hover = (a: HTMLAnchorElement) =>
    a.dispatchEvent(new window.Event('pointerover', { bubbles: true }));

  it('prefetches a matched data-prefetch link on hover (once, then deduped)', () => {
    const a = link('/counter', { 'data-prefetch': 'true' });
    hover(a);
    hover(a);
    expect(onPrefetch).toHaveBeenCalledTimes(1);
    const [match] = onPrefetch.mock.calls[0];
    expect(match.page).toBe('Counter');
  });

  it('ignores links without data-prefetch', () => {
    hover(link('/counter'));
    expect(onPrefetch).not.toHaveBeenCalled();
  });

  it('ignores unknown routes, the current page, and external origins', () => {
    hover(link('/missing', { 'data-prefetch': 'true' }));
    hover(link('/', { 'data-prefetch': 'true' })); // already here
    hover(link('https://example.com/counter', { 'data-prefetch': 'true' }));
    expect(onPrefetch).not.toHaveBeenCalled();
  });

  it('prefetch() is also callable programmatically and respects dedup', () => {
    router.prefetch('/counter');
    router.prefetch('/counter');
    expect(onPrefetch).toHaveBeenCalledTimes(1);
  });

  it('does not prefetch after stop()', () => {
    router.stop();
    hover(link('/counter', { 'data-prefetch': 'true' }));
    expect(onPrefetch).not.toHaveBeenCalled();
  });
});

describe('Router guards (happy-dom)', () => {
  let onNavigate: Mock<NavigateHandler>;
  const routes: RouteEntry[] = [
    { pattern: '/', page: 'Home' },
    { pattern: '/admin', page: 'Admin' },
    { pattern: '/login', page: 'Login' },
  ];

  function makeRouter(guards: NavigationGuard[]): Router {
    const r = new Router({ routes, onNavigate, guards, win: window });
    r.start();
    return r;
  }

  beforeEach(() => {
    const hd = (window as unknown as { happyDOM?: { setURL?: (u: string) => void } }).happyDOM;
    if (hd?.setURL) hd.setURL('http://localhost:3000/');
    else window.history.replaceState(null, '', '/');
    document.body.innerHTML = '';
    onNavigate = vi.fn<NavigateHandler>();
  });

  it('allows navigation when guards return true/undefined', async () => {
    const r = makeRouter([() => true, () => undefined]);
    await r.navigate('/admin');
    expect(onNavigate).toHaveBeenCalledTimes(1);
    expect(window.location.pathname).toBe('/admin');
    r.stop();
  });

  it('cancels navigation (URL unchanged, page not rendered) when a guard returns false', async () => {
    const r = makeRouter([() => false]);
    await r.navigate('/admin');
    expect(onNavigate).not.toHaveBeenCalled();
    expect(window.location.pathname).toBe('/'); // stayed put
    r.stop();
  });

  it('redirects when a guard returns an href, landing on the redirect target', async () => {
    const seen: string[] = [];
    const r = makeRouter([
      (to) => {
        seen.push(to.match.page);
        return to.match.page === 'Admin' ? '/login' : true;
      },
    ]);
    await r.navigate('/admin');
    expect(window.location.pathname).toBe('/login');
    const pages = onNavigate.mock.calls.map((c) => (c[0] as RouteMatch).page);
    expect(pages).toEqual(['Login']); // Admin was blocked; only Login rendered
    expect(seen).toEqual(['Admin', 'Login']); // guard ran for both, allowed Login
    r.stop();
  });

  it('passes the pending target and current location to the guard', async () => {
    const calls: Array<{ to: string; from: string }> = [];
    const r = makeRouter([
      (to, from) => {
        calls.push({ to: to.url.pathname, from: from.pathname });
        return true;
      },
    ]);
    await r.navigate('/admin');
    expect(calls).toEqual([{ to: '/admin', from: '/' }]);
    r.stop();
  });

  it('addGuard registers a guard at runtime', async () => {
    const r = makeRouter([]);
    r.addGuard(() => false);
    await r.navigate('/admin');
    expect(onNavigate).not.toHaveBeenCalled();
    r.stop();
  });

  it('blocks a guarded link click (first guard to cancel wins)', async () => {
    const r = makeRouter([() => true, () => false]);
    const a = document.createElement('a');
    a.setAttribute('href', '/admin');
    document.body.appendChild(a);
    a.dispatchEvent(new window.MouseEvent('click', { bubbles: true, cancelable: true, button: 0 }));
    await Promise.resolve();
    await Promise.resolve();
    expect(onNavigate).not.toHaveBeenCalled();
    expect(window.location.pathname).toBe('/');
    r.stop();
  });
});
