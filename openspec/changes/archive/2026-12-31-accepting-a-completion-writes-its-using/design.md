## Context

`CodeCompletion.Accept` writes one text over one range, around every caret. A range that is not on the caret's line cannot be
written around the other carets, so an entry has only its line. Everything Roslyn's `CompletionChange` says beyond that is dropped
in `CompletionQuestions`: `IsUnlisted`, `WithoutUsings`, `IsOnLine`, `MakesItsMethodAsync`.

## Prior art

- **Flutter** has no code editor. The Dart analysis server behind DartPad and every other Dart editor lists what a library does not
  import, marks it with the library it is in, and leaves the import's edit to be worked out when the entry is selected
  (`handler_completion.dart`, `DartCompletionItemResolutionInfo`). It lists them only to an editor that can write such an edit.
- **Blazor** and **.NET MAUI** have no code editor and nothing of this kind.
- **The Language Server Protocol** has `CompletionItem.additionalTextEdits`: for text unrelated to the caret, with an import at the
  top of the file as its example. None may overlap the entry's own edit nor another, the same place included. A client says which
  members may come with the resolve.
- **VS Code** (`suggestController.ts`, `_insertSuggestion`) writes them before the entry's text, between the same two undo stops, and
  keeps the caret's line where it was on the screen. When they come after the text was written, it writes them only if nothing
  was changed before them meanwhile, and otherwise leaves the name without its import.
- **Roslyn** gives an entry of a namespace that is not imported a sort text that starts with `~`, and the namespace beside its name
  (`ImportCompletionItem.cs`).

Taken from them: the member and its rules (LSP), the order of writing, the one step and the line held (VS Code), the edit worked out
for the entry selected alone (Dart). Done differently: an entry whose edits come late is not written until they do (#2933 has the
mechanism, `WrittenOnceResolved`), so no name is left without its import.

## What was measured

Roslyn 5.9.0 over the 172 references of .NET 10, on a Mac with other builds running:

| Asked | Entries | Not imported | First | Then |
|---|---|---|---|---|
| A word of three letters | 3,582 | 3,301 | 755 ms | 9 to 20 ms |
| After a dot, on an array | 112 | 88 | 199 ms | 10 ms |
| An attribute | 397 | 391 | 28 ms | 5 ms |

The entries are worked out today and thrown away, so listing them asks Roslyn for nothing more. What one writes took 1 to 4 ms, too
much for each of three thousand and nothing for the one selected.

| What is accepted | What Roslyn changes |
|---|---|
| `Regex` | `using System.Text.RegularExpressions;` in its place among the usings, and the name |
| `await` in `void M()` | `async ` before the type, `Task` over `void`, and the word |
| `await` in `() => aw` | `async ` before the lambda, and the word |
| `await` after a call over two lines | `await ` where the call starts, and nothing over `.aw` |
| `(byte)` after a call over two lines | `((byte)` where it starts, and `)` over the dot |
| `override SendAsync` | three usings, and the method |

In every one, a part of the change stands at the caret and the others do not.

## Decisions

### An entry has one text at the carets and any number of edits away from them

`AdditionalEdits` is a list of `CodeTextEdit`, the type a formatter answers. They stand in the document as it was when the provider was
asked, as `Replacing` does, and are carried through what is typed until the entry is accepted. As a mark is: what is typed right
where a `using` goes is not taken by it.

*Instead of* one list of edits with the caret's among them, as Roslyn has it: the text at the caret goes in at every caret, and the
edits away go in once.

### They are written first

The controller writes them, then runs what accepting did before, inside one step. The entry's place is taken as columns around the
caret, which no edit away from it changes, so the text, the snippet and the other carets need to know nothing of what was written
above them. Written after, every stop of a snippet and every caret would be carried once more.

An edit can stand right where the caret is. With a word before the caret the edit goes after the entry, since the caret stays at the
end of its word. With nothing before it, as in an empty file, the edit goes before the entry, which is where an import belongs. So it
is with a list asked for before the first letter: the edit stays before what is typed there since, or the word would be written and
then its `using`, on one line.

What an entry replaces is on the caret's line, as LSP asks of it. A provider whose change starts on a line above gives what is above
as an edit away from the caret.

A snippet's session starts once the step is heard, as it does today, or it would carry its stops through the edits that made them.

### The caret's line stays where it was on the screen

The view moves by as much as the edits moved the caret's line, and what the text itself adds moves it no further. Formatting keeps the
line the same way.

### What is folded stays folded

An edit that reaches a hidden line shows it, since a person is writing there. Nobody is writing at the usings, and a group of them
folded away would open at each type accepted. So an edit away from the caret moves the folds and opens none.

### What cannot be written is said, and nothing is written

Edits that overlap, or stand outside the document, are a provider's mistake. The session raises `Failed` and writes nothing of the
entry, as it does with a formatter's. Writing the name alone would leave code that does not compile and say nothing of it.

A document of one line takes them without their line breaks, as it takes what is pasted. It refuses an entry whose own text breaks a
line, and then the edits with it.

### Two entries of one answer are two

The list joins entries of one label and one text, whichever provider they are of, because the document's words and the language's
offer the same names. A provider that offers a label twice means two things by it. So an entry joins an entry of another
answer and never one of its own. A list asked again at each letter finds the one selected by what is said beside it too, or the
second `Timer` would become the first as the next answer lands.

### C#: the part at the caret is the entry's, and the rest goes with it

`Written` splits a change by that alone. A change that stands on the caret's line and stays on it is still written as one, which is
what puts `await` before a call at every caret. One whose part at the caret takes the place of the word alone is split there too: in
`void M() { aw }` the method that goes with the word is not every caret's, and written as one it went over the header of the method
another caret was in. With that, four rules about what to leave out go, and what is left out is Roslyn's own snippets.

A change with no part at the caret is not written by halves. Roslyn answers one for the sign `+` before a call over several lines,
whose text would be written far from where the person types, so the entry is not offered. It also answers an empty change at the
file's start for a provider of its own that failed, and accepting that entry raises `Failed` and leaves the text as it was.

- **They are listed after what the file sees.** Every one has the same sort text, after any name, so among entries that match a
  word as well they come last, in the order of their names. Roslyn's own (`~Name Namespace`) would be a text of its own for
  each entry, and what a served list sends once for the entries alike would be sent for each. It would also come before a name that
  starts with an accented letter.
- **A better match is still first.** `Reg` finds `Regex` before `ReadOnlyGroup`, imported or not. A type typed whole is the first of
  the list, whatever the longer names are, so the entry selected is never another one. A list cut short, as a server's is, may leave that
  type out until the next answer, and the first is then a longer name of the file's own. So no character takes an entry that a type
  not imported begins, unless the place expects it, as before.
- **No character takes one.** `Socket ` is typed for a name of the person's own as often as for the framework's. Enter, Tab and a
  press are asked for.
- **The namespace stays beside the name** once it is resolved, where another entry shows its signature. It is what tells one `Timer`
  from the other, and what will be written. The signature goes first in the documentation.

### C#: an entry is asked for where its own list was

Roslyn keeps the types nobody imported in one index for the process, and `CompletionContext.AddItem` writes a list's place on the very
entry of the index. The next list, of another file or of another person's editor, writes its own over it. What the first entry
writes is then worked out at the second list's place: the wrong stretch of the file, or past its end, which throws. Roslyn turns off
a provider that throws, so no type that is not imported was offered again until the process ended.

So what an entry writes is asked with a copy of it, placed where its own list was. The copy is made for the one selected, never for the
three thousand listed.

*Instead of* asking for the list again and copying at once, with public members alone: another list can come in between, and more often
the busier a server is. *Instead of* one list at a time: every editor of a server would wait for the others'. The setter of an entry's
place is internal, so the copy is placed with .NET's `UnsafeAccessor`, and a Roslyn that renames it fails the test that accepts an entry.

## Risks

- A longer list costs more on a key. Measured on a loaded laptop, a key that narrows 3,582 entries takes 1.3 ms at the median and 3.6 at the 95th
  percentile, and 0.1 and 0.3 over 281. On a page the server cuts a list to its 200 best, as it did, so a list weighs up to 32 kB and 3 kB on the
  wire, where the word `Console` had 12 and 1.5. A list that was cut is asked for again at the next letter: five answers for that word, where
  there was one, 20 to 28 ms each on a runner.
- A word nothing in the file matched closed the list, and now a type somewhere may match it, so Enter takes it. Roslyn answers
  nothing where a name is declared, and one undo gives the word back.
