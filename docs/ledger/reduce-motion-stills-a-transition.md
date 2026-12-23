- **2026-12-22 · In a browser, Reduce Motion draws a transition's new value at once**
  ([#2673](https://github.com/eQuantic/equantic-ui/issues/2673)): Photon always did, and the web ran every transition as
  written, 82 of them on the dashboard's home page with the setting on or off. Each time the SDK writes on a transition,
  its delay included, is now multiplied by `--eq-motion`, which the token sheet brings to 0 under
  `prefers-reduced-motion`, so an open page follows the setting with no render and the server writes the same bytes for
  everyone. A rule that took transitions away was refused: it would reach the ones a page writes itself through
  `HtmlElement`. Proposed and archived through OpenSpec (`openspec/specs/motion`).
