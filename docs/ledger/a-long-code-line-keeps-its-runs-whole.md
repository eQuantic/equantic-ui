- **2026-12-22 · A code line wider than its view keeps every run whole on Photon**: `CodeBlock` sized its code to the
  widest line without the 12 dp of padding the line's row gives it on either side, so that line was about 17 dp short
  of room, and the row took it back from its texts, an ellipsis in each run (`priva… readon… Li…`), before the view
  scrolled over what was left. The code is as wide as its widest line and the padding now, a folded header and its
  marker included. The web drew the same tree whole, and scrolls 24 px further. Proposed and archived through
  OpenSpec (`openspec/specs/code-editor`), [#2589](https://github.com/eQuantic/equantic-ui/issues/2589).
