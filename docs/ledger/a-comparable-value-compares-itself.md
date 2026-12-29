- **2026-12-29 · `CompareTo` through `IComparable<T>` crosses**: a Bug under #3142
  ([#3290](https://github.com/eQuantic/equantic-ui/issues/3290)). `a.CompareTo(b)` over a type parameter held to `IComparable<T>`,
  and over a value held as the interface, was EQ2004, so a `Most<T>(T a, T b)` did not build. The value compares itself now, a
  number, a text, a date and a tuple as .NET's do and a type of the app's by its own `CompareTo`. Generic code that compares is refused
  where it is closed over a `char`, a `Guid` or a tuple that holds one, which the browser holds as texts and only the code that names
  the type knows. The build asks the one member a call names, and a class it derives from or an interface it takes whole
  (`transpiler-bcl`).
