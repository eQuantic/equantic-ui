# Tasks

## 1. An anchored panel takes its own press on Photon

- [x] 1.1 Tests first: a panel's pressable, field, link, code surface and sheet take their press and pointer, with and
      without `OnDismiss`; a press on a `Menu`'s and a `Select`'s padding keeps it open; a nested panel; the web's panel
      above its scrim (`AnchoredPanelPressTests`, `ThePanel_StandsOverItsScrim_OnTheWeb`)
- [x] 1.2 `AnchoredPanelLayer` marks where the layer's regions of each kind start (`RegionMark`), and `PhotonHost`
      resolves a covered point over the layer's own regions before it swallows the press, in `Arm`, `CursorAt`,
      `ResolveLink` and `LinkAt`; a page's note under the panel and a page control's slop under it take no part
- [x] 1.3 The web's panel takes a press on what is no control of it, and moves no keyboard (`BuildAnchorPanel`,
      `lowerAnchored`)

## 2. The formula bar's hint

- [x] 2.1 Tests first, on the engine, the Photon host and the browser: a press that points from the bar keeps the hint,
      and any other blur closes it
- [x] 2.2 The bar's blur closes the hint; the host tells the sheet a press begins (`PressBegins`) before it moves the
      keyboard, the sheet remembers the hint was open then, and only `PointByPress` of that press brings it back

## 3. The pointed range's dashes on a resize

- [x] 3.1 A browser test that grows the window while a range is pointed, then `Spreadsheet.ViewportChanged` rebuilds
      while a range is pointed

## 4. Proof and archive

- [x] 4.1 Native.Engine, Web, Server and the runtime's tests whole; `./scripts/check-openspec.sh`
- [x] 4.2 Archive this change in its pull request
