/**
 * The web realization of C# `IThemeController` — the app's hand on the light/dark switch.
 *
 * It chooses the mode (`utils/app-mode.ts`) and remembers the choice. It answers none: a component that shows the
 * mode reads `context.appMode`, which builds it again when the mode moves (#2613).
 */
import { chooseAppMode } from '../../utils/app-mode';

/**
 * The cookie the SERVER reads to paint the right theme on the very first byte.
 *
 * A cookie rather than localStorage, and the distinction is the whole point: the requirement is not
 * "remember" but "tell the server". localStorage remembers perfectly and the server cannot see a
 * word of it, so the page would arrive in the default mode and be corrected at hydration — the
 * flash this exists to remove.
 *
 * Written from the BROWSER with document.cookie, which costs nothing. A round trip per toggle would
 * be the obvious design and is not needed: the client writes it, the next request carries it.
 *
 * SameSite=Lax and no Secure flag: this is a display preference, it must survive a link from
 * another site, and it has to work on http://localhost during development.
 */
const THEME_COOKIE = 'eq-theme';
const DEFAULT_DAYS = 365;

export class WebThemeController {
  /** Chooses the mode, or follows the system with null, from the next paint and on the pages after this one. */
  apply(mode: string | null): void {
    const chosen = mode === 'dark' || mode === 'light' ? mode : null;
    chooseAppMode(chosen);

    // Remembering is this controller's job, not every app's. Without it each app reimplements the
    // same cookie, and the ones that do not have a site that forgets on every reload.
    const cookie = window.__EQ_CONFIG?.themeCookie;
    // `false` is the app having said not to — a consent banner, or a policy that forbids a cookie
    // before it is granted. The mode still applies to THIS page; it simply does not outlive it.
    if (cookie === false) return;

    const name = cookie?.name ?? THEME_COOKIE;
    const maxAge = (cookie?.days ?? DEFAULT_DAYS) * 86_400;
    try {
      // Following the system is a choice too, remembered as one: with no cookie the next page would come in the
      // mode the app declared.
      document.cookie = `${name}=${chosen ?? 'system'}; path=/; max-age=${maxAge}; samesite=lax`;
    } catch {
      /* cookies blocked by the browser — same outcome, and not ours to report */
    }
  }
}
