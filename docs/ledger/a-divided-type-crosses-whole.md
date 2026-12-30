- **2026-12-30 · A type divided over its declarations crosses whole** ([#3287](https://github.com/eQuantic/equantic-ui/issues/3287)): eqc
  wrote a module for each declaration of a `partial` type and kept the first. A page whose `Build` stood in a second file had none, a
  method of the other half was `not a function`, and the build answered with a warning at line 1 (EQ1006), or, for two halves in one
  file, with the advice to write the type in one piece (EQ2009). A type's module is written from every declaration of it now, each half
  bound by the usings of its own file, and both diagnostics are gone. A diagnostic carried no file and took its module's, so a mistake in
  another half would have been told at a line of the wrong one: it carries its own. Two overloads of a static class were refused only when
  a page reached the class's first function, and are refused with any of them. The half .NET's regex generator writes is in the app's own
  type, so what `[GeneratedRegex]`, `[LoggerMessage]` and `[LibraryImport]` write stays on the server by the attribute, with nothing said.
