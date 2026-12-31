- **2026-12-31 · Generic code writes only a text it can tell**: a Bug under #3142
  ([#3365](https://github.com/eQuantic/equantic-ui/issues/3365)). `Show(Tone.Cold)` over `string Show<T>(T value) => $"<{value}>"` wrote `<cold>`
  in the browser and `<Cold>` in .NET, a float the digits of a double, and a list a function answered `(1)`, since JavaScript is handed no type
  argument and those values have no place to keep the text they would be told. The walk that finds what generic code compares (#3290) finds what it
  writes too, so the code that closes the parameter over such a type fails the build there (EQ2004), and says to hand the text or a
  `Func<T, string>`. A record closed over one, `Boxed<Tone>`, is written by the type the code names instead, and answers as .NET does. Proposed and
  archived through OpenSpec (`openspec/specs/transpiler-bcl`).
