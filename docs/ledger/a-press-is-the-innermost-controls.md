- **2026-12-24 · A press is the innermost control's under it, on the web and on Photon**: in a browser a click ran every control
  around the one a person pressed, so a button in a row pressed the row, a link in a card opened its page and the card, and a field
  in a link took the caret and left the page. On Photon a link or a field in a pressable gave its press to the pressable. The
  innermost control takes it now and nothing around it runs or looks pressed, as Flutter's arena has it, and a control that takes
  none, disabled or with nothing to run, leaves it to the row or the link around it
  ([#2747](https://github.com/eQuantic/equantic-ui/issues/2747)). A pressable whose whole content is one control goes on being
  that control, and one whose whole content is a `Link` runs and then the link is followed, which is how a menu closes with the
  link a person follows in it. Nothing stops the browser's event: an element an app writes by hand still hears every click. The app's
  router reads a click as it comes up now, where a control inside the link has said it took it. And an open anchored panel takes
  the pointer over its whole box, as on Photon: one that held words and no box, in a row, let a press through to the page under
  it. On Photon a link or a field in a dialog, a bottom sheet or a drawer closed the layer instead of taking its press, since the
  scrim that closes it was asked first ([#2863](https://github.com/eQuantic/equantic-ui/issues/2863)): what is drawn in front takes
  it. In a browser a dialog or a bottom sheet declared in a box, or at a page's root, did not close by its scrim: the layer that
  centres the card took the press, and it takes none now. Proposed and archived through OpenSpec
  (`openspec/specs/hit-targets`, `openspec/specs/interaction-states`, `openspec/specs/gesture-recognizers`,
  `openspec/specs/screen-reader-parity`).
