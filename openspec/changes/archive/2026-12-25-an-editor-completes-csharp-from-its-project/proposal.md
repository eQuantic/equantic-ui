# An editor completes C# from the project it is about

Closes #2933, a sub-issue of #604 (`eQuantic.UI.Code.CSharp`: Roslyn behind every contract of the code editor).

## Why

A `CodeEditor` with C# in it completes the language's keywords and the words of the document. It does not know a type, so
nothing follows a dot. The contracts to say more are there (`ICodeCompletionProvider`), and an app that wants C# has to write
Roslyn behind them itself: compose its services, hold a project, carry each edit to it, and turn 3,600 of its entries into the
editor's.

## What changes

- A new opt-in package, `eQuantic.UI.Code.CSharp`. A developer adds it, says what the project is, and hands a file of it to the
  editor:

  ```csharp
  static readonly CSharpProject Project = new(new CSharpProjectSettings { Usings = ["MyApp.Shapes"] });

  new CodeEditor(text, "csharp") { Completions = [Project.File("Program.cs")] }
  ```

  No type of Roslyn is in what they write.
- `CSharpProject` holds the sources, the references and the settings a csproj would say, named as a csproj names them.
  `CSharpFile`, one file of it, is the provider. The text of the editor reaches the project with each question, as the lines
  that changed.
- What an entry's documentation says, and the text of one that writes more than its name (an `override`, an element of a
  documentation comment), is asked when the entry is selected. The entry says so (`WrittenOnceResolved`), and one accepted before
  the answer is written when it arrives.
- The service starts composing itself when a project is made, so the first question does not wait for it.

It runs in the process that has the project: a desktop app's own, or a server's. In a page it does not run at all, and eqc
refuses it there (EQ2010). Answering a page from its server is #2937.

## Impact

- **New package**, `eQuantic.UI.Code.CSharp`, surface class `contract`. It brings `Microsoft.CodeAnalysis.CSharp.Features`,
  about 14 MB of assemblies, so nothing references it for an app.
- `CodeCompletion` accepts nothing on a character typed over no word, unless the entry was preselected or moved to. Its twin moves
  with it.
- eqc, the runtime's own modules, the web realizer, the shells, the SDKs and the templates do not change. The core a page is served
  stays as it is: the twin is in the editor's module.
- An app that is published takes 37 MB more in a folder beside it, the .NET its code is completed from, and a trimmed one keeps
  Roslyn whole, about 40 MB.
- Public surface: the new package's, `CodeCompletionItem.WrittenOnceResolved` and `CodeCompletion.AcceptedLate`. Developer surface:
  none.
- Principles: the developer writes C# alone (§1), the SDK resolves what it can (the references of the running .NET, the implicit
  usings), and the engine's contracts stay free of the compiler (`AssemblyLayeringTests`).

## Not in this change

- Hover, signatures, definitions, references, symbols and folds (#2934), problems, colours, hints, formatting and rename (#2935),
  fixes and refactorings (#2936).
- A type whose namespace is not imported. Accepting one adds a `using` at the top of the file, and the editor accepts an entry
  as one edit on its line. Such entries are left out until it can.
