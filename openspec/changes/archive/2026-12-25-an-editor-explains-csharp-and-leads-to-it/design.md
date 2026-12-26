# Design

## Prior art

- **Flutter**, **.NET MAUI** and **Blazor** have no code editor. DartPad asks the Dart analysis server, whose answers have the
  shapes of these contracts.
- **VS Code** asks each of these as a request of its own and draws whatever comes. Its folding falls back to the indentation when
  no provider answers, and a provider's answer replaces it whole, as this editor's does.
- **Roslyn's own language server** answers over services that are internal: `ISignatureHelpProvider`, `INavigationBarItemService`,
  the block structure and `IDocumentHighlightsService`.
- **OmniSharp** asks the public ones, and writes the rest itself: its signature help walks to the argument list and scores each
  overload by the types of the arguments.

`QuickInfoService` and `SymbolFinder` are public and asked here. The signatures, the outline and the folds are written over the
syntax tree and the semantic model.

## What was measured

A project of 108 files, a file of 1,130 lines asked, on a Mac with other builds running:

| | The same text, p50 / p95 | After a character, p50 / p95 |
|---|---|---|
| Signature | 0.3 / 0.9 ms | 16 / 22 ms |
| Hover | 0.9 / 1.4 ms | 14 / 18 ms |
| Definition | 0.1 / 0.1 ms | 11 / 13 ms |
| References | 1.1 / 1.4 ms | 25 / 30 ms |
| Symbols | 2.6 / 3.0 ms | 2.0 / 4.3 ms |
| Folds | 5.9 / 6.2 ms | 3.1 / 3.7 ms |

And what Roslyn answers:

- Its quick info says a closing brace with a span and no words, and a caret right after a name with what the dot after it leads
  to.
- An `override` leads to the member it overrides. A `var` leads to its type. `new` leads to its constructor.
- An alias's references are found twice each.
- Its lines are not an editor's: it ends one at a U+2028, which a verbatim string may hold.

## Decisions

**The syntax tree alone, where that is enough.** The symbols and the folds never wait for the semantic model, so a file that does
not compile has both, and each is a few milliseconds.

**A signature is composed, never cut out of a string.** The name, the brackets and each parameter are written in turn, so where each
parameter stands is known as it is written. `CodeSignatureParameter` had only its label, found in the signature's after the first
opening parenthesis, and a method that returns a tuple has one before its own. It takes the place now, as LSP's offsets say it.

**The overload that applies is the one the call binds to.** While the call is not whole nothing binds, and it is the first, by how
many it takes, whose parameters take the arguments written so far. An argument given by name is the parameter's of that name in each
overload, wherever it stands in it.

**A list that can call nothing leaves the panel to the one around it.** An array's index, a `nameof` and a name nobody declared have
no signature, and an answer of none closes the panel, which a comma does not open again.

**A list is one before C# reads it as one.** An editor closes the `[` of `d[` as it is typed, and where a statement starts C# reads
`d[]` as the type of an array. It closes no `<`, and C# reads `N<int, ` as a comparison and a comma it skips. Roslyn's own server
has a case for each, and so has this one. The empty brackets are read again with a word in them, which makes them an index and leaves
the next line its own, and the name of a type has no index to show. The type arguments are read back from the caret over the words a
type is written with, up to a name and its `<`, and are the arguments of a generic type or method of that name. A name that is a
value is being compared: `list.Count < ` says nothing of LINQ's `Count<TSource>`.

**A comment is read with what it inherits written in it.** An `inheritdoc` stands anywhere in a comment and may select a part of
another by its `path`, so each is replaced by what it takes, before any element is read. What a comment says itself comes first.

**The statements of a lambda are a place of their own.** The caret is inside the call the lambda is given to, and that call is not
what is being written. An expression's lambda leaves the panel open.

**A body folds onto the line that names it.** C# opens a brace on a line of its own, and the indentation's fold leaves the name,
the brace and `⋯` on two lines. Visual Studio leaves the name. The closing brace's line goes too when nothing goes on after it, and
stays before an `else` or a `while`.

**A place is where an app can go.** What is in an assembly, and what the project writes itself (the usings of a new project), is
left out.

**The implementation is what runs**: what implements the member, what overrides that, and the member itself when it has a body.

**A type definition goes through a collection of the framework** to what it is of: a `List<Circle>` and a `Task<Circle>` lead to
`Circle`.

**A contract's characters carry its name.** One class answers for a language, and two contracts with a member of one name share it. In .NET
the class's own `TriggerCharacters` served both without a word: with `['.']`, the panel no longer opened on `(`. In a page an explicit one
beside it has no name to be written under. The engine of VS Code answers it the same way: its completion provider has
`triggerCharacters` and its signature provider `signatureHelpTriggerCharacters` (`src/vs/editor/common/languages.ts`), as
`resolveCompletionItem` stands beside `resolveCodeAction`. A test reads every contract of the editor for a second member of one name.

### What was not chosen

- **Roslyn's internal services, by reflection.** They change with any release.
- **An outline that names a member with its parameters**, `Area(int by)`. A list filters by the name typed, and the contract has a
  detail for the rest.

## Risks

- The overload guessed while a call is not whole can differ from the one it ends up binding to. The panel shows how many there are,
  and the arrows go through them.
