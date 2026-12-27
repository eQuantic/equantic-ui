## Why

Closes #3087, a part of the languages the code editor ships (#3082).

`CodeEditor`, `CodeBlock` and `CodeDiff` colour C#, TypeScript, Python, JSON and XML. Java, Kotlin, Go, Rust, C, C++, Swift and PHP
answer `CodeLanguages.PlainText`, so an article, a review or an editor that shows one has no colours, no comment command and no
words to complete.

## What Changes

- `CodeLanguages` gains `Java`, `Kotlin`, `Go`, `Rust`, `C`, `Cpp`, `Swift` and `Php`, found by name and by extension.
- `CurlyBraceLanguage`, the scanner C# and TypeScript share, asks a language for the shapes that are its own: how a string opens and
  ends, what a word is, what an attribute is, whether block comments nest, what separates digits.
- A language over `CurlyBraceLanguage` comments with `//` and `/* … */`, and has `true`, `false` and `null`, with nothing written.
- An attribute of C# whose arguments hold a bracket is coloured whole, and a list that starts a line is not taken for one.
- A template literal of TypeScript that goes on over lines no longer ends at a double quote.

**BREAKING**: a language of an app's own that derives from `CurlyBraceLanguage` overrides `StringEnd` in place of
`CloseMultilineString`, and `ScanNumber` is no longer static.
