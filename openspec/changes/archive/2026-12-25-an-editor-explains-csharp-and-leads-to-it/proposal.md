# An editor explains C# and leads to where it is written

Closes #2934, a sub-issue of #604 (`eQuantic.UI.Code.CSharp`: Roslyn behind every contract of the code editor).

## Why

A file of a `CSharpProject` completes, and says nothing else. The person reading C# in an editor cannot ask what a name is, which
overload a call takes, or where a method is written, and the editor folds C# by its indentation. Each of these has a contract in
the engine already, and an app that wants one writes it over Roslyn itself.

## What changes

- `CSharpFile` answers the hover, the signature help, the definitions, the references, the symbols and the folds.
  An app hands the same object to each parameter:

  ```csharp
  var file = Project.File("Program.cs");
  new CodeEditor(text, "csharp")
  {
      Completions = [file], HoverProviders = [file], SignatureProviders = [file],
      DefinitionProviders = [file], ReferenceProviders = [file], SymbolProviders = [file], FoldProviders = [file],
  }
  ```
- `CodeSignatureParameter.Start` says where a parameter stands in its signature's label, for a language service that knows. The
  label is searched for it otherwise, as it is today.
- **BREAKING**: `ICodeSignatureProvider.TriggerCharacters` and `RetriggerCharacters` become `SignatureTriggerCharacters` and
  `SignatureRetriggerCharacters` (#3016). A completion provider names a `TriggerCharacters` of its own, so a class that answers both, as
  `CSharpFile` does, shared one list between them, and could not tell them apart in a page (EQ1007).

## Impact

- The package's public surface grows by the six contracts `CSharpFile` answers. The engine's grows by
  `CodeSignatureParameter.Start` and trades two names, and its twin moves with it.
- eqc, the web realizer, the shells, the SDKs and the templates do not change.
- Principles: the developer writes C# alone (§1). Nothing here names a type of Roslyn.

## Not in this change

- What the compiler reports, the colours, the hints, the formatting and the rename (#2935).
- Going to a member of an assembly. There is no text to go to, and writing one from its metadata is a decompiler's work.
- Where a name occurs in its file, read or written. The editor asks for it with #1121, and #2935 answers.
