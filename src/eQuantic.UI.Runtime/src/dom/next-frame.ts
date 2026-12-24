/** How long a page whose frames do not come waits: longer than a frame, so a visible page's frame wins. */
const BACKSTOP_MS = 50;

/**
 * Runs `run` once, in the next frame, or after {@link BACKSTOP_MS} when none comes: a browser keeps
 * `requestAnimationFrame` defined in a hidden tab and stops calling it back. Both ways the focus goes into what a pass
 * has just drawn wait here, a field's own autofocus and a modal layer's start, so they run in the order they were asked.
 */
export function inTheNextFrame(run: () => void): void {
  if (typeof requestAnimationFrame !== 'function') {
    queueMicrotask(run);
    return;
  }
  let done = false;
  const once = (): void => {
    if (done) return;
    done = true;
    run();
  };
  requestAnimationFrame(once);
  setTimeout(once, BACKSTOP_MS);
}
