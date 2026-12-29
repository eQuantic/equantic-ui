- **2026-12-29 · The console prints the text .NET prints**: two Bugs under #3142
  ([#3280](https://github.com/eQuantic/equantic-ui/issues/3280),
  [#3312](https://github.com/eQuantic/equantic-ui/issues/3312)). `Console.WriteLine("{0} of {1}", done, total)` printed
  `{0} of {1} 3 7` in the browser: the arguments went to `console.log` one by one, so a format kept its holes and a value
  was shown as JavaScript holds it, `true` in lower case and a date as an object. A format goes through `string.Format`'s
  one lowering now, with its diagnostics, and any other value is its text, but an exception whose class writes none of its own, which
  goes as it is: .NET prints its stack, and the browser's tools show it of the exception itself. A null array of values writes the holes as
  nothing, as .NET's console does and `string.Format` does not. `ConsoleConformanceTests` runs every overload .NET has on both sides
  and compares what each prints, and it found one nobody had listed, the `ReadOnlySpan<char>`. The runtime reads a format by
  .NET's grammar: `{0, -5}`, with a space after its comma, was left in the text, and a malformed one was printed where .NET throws a
  `FormatException` that says where it stopped, a `StringBuilder.AppendFormat` keeping what it appended before it. Each `Console.Write` is still a line of its
  own, since the browser's console leaves none open. Proposed and archived through OpenSpec (`openspec/specs/transpiler-bcl`).
