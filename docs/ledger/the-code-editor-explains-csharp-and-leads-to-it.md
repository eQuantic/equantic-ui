- **2026-12-25 · The code editor explains C# and leads to where it is written** ([#2934](https://github.com/eQuantic/equantic-ui/issues/2934),
  the second part of [#604](https://github.com/eQuantic/equantic-ui/issues/604)): the `CSharpFile` an editor completes from also answers its
  hover, its signature help, its definitions and references across the project's files, its symbols and its folds. Roslyn publishes the
  first and the places. The signatures, the symbols and the folds are written over the syntax tree and the semantic model, since the
  services Roslyn has for them are internal. A signature says where each parameter stands (`CodeSignatureParameter.Start`), because a
  label searched for in `(int A, int B) Of(int A, int B)` is found in the tuple first. The signature contract's characters carry its name
  (`SignatureTriggerCharacters`, [#3016](https://github.com/eQuantic/equantic-ui/issues/3016)): a class that answers completion too shared one
  list between the two in .NET, and could not be written in a page. Proposed and archived through OpenSpec
  (`openspec/specs/code-csharp`, `openspec/specs/code-signature-help`).
