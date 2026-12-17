- **2026-12-17 · A canvas hears a press that ends without its up as a cancel**: a Bug under #2498
  ([#2491](https://github.com/eQuantic/equantic-ui/issues/2491)), found while fixing #2447. `Canvas` had nothing for a
  press that ends with no up: the system taking the pointer away, a second press while the first was still followed, the
  browser turning a touch into a scroll. Since #2502 Photon let the canvas go silently, and the web's lowering had no
  `pointercancel` handler, so an app's drag drawn on a canvas stayed open. `Canvas.OnPointerCancel`, Flutter's
  `Listener.onPointerCancel`, is now called once in place of the up: on Photon where a press it follows ends without its
  up, a shell's cancel (both desktop shells' lost capture) and a second press, and on the web on the browser's
  `pointercancel`. No up follows it, and a canvas that hears only the cancel takes the press. Without the host's call
  three Photon tests fail, without the region the cancel-only one, and without the web's listener two specs. Proposed
  and archived through OpenSpec (`openspec/specs/raw-pointer`).
