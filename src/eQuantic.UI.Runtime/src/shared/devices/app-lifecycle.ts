/**
 * The C# `IAppLifecycle` on the web (#1566): `AppLifecycleRelay` is the twin of the C# relay of the same
 * name, and `WebAppLifecycle` feeds it from the browser's own facts, the way a shell feeds the C# one from
 * the operating system's.
 *
 * The walk between two states is the C# relay's, and `app-lifecycle.fixture.json`, written from the C#
 * (`AppLifecycleFixtureTests`), holds the two to the same answer for every pair of states.
 */

import type { AppLifecycleStateValue } from '../enums.generated';
import { throwIfNull } from '../../utils/guards';

interface Subscription {
  dispose(): void;
}

/** The order a change walks through, the C# enum's own. */
const ORDER: readonly AppLifecycleStateValue[] = ['detached', 'resumed', 'inactive', 'hidden', 'paused'];

export class AppLifecycleRelay {
  private state: AppLifecycleStateValue = 'detached';
  private readonly listeners = new Set<(state: AppLifecycleStateValue) => void>();
  private readonly pending: AppLifecycleStateValue[] = [];
  private walking = false;

  get current(): AppLifecycleStateValue {
    return this.state;
  }

  subscribe(onChanged: (state: AppLifecycleStateValue) => void): Subscription {
    throwIfNull(onChanged, 'onChanged');
    // A Set would hear a callback subscribed twice once: wrapped, each subscription is its own, as in C#.
    const listener = (state: AppLifecycleStateValue) => onChanged(state);
    this.listeners.add(listener);
    return {
      dispose: () => {
        this.listeners.delete(listener);
      },
    };
  }

  /**
   * One walk at a time, as in C#: a report made while a walk is being told (a listener that moves the focus fires
   * `focus` inside its own callback) waits its turn, and each step is taken from where the page is at that moment.
   */
  report(state: AppLifecycleStateValue): void {
    this.pending.push(state);
    if (this.walking) return;
    this.walking = true;
    try {
      for (;;) {
        while (this.pending.length > 0 && this.pending[0] === this.state) this.pending.shift();
        if (this.pending.length === 0) return;
        const step = AppLifecycleRelay.stepsBetween(this.state, this.pending[0])[0];
        // `current` moves with each step, so a listener that reads it reads the state it is being told.
        this.state = step;
        if (step === this.pending[0]) this.pending.shift();
        // A listener disposed during the walk, from its own callback included, hears none of the rest of it.
        for (const listener of [...this.listeners]) if (this.listeners.has(listener)) listener(step);
      }
    } catch (error) {
      this.pending.length = 0;
      throw error;
    } finally {
      this.walking = false;
    }
  }

  static stepsBetween(from: AppLifecycleStateValue, to: AppLifecycleStateValue): AppLifecycleStateValue[] {
    if (from === to) return [];
    if (from === 'detached') return [to];
    const start = ORDER.indexOf(from);
    const end = ORDER.indexOf(to);
    const steps: AppLifecycleStateValue[] = [];
    if (to === 'detached') {
      for (let i = start + 1; i < ORDER.length; i++) steps.push(ORDER[i]);
      steps.push('detached');
    } else if (end > start) {
      for (let i = start + 1; i <= end; i++) steps.push(ORDER[i]);
    } else {
      for (let i = start - 1; i >= end; i--) steps.push(ORDER[i]);
    }
    return steps;
  }
}

/**
 * Where the page stands, read from the document and the window:
 * - hidden while the document is (`visibilitychange`: a background tab, a minimized window);
 * - in view, resumed while the window has the focus and inactive while it does not (`focus`, `blur`);
 * - paused while the page is frozen (`freeze`, `resume`) or kept in the back-forward cache (`pagehide` that
 *   persists, `pageshow`), and detached when it is unloaded (`pagehide` that does not).
 *
 * The listeners are installed when the capability is first resolved, which is when a page first asks for it,
 * and the state is read at once, so `current` answers before anything has changed.
 */
export class WebAppLifecycle extends AppLifecycleRelay {
  constructor() {
    super();
    if (typeof window === 'undefined' || typeof document === 'undefined') return;
    this.report(WebAppLifecycle.read());
    // A browser fires `pagehide` BEFORE it turns the document hidden (the HTML standard's "unload a document"),
    // so the `visibilitychange` that follows must not take a paused page back to hidden, or an unloaded one out
    // of detached. While the page is frozen or kept in the cache, only `resume` and `pageshow` wake it, and an
    // unloaded page says nothing more.
    let suspended = false;
    let unloaded = false;
    const follow = () => {
      if (!suspended && !unloaded) this.report(WebAppLifecycle.read());
    };
    const wake = () => {
      if (unloaded) return;
      suspended = false;
      follow();
    };
    window.addEventListener('focus', follow);
    window.addEventListener('blur', follow);
    document.addEventListener('visibilitychange', follow);
    document.addEventListener('freeze', () => {
      suspended = true;
      this.report('paused');
    });
    document.addEventListener('resume', wake);
    window.addEventListener('pagehide', (event) => {
      if ((event as PageTransitionEvent).persisted) {
        suspended = true;
        this.report('paused');
      } else {
        unloaded = true;
        this.report('detached');
      }
    });
    window.addEventListener('pageshow', wake);
  }

  private static read(): AppLifecycleStateValue {
    if (document.visibilityState === 'hidden') return 'hidden';
    return document.hasFocus() ? 'resumed' : 'inactive';
  }
}
