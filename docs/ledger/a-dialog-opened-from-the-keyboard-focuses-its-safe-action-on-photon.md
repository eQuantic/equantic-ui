- **2026-12-15 · On Photon, a dialog opened from the keyboard is held to focusing its safe action**: #2104's work saw a
  copy of the dialog leave the keyboard nowhere when it opened ([#2099](https://github.com/eQuantic/equantic-ui/issues/2099)).
  Measured on the real `Dialog` through `PhotonHost`, opened with Enter from the page's button: main focuses the `Ghost`
  action it marks, and Enter on reflex keeps, with the safe action first or last, and so does the commit before #2104.
  The host has done it since #1813 moved the focus into a layer that opens. New cases hold it on the component itself:
  they fail when the host lets the first stop win over the marker, the safe action last, and when nothing moves the
  focus into the layer.
