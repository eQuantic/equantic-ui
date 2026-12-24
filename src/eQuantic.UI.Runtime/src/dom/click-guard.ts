/**
 * The click a gesture's end sends that was no click: the release of an armed drag, of a finger's hold that opened
 * a menu, of a pan on a table. Each of them stops that click once, before anything under the pointer hears it,
 * with a guard on the host it holds.
 *
 * A guard is OWNED (#1889): it is kept by what armed it, and it goes, timer and listener, with the click it stops,
 * at once when its owner lets go of what it holds, and otherwise after its time, so a gesture whose release sends
 * no click does not eat the next real one. Each place used to remove its guard on a bare timer that nothing
 * cancelled (the table's became its own in #1876). A spec's page torn down before the timer fired had it call
 * a host that had lost its methods, and the runtime suite failed runs in which every file had passed. In an
 * app, the listener outlived what armed it.
 *
 * A guard on a document listens on its WINDOW (#2756): a listener the page put on the document in the capture phase from its
 * boot hears a click before any guard armed later on the same document, as the app's router did, and a click on a link was
 * followed first. The window is where a click starts its capture, whoever listens below.
 *
 * The owners: the context controller for a hold (`context-request.ts`), each gesture controller's delegate for a
 * drag (`pointer-gesture.ts`), the gesture arena for a press that lost (`gesture-arena.ts`), each table for its pan
 * (`table-viewports.ts`).
 */

/** One guard, which its owner may let go of, or start the time of, after arming it. */
export interface ClickGuard {
  /** Lets go `ms` from now if no click came first. A guard armed with no time waits for this: the arena's press
   * lost before its up, and the click it stops comes only after the up. */
  expireAfter(ms: number): void;
  /** Lets go at once, timer and listener. */
  release(): void;
}

/** The guards one owner armed and still holds. */
export interface ClickGuards {
  /**
   * Stops the next click on `host` that `accepts` takes (every click when it is left out), in the capture phase,
   * before the router and anything under the pointer hear it, and lets go after `ms` if no such click came, or, with
   * no `ms`, once its time is started ({@link ClickGuard.expireAfter}). An owner that goes with its page lets go of its
   * guards first: a page torn down under a running time has lost what the time would call.
   *
   * `button` is the one the gesture went down with, the primary when it is left out. The release of any other sends an
   * `auxclick` and no `click`, and the browser opens a link in a new tab at a middle one.
   */
  arm(host: EventTarget, ms?: number, accepts?: (event: MouseEvent) => boolean, button?: number): ClickGuard;
  /** Lets go, at once, of every guard this owner armed and still holds, timer and listener. */
  release(): void;
}

/** A new owner's guards, holding none yet. */
export function clickGuards(): ClickGuards {
  const held = new Set<() => void>();
  return {
    arm(on: EventTarget, ms?: number, accepts?: (event: MouseEvent) => boolean, button = 0): ClickGuard {
      const host = (on as Partial<Document>).defaultView ?? on;
      const sent = button === 0 ? 'click' : 'auxclick';
      let timer: ReturnType<typeof setTimeout> | undefined;
      // The click it stops is the one it waited for: it goes then, with its timer.
      const stop = (event: Event): void => {
        if (accepts && !accepts(event as MouseEvent)) return;
        event.stopPropagation();
        event.preventDefault();
        release();
      };
      function release(): void {
        if (!held.delete(release)) return;
        if (timer !== undefined) clearTimeout(timer);
        host.removeEventListener(sent, stop, { capture: true });
      }
      const guard: ClickGuard = {
        expireAfter(after: number): void {
          if (!held.has(release)) return;
          if (timer !== undefined) clearTimeout(timer);
          timer = setTimeout(release, after);
        },
        release,
      };
      host.addEventListener(sent, stop, { capture: true });
      held.add(release);
      if (ms !== undefined) guard.expireAfter(ms);
      return guard;
    },
    release(): void {
      for (const release of [...held]) release();
    },
  };
}
