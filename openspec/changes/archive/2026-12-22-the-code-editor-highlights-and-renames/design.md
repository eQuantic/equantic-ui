## Prior art

- **Flutter**, **Blazor** and **MAUI** have neither: no text field of theirs knows a symbol, and each leaves an
  editor of code to a package or to the browser. There is no shape of theirs to follow.
- **VS Code** is the model, as in every slice of the editor. It asks for the highlights 50 ms after the caret
  moves, drops them the moment the text changes, and asks nothing while the caret stays on a place already
  shown. The first provider that answers is taken, and an empty answer is an answer. With no provider it marks
  the same whole words of the text. Its rename asks where the name is, opens a field over it, applies one edit,
  and tells a refusal at the caret. Only the ideas are here.
- **The Language Server Protocol** gives the answers their shape: a highlight has a kind (text, read, write),
  and a rename answers edits by document.
- What differs: VS Code applies a rename to files it opens itself. This editor holds one document, so the edits
  in the others are the app's to make.

## Context

Everything an editor asks of a language service is a session on the controller: providers in a list, an answer
dropped when it comes too late, a failure raised apart. The marks over the code are `CodeDecoration`s, built for
the lines in view on every build. A replacement of many ranges as one undo step came with the find (#1120).

A controller is also a diff's side, a cell being edited and the sheet's name box, which draw neither a wash nor a
field.

## Goals / Non-Goals

**Goals:**

- Both, from the same C#, on the web and on Photon, driven by keys in a test with no screen.
- An editor with no language service still shows the word's other places.
- Nothing asked, and no key taken, where the host draws nothing.

**Non-Goals:**

- A preview of a rename before it is applied, and names proposed by the service: VS Code's later additions.
- The places in other open documents (VS Code's `multiFile`), which is the app's to know.
- A key that walks the places (VS Code's F7): F7 is the diff's own key here, and find walks the same places.

## Decisions

- **Two sessions, `CodeOccurrences` and `CodeRename`.** They share nothing but the caret, and an app hands a
  provider for one without the other. The first is not named after LSP's highlight, because in this engine a
  highlighter is what colours the syntax.
- **The host says it draws them**, as it says it draws the find's bar: `CodeOccurrences.Enabled` and
  `CodeRename.HasField`, both off until it does. F2 pressed in a diff's side goes on to the app.
- **The caret that moves with no edit asks; an edit drops.** A selection that moved because the text changed is
  typing, and VS Code's highlights go while a person types. A document is immutable, so one that is another
  object than the last time the caret moved says an edit came between.
- **The first provider that answers is taken**, in the order the app gave them, unlike the references, which are
  joined: two services that answer the same name would wash it twice, and the kinds may disagree. A provider says
  "not mine" with null. One that throws is reported and counts as null.
- **After the providers, the text answers**, `CodeWordOccurrenceProvider`, as the indentation answers for the
  folds: with no provider, and when each had nothing to say or failed. It finds the word with the find's own search, whole and in the same case, so the two never disagree about what
  a word is. Every place it answers is `Text`.
- **Read and written are two washes of the theme**, under the find's matches and the brackets, over nothing the
  person asked for: a mark the person asked for is never hidden by one they did not. The theme's subtle fills are
  not seen on the code's slab (1.02 to 1 for the find's own), and a wash strong enough to be striking takes a
  name's ink under 4.5 to 1. Measured on both modes, the muted ink at 12% and the primary at 9% are seen (1.15 to
  1.27) and keep every ink a name is written in above it, which `CodeRenameFieldTests` holds.
- **A rename's field is a session's state**, not the component's: `IsOpen`, `Name`, `Text`, `Accept`, `Close`.
  The component draws it under the name, so the name is still read where it stands, over it at the view's
  foot, and gives it the keyboard. It is a layer over the editor's frame and not a node in the code's surface,
  which would take its presses and its caret.
- **The text changing, or the caret leaving the name, ends a rename**, while it asks and while its field shows, as
  VS Code ends it. A rename applied to a text that changed under it writes in the wrong places. The code taking
  the keyboard back closes the field too, since a press on the name itself moves no caret; the keyboard going to
  another window does not, or a person who looks a name up elsewhere would come back to nothing. The code taking it
  before the field had it is a closing palette giving it back, and closes nothing: the field asks for it after. The
  field itself says when it has the keyboard (`FieldFocusChanged`), since the code may be without it already, as when a
  button asked for the rename. It is also why a caret the find bar moved closes the field and leaves the keyboard there.
- **An answer whose edits overlap, or leave the document, writes nothing** and is told as a failure. Half a
  rename is worse than none, and the person cannot see which half.
- **`CodeTextEdit` is one type for every edit a service answers.** The find's internal rewrite becomes it, and
  code actions and formatting (#1122) answer with it too. `CodeDocumentEdit` is the edits of one document, named
  as `CodeLocation` names it: null for the editor's own.
- **The other documents' edits go out after this one's are written and told**, in one event with all of them, so an
  app applies them together or not at all, and one that saves its files then has this one's new text.
- **The component hands every kind of provider to its session through one method.** Seven copies of the same four
  lines stood there, and two more would have followed.

## Risks / Trade-offs

- The text's answer walks the document each time the caret rests on another word. → It is the find's search over
  plain text: 100,000 places in 50,000 lines take 15 ms in the browser's twin, after the pause and never while
  typing.
- An editor that marked nothing now washes words. → It is what every code editor does, and one property turns it
  off.
- An app that ignores `OnEditRequested` loses the edits in other documents. → The wiki says so beside the
  provider, and the event carries the whole answer.
