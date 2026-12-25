## Why

Closes #1900, slice 4 of #1565 (a component holds a focus object and moves the focus with it), a sub-issue of #194
(pointer, gestures and focus), itself under the block catalog #190. Slices 1 to 3 (#1897, #1898, #1899) gave the
vocabulary one `FocusManager`, run by Photon and, transpiled, by the browser.

The controls that need the keyboard most are still outside it. A text field takes the focus by a flag of its own
(`TextEntry.Autofocus`) and tells it by a callback of its own (`OnFocusChanged`). A code surface and a sheet ask for it by
a counter their model grows (`FocusVersion`) and are told by a method the host calls (`FocusChanged`). Each target keeps a
second system for them: `PhotonHost.AdoptAutofocus` and `AdoptFocusRequests`, and in the browser a `mounted` hook, a table
of versions per model and the textarea's own `focus` and `blur`. An app that holds a `FocusNode` cannot hand it to a field,
cannot ask a field for the focus, and cannot walk from one to another by naming them.

The general capability: **every control that takes the keyboard takes it from a focus node, decided by the one
`FocusManager` on every target**.

## What Changes

- **A field is given a node.** `TextInput`, `FormInput`, `NumberInput`, `MoneyInput`, `DatePicker` and `SearchField` take
  `focusNode:` and `autofocus:`, as Flutter's `TextField` does: `email.RequestFocus()` puts the caret in the e-mail field,
  and `email.HasFocus` says whether it is there. Around a bare `TextEntry` it is `Focus(TextEntry(…), focusNode: name,
  autofocus: true)`, the same node that goes around any child.
- **BREAKING: `TextEntry.Autofocus`, `TextEntry.OnFocusChanged` and `TextInput.OnFocusChanged` go.** Write
  `Focus(field, onFocusChange: Check)`.
- **An editor and a sheet have a node.** `CodeEditorController.FocusNode` and `SheetController.FocusNode`:
  `editor.FocusNode.RequestFocus()`.
- **BREAKING: `RequestFocus()` of both controllers, `CodeSurface.Autofocus`, and `FocusVersion` and `FocusChanged` of
  `ICodeSurfaceModel` and `ISheetSurfaceModel` go.** A surface's model holds a `FocusNode`, and hears its `Changed`.
- **An autofocus takes the focus from a button, and never from someone typing.** A field that appears after a press takes
  the keyboard although the pressed button has it, as a field does today. One that appears while somebody types in another
  field of the same scope leaves them there, which today it does not.
- **A window that loses the keyboard takes it from its nodes and gives it back**, on the desktop shells as in the browser:
  a completion list closes, a field that was left shows its error, a sheet dims its selection, and the control that had the
  focus has it again when the window comes back.
- **Tab into a single-line field on the web selects its text**, as the browser's own Tab does. The walk used to leave the
  caret at the start.
- **On Photon a surface the walk reached takes what is typed.** Tab lands on an editor and the next Tab still goes on. Any
  other key the editor takes, and any text, now enters it, where the person had to press Enter first.
- **A field inside a composite is known to the walk on Photon.** A tree's rename field stands inside its `Navigable`, and a
  node around it could be neither asked nor told.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `focus-traversal`: autofocus and the text being typed, a window that loses the keyboard, the text a Tab selects, a field
  inside a composite, and which pages download the walk.
- `text-entry`: the caret and the selection of a field given the focus by a node.
- `component-factories`: the fields' arguments.
- `code-editor`: the controller's node, and what enters a surface the walk reached.
- `spreadsheet`: the controller's node, and those of the formula bar and the name box.
- `layout`: the size the host of a `Focus` takes from its child.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `TextEntry`, `CodeSurface`, `ICodeSurfaceModel`, `ISheetSurfaceModel`,
  `TraversalStop`, `FocusManager` (`Suspend`, `Resume`). **Engines** (`eQuantic.UI.Code`, `eQuantic.UI.Sheet`): the
  controllers, the formula bar, the name box, the go-to field. **Components**: every field, `CodeEditor`, `CodeDiff`,
  `TreeView`.
- **Runtime**: `lowering/text.ts`, `code-surface.ts` and `sheet-surface.ts` lose their focus systems,
  `dom/focus-manager.ts` gains the window's focus and the caret of a landing. The reconciler's `eq:mounted` hook, which
  only these used, goes. The server's lowering writes the same marks.
- **Photon**: `AdoptAutofocus`, `AdoptFocusRequests` and their tables go. The macOS and Windows shells tell the host when
  the window loses and gets the keyboard.
- **A page with a text field downloads the focus walk**, preloaded with its graph. Its size is measured in this change.
- **An app** that set `autofocus` or `onFocusChanged` on a `TextEntry`, `onFocusChanged` on a `TextInput`, or called
  `RequestFocus()` on a controller changes that line: the wiki's Upgrading says each.
- **Principles** (docs/PRINCIPLES.md): one concept written once, a capability is a node around any child, the vocabulary
  speaks no target's language, no member survives to keep an old shape alive.
