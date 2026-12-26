/**
 * The browser's system scheme, as a spec stands in for it (#2613): `matchMedia` answers one list for the dark-scheme
 * query, which counts how often it was asked and reports a new scheme through its `change` event, as a browser's
 * `MediaQueryList` does when the person's system changes. Any other query matches nothing. Only specs import it.
 */
import { DARK_SCHEME_QUERY as QUERY, forgetAppMode } from './app-mode';

export class StubbedSystemScheme {
  /** How many times the page asked `matchMedia` for the dark-scheme query. */
  asked = 0;
  private dark: boolean;
  private readonly list = new EventTarget();

  constructor(dark: boolean) {
    this.dark = dark;
    Object.defineProperties(this.list, { matches: { get: () => this.dark }, media: { value: QUERY } });
  }

  /** What `matchMedia` answers. */
  readonly matchMedia = (query: string): MediaQueryList => {
    if (query === QUERY) {
      this.asked++;
      return this.list as unknown as MediaQueryList;
    }
    const other = new EventTarget();
    Object.defineProperties(other, { matches: { value: false }, media: { value: query } });
    return other as unknown as MediaQueryList;
  };

  /** The person's system goes dark, or light: the list reports it, as the browser does. */
  report(dark: boolean): void {
    this.dark = dark;
    const event = new Event('change');
    Object.defineProperties(event, { matches: { value: dark }, media: { value: QUERY } });
    this.list.dispatchEvent(event);
  }
}

/**
 * A fresh runtime on a page served with `stated` on its root (`light dark` where nobody chose a mode, as the server
 * writes it), in a browser whose system is dark or light. The page has not settled.
 */
export function pageServed(stated: 'light' | 'dark' | 'light dark', systemIsDark: boolean): StubbedSystemScheme {
  forgetAppMode();
  const root = document.documentElement;
  root.removeAttribute('data-theme');
  root.style.colorScheme = stated;
  const system = new StubbedSystemScheme(systemIsDark);
  window.matchMedia = system.matchMedia;
  return system;
}
