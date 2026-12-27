- **2026-12-27 · The code editor ships the languages written with braces**: Java, Kotlin, Go, Rust, C, C++, Swift and PHP,
  each a table of words and the shapes that are its own over the scan C# and TypeScript share. A string is one start and
  one state now, asked in one place, so a raw string that closes with its own delimiter goes on over lines with nothing
  added to the scan. A quote in an expression of a string opens a string of its own, `"${names.join(", ")}"`, and does not
  end the one around it. Reading the repository's own 5,844 files before and after found three faults C# and TypeScript
  had: a template ended at a quote of its own expression or of its second line, an attribute at the first closing bracket
  in its arguments, and `map.get(key)` was drawn as the word `get`. The same samples are read under .NET and in the browser
  ([#3087](https://github.com/eQuantic/equantic-ui/issues/3087)).
