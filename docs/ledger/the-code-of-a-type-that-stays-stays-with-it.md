- **2026-12-27 · The code of a type that stays on the server stays with it, whatever takes a member of it**
  ([#3190](https://github.com/eQuantic/equantic-ui/issues/3190)): a type the build writes no module for was kept out by its
  own name, and an interface declared inside one still handed its defaults to the twins of the types that take them, with no
  diagnostic. Each place asked the member for its mark, and C# has no mark for an interface to carry. So the question was
  asked as a table and not as that case: every way a body reaches a module against every way a type is kept, in the app and
  in a project it references, with the same types built unmarked as the control. The ways that hand a kept
  interface's default were the ones that crossed, for every kind of kept type alike. The type that takes such a
  member crosses without it, and client code that uses it is refused where it is written (EQ2010): a call, a group, a
  property, an indexer, an event, a pattern, a deconstruction, a `using`, a `foreach`. The table's neighbours had two more
  answers: a glyph of a kept class was written where it was named, and a class over a base declared inside one imported a
  module nobody writes. And a text .NET asks `IFormattable` for calls `ToString` by no name, so an interpolation and
  `string.Format` over a method marked `[ServerOnly]` wrote the type's name in the browser, and are refused too. The
  review walked past the table and found the rest of that kind: a record over a base a type keeps, which crossed with
  none of its base's members and said nothing, the text of a resource class that stays, which was in the browser's
  catalog, and what C# calls by no name, the count of `^`, the slice of a range, an initializer's entry, a sequence
  handed to `string.Join` and the equality of a record. It found too that one such interface for a sequence refused
  every array of the app's, since C# binds the walk over an array to `IEnumerable`'s own method.
