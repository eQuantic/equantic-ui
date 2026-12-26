/**
 * What every pointer gesture on the web shares (#1535): one document-level `pointerdown` delegate,
 * installed lazily by the lowering that needs it, and, from a press, a gesture that ARMS once the pointer
 * means it (it travelled past the slop, or a finger held still), follows the pointer while it is armed,
 * and ends on the release or when the system takes the pointer away.
 *
 * Where a `RawGestureDetector` is under the press, the gesture is a member of the pointer's arena (#1563): it
 * asks for the pointer when it arms, leaves when a hold it watched for travelled first, and, when an app's
 * recognizer wins the pointer before it armed, lets it go with nothing reported. Under no detector it owns its
 * pointer as it always did.
 *
 * `draggable.ts` and `drag-dismiss.ts` each wrote this skeleton by hand, and had drifted: the sheet never
 * listened for `pointercancel`, so a browser that claimed the pointer left its listeners behind. The
 * sortable controller is the third gesture, and the reason the skeleton is one module now. What a gesture
 * MEANS (how far it travels, what it moves, what it reports) stays in its own module.
 */
import { clickGuards, type ClickGuards } from './click-guard';

import { joinGestureArena } from './arena-membership';
import { FIELD } from './field';

/** Touch.PressCancelSlop: the travel, in screen pixels, past which a press is a drag (cross-pinned with
 * the C# host). */
export const SLOP = 12;

/** One gesture, from the press that may start it. */
export interface PointerGesture {
  /** The element the gesture is on (the surface it moves, the item it lifts), which places it among the members of
   * the pointer's gesture arena, the innermost first (#1563). Left out, the press's own target. */
  element?: Element;
  /** Whether the pointer, this far from its press, starts the gesture: asked on every move until it does.
   * Left out, only a press held for {@link holdMs} arms it. */
  arms?(ev: PointerEvent): boolean;
  /** A press held still this long arms the gesture without travel, a finger's long press; and travel past
   * the slop before it is a scroll, which ends the watch. Left out, holding arms nothing. */
  holdMs?: number;
  /** The gesture armed, by travel (the move that armed it) or by holding (null). */
  armed?(ev: PointerEvent | null): void;
  /** Every move once armed. The browser's own reaction, a scroll or a selection, is prevented. */
  move(ev: PointerEvent): void;
  /** The pointer lifted on an armed gesture. The click the release ends in is swallowed: a tap on an
   * inner button that was really a drag never presses it. The guard that swallows it is the owner's that
   * {@link followPointer} was handed. */
  release(ev: PointerEvent): void;
  /** The armed gesture ended with nothing decided: the system took the pointer, or the gesture was
   * cancelled (Escape). */
  cancel(): void;
}

/** A gesture in progress, which its owner may end with nothing decided. */
export interface FollowedPointer {
  cancel(): void;
}

/**
 * A document-level `pointerdown` delegate, installed once however many lowerings ask for it, and a test
 * seam that uninstalls it. It owns the click guards of the gestures it follows (`guards`), so the seam
 * lets go of them too (#1889).
 */
export function pointerDownDelegate(onDown: (down: PointerEvent) => void): {
  install(): void;
  reset(): void;
  readonly guards: ClickGuards;
} {
  let installed = false;
  const listener = (down: Event): void => onDown(down as PointerEvent);
  const guards = clickGuards();
  return {
    guards,
    install(): void {
      if (installed || typeof document === 'undefined') return;
      installed = true;
      document.addEventListener('pointerdown', listener);
    },
    reset(): void {
      if (typeof document === 'undefined') return;
      installed = false;
      guards.release();
      document.removeEventListener('pointerdown', listener);
    },
  };
}

/** Follows one pointer from its press: see {@link PointerGesture} for what each moment means. The guard on
 * the click an armed release ends in is armed in `guards`, its owner's. */
export function followPointer(
  down: PointerEvent,
  gesture: PointerGesture,
  guards: ClickGuards,
): FollowedPointer {
  // Listeners and timers hold the DOCUMENT they registered on rather than reading the global when they
  // fire: a torn-down test environment removed the global while a cleanup was pending, and the callback
  // threw `document is not defined` where nothing could catch it.
  const host = document;
  const startX = down.clientX;
  const startY = down.clientY;
  let armed = false;
  let over = false;
  let hold: ReturnType<typeof setTimeout> | null = null;
  // Whether this gesture holds the page's selection, which it gives back once when it ends.
  let holding = false;

  const arm = (ev: PointerEvent | null): void => {
    // It asks the arena for the pointer first: a member that won it already has rejected this one, which then
    // stopped following it and never arms.
    membership?.accept();
    if (over) return;
    armed = true;
    if (hold !== null) clearTimeout(hold);
    hold = null;
    holding = true;
    holdSelection(host);
    gesture.armed?.(ev);
  };

  const detach = (): void => {
    over = true;
    if (hold !== null) clearTimeout(hold);
    hold = null;
    if (holding) releaseSelection(host);
    holding = false;
    host.removeEventListener('pointermove', move);
    host.removeEventListener('pointerup', up);
    host.removeEventListener('pointercancel', cancelled);
    host.removeEventListener('touchmove', holdTouch);
    host.removeEventListener('contextmenu', holdMenu);
    host.removeEventListener('dragstart', holdNativeDrag, true);
  };

  // A finger's drag must not scroll the page under it, and only a touch listener that is not passive can
  // say so (pointermove's preventDefault does not stop a touch scroll). It is there from the press, because
  // a browser may decide at the touch's start whether its moves can be cancelled; it cancels only once
  // the gesture is armed. A long press's menu or selection would land on an armed drag too.
  const holdTouch = (ev: Event): void => {
    if (armed) ev.preventDefault();
  };
  const holdMenu = (ev: Event): void => {
    if (armed) ev.preventDefault();
  };

  const move = (ev: Event): void => {
    const pointer = ev as PointerEvent;
    if (!armed) {
      if (gesture.holdMs !== undefined && gesture.arms === undefined) {
        // Watching for a hold: travel first is a scroll, and the watch ends there.
        if (Math.hypot(pointer.clientX - startX, pointer.clientY - startY) > SLOP) {
          detach();
          membership?.reject();
        }
        return;
      }
      if (!gesture.arms?.(pointer)) return;
      arm(pointer);
    }
    ev.preventDefault();
    gesture.move(pointer);
  };

  const up = (ev: Event): void => {
    detach();
    if (!armed) return;
    guards.arm(host, 50);
    gesture.release(ev as PointerEvent);
  };

  const cancelled = (): void => {
    detach();
    if (armed) gesture.cancel();
  };

  // Another member that wins the pointer first takes it from this gesture, which ends as the system's cancel ends it.
  const membership = joinGestureArena(down, gesture.element ?? (down.target as Element), () => {
    if (!over) cancelled();
  });

  if (gesture.holdMs !== undefined)
    hold = setTimeout(() => {
      hold = null;
      if (!over && !armed) arm(null);
    }, gesture.holdMs);

  host.addEventListener('pointermove', move, { passive: false });
  host.addEventListener('pointerup', up);
  host.addEventListener('pointercancel', cancelled);
  host.addEventListener('touchmove', holdTouch, { passive: false });
  host.addEventListener('contextmenu', holdMenu);
  // From the press, since the browser's own drag starts before this gesture's slop.
  host.addEventListener('dragstart', holdNativeDrag, true);

  return {
    cancel(): void {
      if (over) return;
      cancelled();
    },
  };
}

/**
 * Keeps the browser's own drag and drop from taking the pointer of a press a gesture follows (#2757). A picture, a link
 * and selected text are draggable by default: Chrome starts that drag about 4 px from the press, before any slop of the
 * SDK's, and sends the page a `pointercancel`, so a card grabbed by its picture was never carried. The gesture arena
 * holds it too while an app's recognizer may take the pointer. An element whose markup says `draggable="true"` asked for
 * that drag, and keeps it. So does a field: its selected text is moved by dragging it, whatever the field stands in.
 */
export function holdNativeDrag(e: Event): void {
  // Dragged text is told of at the text itself, which is no element.
  const from = e.target instanceof Element ? e.target : (e.target as Node | null)?.parentElement;
  if (from?.closest(`[draggable="true"], ${FIELD}`)) return;
  e.preventDefault();
}

// A mouse press on text starts the browser's selection, and the browser extends it on its own mouse moves,
// which a pointermove's preventDefault does not stop: a sortable item made of text was left selected from
// the press to where it was dropped (#1598). So an armed gesture clears the selection its press started,
// and none starts or grows until it ends: every gesture on this core, not one of them. Held by COUNT, since
// two gestures can be armed at once (two fingers, a draggable inside a sortable item): the first takes the
// page's own user-select and the last gives it back, where each one alone saved the other's `none`.
let selectionHolds = 0;
let pageSelect: { standard: string; webkit: string } = { standard: '', webkit: '' };

/** Clears the selection the press started and holds off any other until {@link releaseSelection}: by count, so
 * every gesture that holds it gives it back once. The gesture arena holds it too while an app's recognizer owns
 * the pointer (#1563). */
export function holdSelection(host: Document): void {
  host.getSelection()?.removeAllRanges();
  if (selectionHolds++ > 0) return;
  const root = host.documentElement;
  pageSelect = {
    standard: root.style.userSelect,
    webkit: root.style.getPropertyValue('-webkit-user-select'),
  };
  root.style.userSelect = 'none';
  root.style.setProperty('-webkit-user-select', 'none');
  host.addEventListener('selectstart', noSelection, true);
}

/** Gives back one hold of {@link holdSelection}; the last one restores the page's own selection. */
export function releaseSelection(host: Document): void {
  if (selectionHolds === 0 || --selectionHolds > 0) return;
  const root = host.documentElement;
  root.style.userSelect = pageSelect.standard;
  if (pageSelect.webkit) root.style.setProperty('-webkit-user-select', pageSelect.webkit);
  else root.style.removeProperty('-webkit-user-select');
  host.removeEventListener('selectstart', noSelection, true);
}

function noSelection(e: Event): void {
  e.preventDefault();
}
