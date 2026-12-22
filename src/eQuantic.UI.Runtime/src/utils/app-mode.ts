/**
 * The mode the app draws in, as the page's FRAME answers it (#2613): what a component reads as
 * `context.appMode`, and the one place in the runtime that asks the browser which scheme its system is in. A
 * guard reads the runtime's source for the media query (`app-mode-guard.spec.ts`).
 *
 * The colours need none of it. Every one is a `light-dark()` pair the browser resolves from the root's
 * `color-scheme`, with no script and no build; this answers the few components that SHOW the mode.
 *
 * The app's choice while it has one, and the system's otherwise. The choice a page starts with is what the server
 * painted it in, the visitor's remembered one or the one the app declared, and the page says so itself: its
 * root's computed `color-scheme` is that one keyword, and both keywords where the page follows the system.
 *
 * A page that follows the system is served by a server that cannot see it, and built light. So the frame answers
 * light until the page SETTLES, hydration building what the server wrote to adopt it, and the browser's answer
 * after that, as it does for less motion (`reduced-motion.ts`).
 *
 * A LEAF module: `core/`, `shared/` and the boot all read it, so it imports no value.
 */
import type { ThemeModeValue } from '../shared/enums.generated';

/** The media query the browser answers its system's scheme through. */
export const DARK_SCHEME_QUERY = '(prefers-color-scheme: dark)';

/** What the app chose: a mode, null where it follows the system, and undefined until the page is read. */
let choice: ThemeModeValue | null | undefined;
/** The list the browser answered, once asked; null where nothing can be asked. */
let asked: MediaQueryList | null = null;
/** Whether the browser's system is dark, as its list last reported it. */
let systemIsDark = false;
/** Whether the page settled, after which a page that follows the system answers the browser. */
let settled = false;
/** What tells the page the mode changed: the boot's, handed when the page settles. */
let tellPage: (() => void) | null = null;
/** Whether the mode moved while there was no page to tell: one the app applies as its page mounts. */
let untold = false;

/** The answer the frame hands every build. */
export function appMode(): ThemeModeValue {
  if (choice === undefined) choice = statedByThePage();
  return choice ?? (settled && systemIsDark ? 'dark' : 'light');
}

/** The choice the page was served with: one keyword where a mode was chosen or declared, both where neither was. */
function statedByThePage(): ThemeModeValue | null {
  if (typeof document === 'undefined' || typeof getComputedStyle !== 'function') return null;
  const stated = getComputedStyle(document.documentElement).colorScheme;
  return stated === 'dark' || stated === 'light' ? stated : null;
}

/**
 * The page has mounted: from now on a page that follows the system answers the browser. `changed` is told when that
 * is not what the page was built with, or when the app applied a mode while the page mounted, and whenever the mode
 * moves after it, whoever moved it. Answers whether it was told now.
 */
export function settleAppMode(changed: () => void): boolean {
  tellPage = changed;
  if (settled) return false;
  const before = appMode();
  ask();
  settled = true;
  if (appMode() === before && !untold) return false;
  untold = false;
  changed();
  return true;
}

/**
 * The app chooses its mode, or hands it back to the system with null (C# `IThemeController.Apply`). One
 * declaration on the root restyles every colour. `data-theme` is what a themed image and a tile read, which no
 * CSS function switches; it states the system's mode while the page follows it, since a page served with a mode
 * chosen carries no rule of its own for the system's.
 */
export function chooseAppMode(mode: ThemeModeValue | null): void {
  const before = appMode();
  ask();
  choice = mode;
  const root = document.documentElement;
  root.style.colorScheme = mode ?? 'light dark';
  root.setAttribute('data-theme', mode ?? systemMode());
  if (appMode() === before) return;
  if (tellPage) tellPage();
  else untold = true;
}

function systemMode(): ThemeModeValue {
  return systemIsDark ? 'dark' : 'light';
}

function ask(): void {
  if (asked || typeof matchMedia !== 'function') return;
  asked = matchMedia(DARK_SCHEME_QUERY);
  systemIsDark = asked.matches;
  asked.addEventListener('change', systemChanged);
}

function systemChanged(event: MediaQueryListEvent): void {
  if (event.matches === systemIsDark) return;
  const before = appMode();
  systemIsDark = event.matches;
  if (choice != null) return;
  // Only a page the app handed back carries the attribute; any other follows by its own stylesheet.
  const root = document.documentElement;
  if (root.hasAttribute('data-theme')) root.setAttribute('data-theme', systemMode());
  if (appMode() !== before) tellPage?.();
}

/** Forgets the choice, the browser's answer and the page, as a fresh load of the runtime starts. A spec's start. */
export function forgetAppMode(): void {
  asked?.removeEventListener('change', systemChanged);
  asked = null;
  choice = undefined;
  systemIsDark = false;
  settled = false;
  tellPage = null;
  untold = false;
}
