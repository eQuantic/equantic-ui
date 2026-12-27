- **2026-12-27 · A cast to a class checks its value in the browser**: a Bug under #2901
  ([#3050](https://github.com/eQuantic/equantic-ui/issues/3050)). `(string)o` over a decimal was the decimal, and `(Dog)animal`
  over a cat went on as a cat C# had promised was a dog, so a wrong cast showed up later, at a member the value has not, or
  never. Each throws .NET's `InvalidCastException` now, with its words, where C# runs the cast. #2488 had done it for an
  unboxing alone. The check stands in the one table of conversions, so a `foreach` that names its items' type and
  `Cast<Dog>()` have it too, and it asks what `is` asks. What the browser cannot tell apart passes as it did. The
  twins the runtime carries write no check, as .NET's suites prove their casts and the core would have named the whole
  vocabulary to ask (`openspec/specs/transpiler-expressions`).
