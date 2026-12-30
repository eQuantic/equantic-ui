- **2026-12-29 · `CompareTo` through `IComparable<T>` crosses**: two Bugs under #3142
  ([#3290](https://github.com/eQuantic/equantic-ui/issues/3290)). `a.CompareTo(b)` over a type parameter held to `IComparable<T>`,
  and over a value held as the interface, was EQ2004, so a `Most<T>(T a, T b)` did not build. The value compares itself now, a
  number, a text, a date and a tuple as .NET's do and a type of the app's by its own `CompareTo`. Generic code that compares is
  refused where it is closed over a `char`, a `Guid` or a tuple that holds one, which the browser holds as texts and only the code
  that names the type knows. The build asks the one member a call names, a class it derives from whole, and an interface for the
  defaults it takes of it (`transpiler-bcl`). A conversion a generic type declares, asked for by another name than its class has,
  answers with it ([#3332](https://github.com/eQuantic/equantic-ui/issues/3332)): `Top<int> top = 9;` threw, and `(string)top` was
  the text of the class's JavaScript.
