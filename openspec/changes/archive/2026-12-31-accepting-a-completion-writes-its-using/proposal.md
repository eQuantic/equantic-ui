# Accepting a completion also writes the using it needs

Closes #2947, a sub-issue of #604 (`eQuantic.UI.Code.CSharp`: Roslyn behind every contract of the code editor).

## Why

A person who types `Regex` in a file with no `using System.Text.RegularExpressions;` gets nothing from the list. Roslyn offers the
type: of the 3,582 entries it answers for a word, 3,301 are of namespaces the file does not import. Accepting one changes two
places, the name where the caret is and a `using` at the top, and an entry of the editor writes on its own line alone. So
`CSharpFile` leaves them out, writes an `override` without the usings its types need, and offers no `await` that would make its
method `async`, nor a conversion over a call written on several lines.

The Language Server Protocol has this as `additionalTextEdits`, so an app with a language server of its own meets the same wall.

## What changes

- **An entry carries edits away from the caret**, handed with the list or when it is resolved. Accepting it writes them and its text
  as one step to undo, once whatever the carets are, and the caret's line stays where it was on the screen:

  ```csharp
  new CodeCompletionItem("Regex")
  {
      Detail = "System.Text.RegularExpressions",
      AdditionalEdits = [new CodeTextEdit(new CodeRange(new CodePosition(1, 0)), "using System.Text.RegularExpressions;\n")],
  }
  ```

- **C# offers what a file does not import**, its namespace beside it, after what the file can see. Enter, Tab or a press writes the
  name and its `using`. No character typed does: a name is typed whole for many reasons, and a `using` nobody asked for is not one.
- **What was left out for the same reason is written**: the usings of an `override`, the `async` and the `Task` of the method an
  `await` is accepted in, and an `await` or a conversion that goes before a call written over several lines.
- Two entries of one answer are two entries, whatever they are called: `Timer` is in `System.Threading` and in `System.Timers`.

## Impact

- **`eQuantic.UI.Code`**: `CodeCompletionItem.AdditionalEdits`. The session, the controller and the folding hear of it.
- **`eQuantic.UI.Code.CSharp`**: no member. What it answers grows.
- **`eQuantic.UI.Server`**: nothing to declare. The edits cross with the entry, so a page's editor writes them too.
- The runtime's twins of the engine. The realizers, the shells, eqc and the SDKs do not change.
- No break in a signature. An app that lists `CSharpFile`'s entries by hand sees more of them.
- Principles: an app writes nothing to get this (§1), and a provider that answers edits that cannot be written is told, and nothing is
  written of its entry.

## Not in this change

- Roslyn's own snippets (`cw`, `prop`): the editor has its own, over the same names.
- Actions that add a `using` to a name already written (#2936).
