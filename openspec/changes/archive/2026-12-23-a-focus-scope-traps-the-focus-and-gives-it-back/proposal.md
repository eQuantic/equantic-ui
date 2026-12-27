## Why

Closes #1899, slice 3 of #1565 (a component holds a focus object and moves the focus with it), a sub-issue of
#194 (pointer, gestures and focus), itself under the block catalog #190. Slice 1 (#1897) made a modal layer a
closed-loop scope of the one focus walk, and slice 2 (#1898) gave the walk its directions. Slice 4 is #1900.

Where Tab goes inside a dialog is decided once. Where the focus goes when the dialog OPENS and when it CLOSES is
still decided twice, by `dom/focus-trap.ts` in the browser and by `PhotonHost.ModalFocus.cs` on Photon: which
control takes it, what is recorded, which of several layers closing together gives it back, and what happens when
the opener is gone. The two copies already differ. The browser leaves a focus the user moved elsewhere where it is
(#1185) and Photon takes it back, and an opener that became disabled gets the focus back on Photon's place rule and
loses it in the browser, whose `focus()` does nothing.

The first control of a layer is chosen by `Pressable.InitialFocus`, a flag on one node and on `Button`. A text field,
a link or a control of the app's own cannot be the first, although `Focus(autofocus: true)` already says exactly
that about any subtree.

The general capability: **a focus scope takes the focus when it opens over the page, keeps it, and gives it back,
decided by the one `FocusManager` on every target**.

## What Changes

- **The manager is handed every modal layer, bottom to top**, not only the topmost: each with its scope, where it
  is, and whether it is on screen. From one frame to the next it sees which opened and which closed, and it decides
  the focus into a layer, the record of the opener, the return, and the stop that takes the place of an opener that
  is gone. The two realizers keep no decision of their own: they land on the answer.
- **BREAKING: `Pressable.InitialFocus` and `Button.InitialFocus` go.** The first control of a layer is the one under
  `Focus(autofocus: true)`, Flutter's idiom, around any child. `Dialog` marks its safe action so. The browser's
  `data-eq-initial-focus` attribute goes with them.
- **BREAKING: `FocusManager.Attach(stops, modal, modalPosition)` becomes `Attach(stops, layers)`**, with a new
  `ModalLayer` record. A realizer calls it, never an app.
- **The same answer on both targets** where they differed: a layer that closes while the focus is on a control outside
  it leaves the focus there on Photon too, and an opener that may no longer take the focus gives its place in the
  browser too.
- **A page that builds an `Overlay` has the focus walk in the graph it preloads**: the overlay's lowering is a module
  of its own that imports the driver, as `Focus`'s is, where the first layer to open used to ask for it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `modal-focus`: the focus into a layer comes from the scope's autofocus, and the return and its rules are one on
  every target.
- `focus-traversal`: autofocus in a layer that opens, and which pages download the walk.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `ModalLayer`, `FocusManager.Attach`, `FocusMove`, and
  `Pressable.InitialFocus` removed. **Components**: `Button.InitialFocus` removed, `Dialog` uses `Focus`.
- **Runtime**: `dom/focus-trap.ts` goes, `dom/focus-manager.ts` reads the markers and lands on the manager's answers,
  `dom/focus-commit.ts` keeps the opener until that driver has arrived, and `Overlay` moves to `shared/overlay-nodes.ts`
  with its lowering in `shared/lowering/overlay.ts`. The transpiled twins follow.
- **Photon**: `PhotonHost.ModalFocus.cs` goes, and `PhotonHost.Focus.cs` hands the layers over.
- **An app** that set `InitialFocus` wraps the control in `Focus(autofocus: true)`: the wiki's Upgrading says so.
