/**
 * eQuantic.UI Runtime - When a render a state change asked for runs
 *
 * IN THE TASK THAT ASKED (#2284). Flutter's `setState` marks the element dirty and the build runs in the
 * same frame, before that frame is laid out and painted; Blazor renders inside the event's own task. So a
 * render asked for here runs in the microtask checkpoint that ends the task which asked for it: after the
 * event handler has returned, so every `setState` of one handler (and of the handlers one event reaches)
 * still renders once, and before the browser can lay out or paint anything, so the frame that follows the
 * event already shows its result. A render that waited for the next animation frame instead landed in the
 * DOM inside that frame's callbacks, where everything that waits for the DOM to change and then for a
 * frame (a test, an observer, the benchmark's gestures) saw it a whole frame late: 32 ms against
 * Blazor's 16.
 *
 * A render asked for WHILE a render runs waits for the next frame, as Flutter leaves a mark made during a
 * build to the frame after it (`BuildOwner` keeps such a mark for the next frame already). So does a render
 * asked for after the task already ran {@link RENDERS_IN_ONE_TASK} of them: a build that asks for another
 * every time the DOM is written (a size read after the write that never settles) is paced by frames, as it
 * always was, instead of hanging the page in a loop of microtasks no frame can interrupt.
 *
 * The frame path races two sources, and the first one to fire wins, because browsers stop firing frames in
 * a background tab, and a frame-only schedule would leave the DOM frozen there and latch the caller's
 * "already scheduled" flag forever:
 *  - `requestAnimationFrame`, skipped outright when the document is already hidden (it would never fire);
 *  - a `setTimeout` backstop, which also covers the tab going hidden AFTER the frame was requested.
 *
 * One shared `visibilitychange` listener drains whatever is still pending the moment the tab comes back,
 * because background timers are throttled (Chrome: >= 1s, and >= 1min once a tab has been hidden long
 * enough) and the catch-up repaint shouldn't have to wait out a throttled timer.
 */

/** Backstop delay while visible — comfortably longer than a ~16ms frame, so rAF wins the race. */
const VISIBLE_BACKSTOP_MS = 100;

/** Hidden: no frame is coming, so flush on the next macrotask (subject to browser throttling). */
const HIDDEN_FLUSH_MS = 0;

/**
 * How many renders one task runs before the next one waits for a frame. A gesture's render, then a render
 * its written DOM asks for (a layout builder measuring its box) and one more below it are the deepest
 * chains a page has; a chain past this bound is a loop, which frames then pace.
 */
export const RENDERS_IN_ONE_TASK = 8;

interface PendingFlush {
  /** Idempotent: whichever source fires first flushes, the losers of the race become no-ops. */
  run: () => void;
}

const pending = new Set<PendingFlush>();
/** What waits for the renders on their way, run when the last of them has flushed (`whenRendersAreDone`). */
const afterRenders: (() => void)[] = [];
let visibilityHooked = false;
/** How deep the renders running now are: a render asked for while one runs waits for the frame. */
let rendering = 0;
/** How many renders the current task has run in its microtasks, reset when the next task starts. */
let rendersInTask = 0;

function isHidden(): boolean {
  return typeof document !== 'undefined' && document.visibilityState === 'hidden';
}

function hookVisibility(): void {
  if (visibilityHooked || typeof document === 'undefined') return;
  visibilityHooked = true;
  document.addEventListener('visibilitychange', () => {
    if (isHidden()) return;
    // Frames flow again: flush now rather than waiting out a throttled background timer.
    for (const entry of [...pending]) entry.run();
  });
}

/** Counts a render of this task, and starts the count again in the next task. */
function countRenderOfTask(): void {
  if (rendersInTask++ === 0) setTimeout(() => (rendersInTask = 0), 0);
}

/** Runs `flush` at the end of the task that asked for it. */
function scheduleInTask(entry: PendingFlush): void {
  countRenderOfTask();
  if (typeof queueMicrotask === 'function') queueMicrotask(entry.run);
  else void Promise.resolve().then(entry.run);
}

/**
 * Runs `flush` on the next frame, or on a timer whenever frames aren't coming (hidden tab). Either one starts
 * a task of its own, so the count of the task's renders starts again with it, and this render is its first.
 */
function scheduleOnFrame(entry: PendingFlush): void {
  const run = () => {
    if (!pending.has(entry)) return;
    rendersInTask = 0;
    countRenderOfTask();
    entry.run();
  };
  const hidden = isHidden();
  if (!hidden && typeof requestAnimationFrame === 'function') {
    requestAnimationFrame(run);
  }
  setTimeout(run, hidden ? HIDDEN_FLUSH_MS : VISIBLE_BACKSTOP_MS);
}

/**
 * Schedules `flush`: at the end of the task that asks, or on the next frame when a render is running or the
 * task has run its share of them (see the module's comment). Callers keep their own "already scheduled"
 * flag; `flush` runs exactly once per call, so that flag can be cleared inside it.
 */
export function scheduleRenderFlush(flush: () => void): void {
  hookVisibility();

  const entry: PendingFlush = {
    run: () => {
      // Set membership IS the once-only guard: the losers of the race find themselves already gone.
      if (!pending.delete(entry)) return;
      rendering++;
      try {
        flush();
      } finally {
        rendering--;
        if (pending.size === 0) for (const task of afterRenders.splice(0)) task();
      }
    },
  };
  pending.add(entry);

  if (rendering > 0 || rendersInTask >= RENDERS_IN_ONE_TASK) scheduleOnFrame(entry);
  else scheduleInTask(entry);
}

/**
 * Whether a render is scheduled and has not flushed yet: a write is coming. What waits for the next write (a focus
 * request, #1897) asks this before it runs on its own.
 */
export function renderPending(): boolean {
  return pending.size > 0;
}

/**
 * Runs `task` once the code that is running has run to its end and no render is on its way: what a component asks of the
 * tree, the focus of a node (#1897) or a node brought into view (#676), means the tree its own `setState` is about to
 * write, whichever of the two calls came first.
 *
 * What waits is no pending flush. As one, two things that waited each saw a write coming in the other and scheduled
 * themselves again, a frame after a frame.
 */
export function whenRendersAreDone(task: () => void): void {
  queueMicrotask(() => {
    if (pending.size === 0) task();
    else afterRenders.push(() => whenRendersAreDone(task));
  });
}
