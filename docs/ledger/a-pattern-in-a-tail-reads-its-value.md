- **2026-12-26 · A pattern in a tail reads its value**: a Bug under #2901
  ([#3061](https://github.com/eQuantic/equantic-ui/issues/3061)). `xs?.Any(x => x is { Length: 1 })` threw a
  `ReferenceError` in the browser, and the build said nothing: a property pattern reads its member off a node eqc
  builds to stand for the value tested, and since #3017 the value of a built node was not found while the tail of a
  `?.` was converted, so the page read a name nothing declares. The node carries its value's mark now, and is read
  before anything held around it. Its name is one JavaScript refuses, so one written by its name again stops the
  build, where a page threw. It was in no release (`openspec/specs/transpiler-expressions`).
