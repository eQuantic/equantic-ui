## 1. The manager's decision

- [x] 1.1 `ModalLayer(Scope, Position, OnScreen)` and `FocusManager.Attach(stops, layers)`: the modal scope is the last layer
      on screen, a new layer has opened, a missing one has closed
- [x] 1.2 The opener recorded at the first report after a layer appears, with its place beneath the layer
- [x] 1.3 Into a layer: the asked node, the autofocus node, the focused child, the first stop, the layer's position; the move
      says it enters, and the same question brings an escaped focus back
- [x] 1.4 The return: which closed layer gives, the opener or its place, a focus outside every closed layer left alone, the
      opener watched until the focus moves, and an app's ask that lands first
- [x] 1.5 Cases of `focus-traversal.fixture.json` for each rule of 1.1 to 1.4, run on the C# manager and on its transpiled
      twin, each failing with its rule taken out

## 2. The realizers land on it

- [x] 2.1 Photon: `PhotonHost.ModalFocus.cs` goes; the host hands the layers over, reports before a field takes the focus,
      and shows the ring on a return as it showed when the layer opened (`ModalFocusTrapTests`, `ModalFocusReturnTests`)
- [x] 2.2 Web: `dom/focus-trap.ts` goes; `dom/focus-manager.ts` reads the markers, lands on the entry in the next frame
      and on the return in the pass, and brings an escaped focus back; `dom/focus-commit.ts` keeps the opener and holds the
      focus on the layer until the driver arrives (`modal-focus.spec.ts`, `focus-manager.spec.ts`)
- [x] 2.3 Web: `lowerOverlay` in `shared/lowering/overlay.ts`, an owner of its own that imports the driver

## 3. The start of a layer is said with `Focus`

- [x] 3.1 `Pressable.InitialFocus`, `Button.InitialFocus` and `data-eq-initial-focus` go, in C# and in the runtime
- [x] 3.2 `Dialog` wraps its safe action in `Focus(autofocus: true)`
- [x] 3.3 A dialog whose first control is a text field's neighbour, a link and a control of the app's own, on both targets

## 4. Proof and documentation

- [x] 4.1 End to end in Chromium and Firefox and through the Photon host: a dialog opened by a pointer, by Enter and by a
      shortcut, its return, a deleted row's place, two dialogs closing together; a menu's item in
      `menu-dialog-focus.spec.ts` and `ModalFocusReturnTests`
- [x] 4.2 The served runtime's delta, and the core's size before and after
- [x] 4.3 `docs/FLUTTER-PARITY.md`'s row, `docs/LEDGER.md` through `docs/ledger/`, the public API files
- [x] 4.4 The wiki, in five languages: Interaction, DeclarativeSurface and Upgrading say `Focus(autofocus: true)`
