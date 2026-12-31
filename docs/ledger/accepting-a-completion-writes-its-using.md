- **2026-12-29 · A name taken from the list brings its import**: a Task under #604
  ([#2947](https://github.com/eQuantic/equantic-ui/issues/2947)). `eQuantic.UI.Code.CSharp` left out the types a file does not import, since
  an entry wrote on its own line alone and a name with no `using` does not compile. An entry says now what it writes away from the
  caret (`CodeCompletionItem.AdditionalEdits`), and the editor writes it and the entry as one undo step: once, whatever the carets,
  with the caret's line held where it was in the view and what is folded left folded. Edits that cannot be written beside the entry
  write nothing at all. The package offers every type and extension method the project's references have, a word 3,300 more than
  it did, each with its namespace beside it and after what the file sees. The same split of Roslyn's change writes the `async` of the
  method an `await` goes in, the `using`s of a method to override and an `await` before a call that starts lines above, which were
  left out or written halfway. Two entries of one answer with one label are two, where the second was dropped as the first one's
  copy (`code-completion`, `code-csharp`).
