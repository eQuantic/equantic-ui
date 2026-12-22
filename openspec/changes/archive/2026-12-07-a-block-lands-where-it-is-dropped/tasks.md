## 1. The vocabulary (#2118)

- [x] 1.1 `DropZone`, `DragItem`, `ZoneDrop`, `ZoneAnnouncements` and `ZonePlacement` in Primitives, the two visits and
  the child slots, declared in the change's `PublicAPI.Unshipped` files
- [x] 1.2 `UI.DropZone` and `UI.DragItem`, and `SdkStrings.Zones` in English, Spanish and both Portugueses
- [x] 1.3 `ZonePlacement`'s C# tests, and its transpiled twin's in `drop-zone.spec.ts`

## 2. The web, by pointer and touch (#2118)

- [x] 2.1 `LowerDropZone` and `LowerDragItem` with their TypeScript twins, and the realizer's tests
- [x] 2.2 `dom/drop-zone.ts`: the pickup by mouse and by finger, the copy, the place snapped and reported, the guard,
  the drop, Escape and the edge scroll, with `drop-zone.spec.ts` covering each, and the swallowed click
- [x] 2.3 The dashboard's week moves its events by mouse and by finger in a browser, at 390 and 1280 px: in Chrome, a
  mouse moved an event to another day and time, a click without travel opened it, a closed day refused it, a held
  finger carried one and a swipe did not; the carried event stays dimmed while the page builds again at each report

## 3. The keyboard and the reader (#2119)

- [x] 3.1 Space, the arrows, Enter, Escape and Tab in `dom/drop-zone.ts`, the guard passed over, each step said in the
  app's words, with `drop-zone.spec.ts` covering each key
- [x] 3.2 The dashboard's week moves its events by keyboard in a browser, with each step heard

## 4. Photon (#2120)

- [x] 4.1 `EmitVisitor.Zones` and `PhotonHost.Zones`: the pickup, the copy, the place, the guard, the drop and the keys,
  with the host's tests reporting the same drops as the web's
- [x] 4.2 The Photon studio's week moves its events by mouse and by keyboard in the desktop app: dragged by hand in
  the window after the merge, by mouse (another day, a snapped time, Wednesday refused, a press that opens) and by
  keyboard (Space, the arrows past Wednesday, Enter, Escape). Its hour lines and its landing outline drew on Photon
  only after #2125

## 5. Documentation

- [x] 5.1 The wiki's Components page in every language, a row in `docs/FLUTTER-PARITY.md`, and the ledger entry
