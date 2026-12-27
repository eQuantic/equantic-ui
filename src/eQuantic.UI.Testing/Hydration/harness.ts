/**
 * A served page, drawn as a browser draws it, for a .NET test (#1775): `HydrationAssert` starts this
 * with the embedded bun the app was built with, and reads what it prints.
 *
 * The document is fetched from the app's server and parsed into happy-dom, the DOM the runtime's own tests
 * run in, registered as this process's globals the way Vitest's happy-dom environment registers it. Its
 * classic scripts run (the page's configuration, its culture, its server data), then its module scripts:
 * the runtime, the boot and the page's module, loaded by bun's own ES modules from the same server through
 * a plugin, with the import map applied as a browser applies it. Hydration then adopts the server's markup.
 * A classic script the page links from its own server (the data of a theme the runtime does not carry) runs in its
 * place among them, and a stylesheet the page links (the shell's, #2283) is loaded by the DOM as a browser loads it.
 * happy-dom's own module loader is not used: it parses modules itself, and the runtime's bundle is beyond it.
 * A frame the page draws gets a window at its address with an empty document, and nothing is fetched for it.
 *
 * The browser may hold cookies (#2102): the page is asked for with them, each redirect is followed here so a cookie
 * it sets reaches the next request, and the window's own jar is given them all before the page's scripts run, so the
 * page's requests (its server actions) carry them and a script reads only what a browser would let it.
 *
 * Once the boot has written what hydration did (`window.__EQ_HYDRATION__`) and what runs right after it has
 * run, this prints one JSON object: the address, that record (null when the boot never wrote one), and
 * everything the page said in its console. It judges nothing: the .NET side does.
 *
 * Arguments: the page's address, the time to wait for the boot in milliseconds, the window's width, the
 * cookies the browser holds for the page's origin as one JSON object of names and values, and what the browser
 * reports for `prefers-reduced-motion` (`reduce` or `no-preference`, #499).
 */
import { CookieSameSiteEnum, GlobalWindow } from 'happy-dom';
import WindowBrowserContext from 'happy-dom/lib/window/WindowBrowserContext.js';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { unlink } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';

type Level = 'log' | 'info' | 'warn' | 'error';

const [
  address, timeoutText = '30000', widthText = '1280', cookiesText = '{}', motionText = 'no-preference', schemeText = 'light',
] = process.argv.slice(2);
if (!address) {
  process.stderr.write('usage: harness <address> [timeout ms] [width] [cookies as JSON] [reduce|no-preference] [light|dark]\n');
  process.exit(2);
}

const said: { level: Level; text: string }[] = [];

function text(part: unknown): string {
  if (typeof part === 'string') return part;
  // An error of the page's realm need not be an Error of this one, so it is read by its shape.
  if (part !== null && typeof part === 'object' && 'message' in part) {
    const error = part as { name?: string; message?: string; stack?: string };
    return error.stack ?? `${error.name ?? 'Error'}: ${error.message}`;
  }
  try {
    return JSON.stringify(part);
  } catch {
    return String(part);
  }
}

function say(level: Level, parts: unknown[]): void {
  said.push({ level, text: parts.map(text).join(' ') });
}

// What the page says is kept, never printed: this process's output is the report alone.
const recorder = {
  log: (...parts: unknown[]) => say('log', parts),
  info: (...parts: unknown[]) => say('info', parts),
  debug: (...parts: unknown[]) => say('log', parts),
  warn: (...parts: unknown[]) => say('warn', parts),
  error: (...parts: unknown[]) => say('error', parts),
  trace: (...parts: unknown[]) => say('log', parts),
  group: () => {},
  groupCollapsed: () => {},
  groupEnd: () => {},
  table: (...parts: unknown[]) => say('log', parts),
  dir: (...parts: unknown[]) => say('log', parts),
  assert: (condition: unknown, ...parts: unknown[]) => {
    if (!condition) say('error', ['Assertion failed:', ...parts]);
  },
  count: () => {},
  time: () => {},
  timeEnd: () => {},
};
Object.defineProperty(globalThis, 'console', { value: recorder, configurable: true, writable: true });
process.on('uncaughtException', (error) => say('error', [error]));
process.on('unhandledRejection', (reason) => say('error', [reason]));

let page = address;

/** Prints the report and exits once it is written: a pipe's write may still be pending when it returns. */
function report(record: unknown, html: string | null = null): Promise<never> {
  return new Promise<never>(() => {
    process.stdout.write(JSON.stringify({ address: page, record, html, console: said }), () => process.exit(0));
  });
}

const fetchFromServer = globalThis.fetch;
let origin = new URL(address).origin;

// ---- the cookies ---------------------------------------------------------------------------------

/** A cookie as a browser's jar keeps it: what it sends, under which path, until when, and whether a script may read it. */
interface Cookie {
  name: string;
  value: string;
  path: string;
  expires: number | null;
  httpOnly: boolean;
  secure: boolean;
  sameSite: string | null;
}

/** The jar, one per origin, as a browser keeps a host's cookies apart. A `Domain` attribute is not honoured: every
 *  cookie is the host's own, which is what a test's single server sets. */
const jar = new Map<string, Map<string, Cookie>>();

function keep(at: string, cookie: Cookie): void {
  const cookies = jar.get(at) ?? new Map<string, Cookie>();
  jar.set(at, cookies);
  const key = `${cookie.name}\n${cookie.path}`;
  if (cookie.expires !== null && cookie.expires <= Date.now()) cookies.delete(key);
  else cookies.set(key, cookie);
}

/** The path a cookie set with none is kept under: the response's directory (RFC 6265, 5.1.4). */
function defaultPath(url: URL): string {
  const last = url.pathname.lastIndexOf('/');
  return last <= 0 ? '/' : url.pathname.slice(0, last);
}

/** A `Set-Cookie` header read as RFC 6265 reads it (5.2), for the address that answered with it. */
function parsed(header: string, url: URL): Cookie | null {
  const [pair, ...attributes] = header.split(';');
  const equals = pair.indexOf('=');
  if (equals <= 0) return null;
  const cookie: Cookie = {
    name: pair.slice(0, equals).trim(),
    value: pair.slice(equals + 1).trim(),
    path: defaultPath(url),
    expires: null,
    httpOnly: false,
    secure: false,
    sameSite: null,
  };
  let maxAge: number | null = null;
  for (const attribute of attributes) {
    const at = attribute.indexOf('=');
    const name = (at < 0 ? attribute : attribute.slice(0, at)).trim().toLowerCase();
    const value = at < 0 ? '' : attribute.slice(at + 1).trim();
    if (name === 'path' && value.startsWith('/')) cookie.path = value;
    else if (name === 'max-age' && /^-?\d+$/.test(value)) maxAge = Number(value);
    else if (name === 'expires' && !Number.isNaN(Date.parse(value))) cookie.expires = Date.parse(value);
    else if (name === 'httponly') cookie.httpOnly = true;
    else if (name === 'secure') cookie.secure = true;
    else if (name === 'samesite') cookie.sameSite = value;
  }
  // Max-Age wins over Expires, and a Max-Age of zero or less takes the cookie away.
  if (maxAge !== null) cookie.expires = maxAge <= 0 ? 0 : Date.now() + maxAge * 1000;
  return cookie;
}

/** Whether a cookie kept under `cookiePath` is sent to `path` (RFC 6265, 5.1.4). */
function pathMatches(cookiePath: string, path: string): boolean {
  return path === cookiePath
    || (path.startsWith(cookiePath) && (cookiePath.endsWith('/') || path[cookiePath.length] === '/'));
}

/** Whether a browser treats `url` as a trustworthy origin, where it sends a Secure cookie: https, or the loopback by
 *  any of its names (127.0.0.0/8, [::1], localhost), which is where a test serves the app. */
function trustworthy(url: URL): boolean {
  const host = url.hostname;
  return url.protocol === 'https:' || host === 'localhost' || host.endsWith('.localhost') || host === '[::1]'
    || /^127\.\d{1,3}\.\d{1,3}\.\d{1,3}$/.test(host);
}

/** The `Cookie` header a browser sends to `url` from the jar, the longer paths first; empty when it sends none. */
function cookieHeader(url: URL): string {
  return [...(jar.get(url.origin)?.values() ?? [])]
    .filter((cookie) => (cookie.expires === null || cookie.expires > Date.now()) && pathMatches(cookie.path, url.pathname)
      && (!cookie.secure || trustworthy(url)))
    .sort((one, other) => other.path.length - one.path.length)
    .map((cookie) => `${cookie.name}=${cookie.value}`)
    .join('; ');
}

/** The headers of a request to `url`: the jar's cookies, when it holds any for it. */
function requestHeaders(url: URL): Record<string, string> {
  const cookie = cookieHeader(url);
  return cookie ? { cookie } : {};
}

let given: Record<string, string> = {};
try {
  given = JSON.parse(cookiesText) as Record<string, string>;
} catch (error) {
  say('error', ['The cookies are not JSON:', error]);
  await report(null);
}
for (const [name, value] of Object.entries(given)) {
  keep(origin, { name, value, path: '/', expires: null, httpOnly: false, secure: false, sameSite: null });
}

/** Asks for `url` as a browser does: with the jar's cookies, keeping what each answer sets, and following each redirect
 *  itself, so a cookie set on the way reaches the next request. Answers the last response and where it was served. */
async function load(url: string): Promise<{ response: Response; served: string } | unknown> {
  let at = new URL(url);
  for (let hop = 0; hop <= 20; hop++) {
    let response: Response;
    try {
      response = await fetchFromServer(at.href, { headers: requestHeaders(at), redirect: 'manual' });
    } catch (error) {
      return error;
    }
    for (const header of response.headers.getSetCookie()) {
      const cookie = parsed(header, at);
      if (cookie) keep(at.origin, cookie);
    }
    const next = response.headers.get('location');
    if (response.status < 300 || response.status >= 400 || !next) return { response, served: at.href };
    at = new URL(next, at);
  }
  return new Error(`${url} redirected more than 20 times`);
}

const loaded = await load(address);
const served = loaded !== null && typeof loaded === 'object' && 'response' in loaded ? loaded as { response: Response; served: string } : null;
if (!served || !served.response.ok) {
  say('error', [`The page did not load: ${served ? `HTTP ${served.response.status}` : text(loaded)}`]);
  await report(null);
}
// Where the page was served from, after any redirect (a culture's prefix, say): the window stands there.
page = served!.served;
origin = new URL(page).origin;
const html = await served!.response.text();

// ---- the window, as this process's globals -------------------------------------------------------

// A frame the page draws is a frame with a window, as a browser's is, standing at its address with an empty
// document: happy-dom gives a frame its window only once it is allowed to load the frame's page, and then, since a
// child frame may not navigate, sets the window's address and fetches nothing (`disableFallbackToSetURL` left
// off). What the page posts to it as soon as it is drawn reaches a document that hears nothing. Refusing the load
// instead wrote an error into the page's own console, so every page that framed another failed (#2097).
const window = new GlobalWindow({
  url: page,
  width: Number(widthText),
  height: 900,
  console: recorder as unknown as Console,
  settings: {
    // The DOM loads no script file: the harness runs the page's scripts itself, below, in a browser's order, and says so
    // of one it cannot. A script element the DOM did not load is not an error of the page's, which a browser would not
    // have met (#2283).
    disableJavaScriptFileLoading: true,
    handleDisabledFileLoadingAsSuccess: true,
    // A browser loads the stylesheets a page links, and the shell links the one every page is drawn from (#2283): refused,
    // each page wrote "CSS file loading is disabled" into its console and failed. Loaded, it is what the page's own code
    // reads of the document's sheets (a face withdrawn from them, say), as in a browser.
    enableCSSFileLoading: true,
    enableIframePageLoading: true,
    suppressInsecureJavaScriptEnvironmentWarning: true,
    navigation: { disableChildFrameNavigation: true, disableChildPageNavigation: true, disableFallbackToSetURL: false },
    // What the browser reports of the person's request for less motion and of their system's scheme, which the page's
    // media queries read.
    device: {
      prefersReducedMotion: motionText === 'reduce' ? 'reduce' : 'no-preference',
      prefersColorScheme: schemeText === 'dark' ? 'dark' : 'light',
    },
  },
});

// The window's own jar holds what the browser holds, before any script runs: the page's requests through the DOM's fetch
// (its server actions) carry them, and `document.cookie` reads only those a browser lets a script read. Each is written
// as its Set-Cookie said it, HttpOnly kept, which happy-dom's jar honours when a script asks. Secure is kept only off the
// loopback: happy-dom sends a Secure cookie to https and to `localhost` alone, while a browser sends it to every name of
// the loopback, 127.0.0.1 included, where a test serves the app. They go into the jar itself, not through
// `document.cookie`: happy-dom refuses there a `__Secure-` or `__Host-` cookie that is not Secure, so on the loopback a
// cookie of either prefix was dropped, and the page's server actions went without it.
const pageUrl = new URL(page);
const onLoopback = pageUrl.protocol !== 'https:' && trustworthy(pageUrl);
const sameSites: Record<string, CookieSameSiteEnum> = {
  strict: CookieSameSiteEnum.strict,
  lax: CookieSameSiteEnum.lax,
  none: CookieSameSiteEnum.none,
};
const windowJar = new WindowBrowserContext(window).getBrowserContext()?.cookieContainer;
if (!windowJar) throw new Error("The window has no cookie jar to hold the browser's cookies.");
windowJar.addCookies([...(jar.get(origin)?.values() ?? [])].map(cookie => ({
  key: cookie.name,
  value: cookie.value,
  originURL: pageUrl,
  path: cookie.path,
  expires: cookie.expires === null ? null : new Date(cookie.expires),
  httpOnly: cookie.httpOnly,
  secure: cookie.secure && !onLoopback,
  // A browser reads a SameSite it does not know, or none, as Lax.
  sameSite: sameSites[cookie.sameSite?.toLowerCase() ?? ''] ?? CookieSameSiteEnum.lax,
})));

/** The web's classes that bun has its own of: the page's are the DOM's, as a browser's are. */
const DOM_OWNED = new Set([
  'Event', 'EventTarget', 'CustomEvent', 'MessageEvent', 'ErrorEvent', 'CloseEvent', 'ProgressEvent',
  'Request', 'Response', 'Headers', 'fetch', 'FormData', 'AbortController', 'AbortSignal', 'URL',
  'URLSearchParams', 'Blob', 'File', 'FileReader', 'DOMException', 'WebSocket', 'MessagePort', 'navigator',
]);
const SKIPPED = new Set(['window', 'self', 'top', 'parent', 'globalThis', 'constructor', 'console']);

const names = new Set<string>();
for (let at: object | null = window; at && at !== Object.prototype; at = Object.getPrototypeOf(at)) {
  for (const name of Object.getOwnPropertyNames(at)) names.add(name);
}
const global = globalThis as unknown as Record<string, unknown>;
const fields = window as unknown as Record<string, unknown>;
for (const name of names) {
  if (SKIPPED.has(name) || (name in global && !DOM_OWNED.has(name))) continue;
  let bound: unknown;
  Object.defineProperty(global, name, {
    get() {
      const value = fields[name];
      if (typeof value === 'function' && name[0] === name[0].toLowerCase()) return (bound ??= value.bind(window));
      return value;
    },
    set(value) {
      fields[name] = value;
    },
    configurable: true,
  });
}
global.window = globalThis;
global.self = globalThis;
global.top = globalThis;
global.parent = globalThis;
Object.defineProperty(window.document, 'defaultView', { get: () => globalThis, configurable: true });

// Parsed, never run: the scripts are run below, in the order a browser runs them.
window.document.write(html);

// ---- the scripts ---------------------------------------------------------------------------------

const scripts = Array.from(window.document.querySelectorAll('script'));
const importMap: Record<string, string> = {};
for (const script of scripts.filter((script) => script.getAttribute('type') === 'importmap')) {
  try {
    Object.assign(importMap, JSON.parse(script.textContent ?? '{}').imports ?? {});
  } catch (error) {
    say('error', ['The import map is not JSON:', error]);
  }
}

// Every form a bundler writes an import in, the space after a keyword optional: a minified bundle writes
// `import"./chunk.js"` for a chunk it imports for its side effects alone (#1804).
const SPECIFIER = /(\bfrom\s*|\bimport\s*\(\s*|\bimport\s*)(["'])([^"']+)\2/g;

/** What the import map says a bare name resolves to, as a browser reads it: the name itself, or the longest key that ends
 *  in a slash and begins the name, with the rest of the name after its target (the runtime's set is served that way, a
 *  module of it imported as `@equantic/runtime/<Entry>.js`, #2196). */
function mappedSpecifier(specifier: string): string {
  if (specifier in importMap) return importMap[specifier];
  const prefix = Object.keys(importMap)
    .filter((key) => key.endsWith('/') && specifier.startsWith(key))
    .sort((a, b) => b.length - a.length)[0];
  return prefix === undefined ? specifier : importMap[prefix] + specifier.slice(prefix.length);
}

/** A module's text with each import a browser would resolve against the page written as the absolute path
 *  it resolves to: the import map applied to a bare name, a relative path resolved against the module. */
function resolvedImports(source: string, moduleUrl: string): string {
  return source.replace(SPECIFIER, (whole, lead: string, quote: string, specifier: string) => {
    const mapped = mappedSpecifier(specifier);
    if (!mapped.startsWith('/') && !mapped.startsWith('.')) return whole;
    const resolved = new URL(mapped, moduleUrl);
    return resolved.origin === origin ? `${lead}${quote}${resolved.pathname}${resolved.search}${quote}` : whole;
  });
}

// What the page imports from its server reaches bun's loader as an absolute path, which this plugin fetches.
const paths = new Set(Object.values(importMap).map((target) => new URL(target, address).pathname.split('/')[1]));
paths.add('_equantic');
const servedPath = new RegExp(`^/(${[...paths].map((path) => path.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('|')})/`);
Bun.plugin({
  name: 'served-page',
  setup(build) {
    build.onResolve({ filter: servedPath }, (args) => ({ path: origin + args.path, namespace: 'served' }));
    build.onLoad({ filter: /.*/, namespace: 'served' }, async (args) => {
      const response = await fetchFromServer(args.path, { headers: requestHeaders(new URL(args.path)) });
      if (!response.ok) throw new Error(`${args.path} answered HTTP ${response.status}`);
      return { contents: resolvedImports(await response.text(), args.path), loader: 'js' };
    });
  },
});

// The classic scripts, in the order a browser runs them: inline ones as they are, and one the page links from its own
// server (the data of a theme the runtime does not carry, #2283) fetched from it, in its place among them, so the boot
// reads what it set. One from another origin is not fetched, since a test serves one app, and the page is told so.
for (const script of scripts) {
  const type = script.getAttribute('type');
  if (type !== null && type !== '' && type !== 'text/javascript') continue;
  let source = script.textContent ?? '';
  const src = script.getAttribute('src');
  if (src !== null) {
    const at = new URL(src, page);
    if (at.origin !== origin) {
      say('error', [`${at.href} was not run: a test serves one app, and reaches no other origin`]);
      continue;
    }
    const response = await fetchFromServer(at.href, { headers: requestHeaders(at) });
    if (!response.ok) {
      say('error', [`${at.pathname} answered HTTP ${response.status}`]);
      continue;
    }
    source = await response.text();
  }
  try {
    (0, eval)(source);
  } catch (error) {
    say('error', [error]);
  }
}

for (const [index, script] of scripts.filter((script) => script.getAttribute('type') === 'module').entries()) {
  const file = join(tmpdir(), `eq-hydration-${process.pid}-${index}.mjs`);
  await Bun.write(file, resolvedImports(script.textContent ?? '', page));
  try {
    await import(pathToFileURL(file).href);
  } catch (error) {
    say('error', [error]);
  } finally {
    await unlink(file).catch(() => {});
  }
}

// ---- the record ----------------------------------------------------------------------------------

const deadline = Date.now() + Number(timeoutText);
while (global.__EQ_HYDRATION__ === undefined && Date.now() < deadline) {
  await new Promise((resolve) => setTimeout(resolve, 20));
}
// What runs right after hydration (the mount hooks, the render the boot asks for once it holds one arm) says
// what it throws too, and what the page asks of the server then (a catalog fetched for a string it was not
// handed, which is only then said to be missing) is answered first.
await new Promise((resolve) => setTimeout(resolve, 300));
await Promise.race([window.happyDOM.waitUntilComplete(), new Promise((resolve) => setTimeout(resolve, 5000))]);

await report(
  global.__EQ_HYDRATION__ === undefined ? null : JSON.parse(JSON.stringify(global.__EQ_HYDRATION__)),
  global.__EQ_HYDRATION__ === undefined ? null : window.document.body.innerHTML,
);
