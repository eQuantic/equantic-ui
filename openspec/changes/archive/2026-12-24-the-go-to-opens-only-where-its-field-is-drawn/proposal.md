## Why

Closes #2640, found while the find bar was built (#1120), which had the same defect.

⌃G and ⇧⌘O (Ctrl+G and Ctrl+Shift+O) open the code editor's go-to field. The field's state lives in the controller, and
only `CodeEditor` draws it. Three hosts drive a controller and draw no field: a `CodeDiff`'s sides, a sheet's cell being
edited and a sheet's name box. There the chord was claimed, the field opened where nobody saw it, and while it was open
everything typed or pasted went on its text. The code looked frozen until Escape.

Two more came from the same state. F12 with several answers, or ⇧F12, opened the same unseen field in a diff whose app
gave its editor providers. And F12 that found nothing kept a message nobody drew, which Escape was then spent on, so a
dialog around a diff took two of them to close.

## What Changes

- **`CodeGoTo.HasField`** says whether the host draws the field and its message, as `CodeFind.HasBar` says it of the find
  bar. `CodeEditor` sets it, and an app that draws a field of its own over a controller sets it too.
- **With no field, `GoToLine` and `GoToSymbol` do nothing**, and `CanExecute` says so: the chord goes on to the app or
  the browser, and what is typed next is the code's.
- **With no field, several places are not listed**: the first the caret does not stand in is gone to, and F4 and
  ⇧F4 walk the others.
- **With no field, nothing found is not said**, and Escape goes on to whatever is around the editor.
- **A diff and a sheet are drawn again when an answer moves the caret**, which arrives after the key that asked.

For an app that draws a `CodeEditor`, a `CodeDiff` or a `Spreadsheet`: nothing to write. One that draws a go-to field of
its own over a `CodeEditorController` writes `editor.GoTo.HasField = true`.

The change reaches the code engine (`eQuantic.UI.Code`), its twin in the runtime and `CodeEditor`. `HasField` is the one
public member it adds, and none leaves. Of docs/PRINCIPLES.md it follows the rule that a component's defect is fixed for
every host that has it, and not for the one it was reported on.
