- **2026-12-27 · The code of a type that stays on the server stays with it, whatever takes a member of it**
  ([#3190](https://github.com/eQuantic/equantic-ui/issues/3190)): a type the build writes no module for was kept out by its
  own name, and an interface declared inside one still handed its defaults to the twins of the types that take them, with no
  diagnostic. Each place asked the member for its mark, and C# has no mark for an interface to carry. So the question was
  asked as a table and not as that case: every way a body reaches a module against every way a type is kept, in the app and
  in a project it references, with the same types built unmarked as the control. The ways that hand a kept
  interface's default were the ones that crossed, for every kind of kept type alike. The type that takes such a
  member crosses without it, and client code that uses it is refused where it is written (EQ2010): a call, a group, a
  property, an indexer, an event, a pattern, a deconstruction, the count of `^`, the slice of a range, an initializer's
  entry. The table's neighbours had two more answers: a glyph of a kept class was written where it was named, and a class
  over a base declared inside one imported a module nobody writes. The first review walked past the table and found the
  rest of that kind: a record over a base a type keeps, which crossed with none of its base's members and said nothing,
  and the text of a resource class that stays, which was in the browser's catalog. What the browser calls for itself, the
  walk of a sequence, an equality, an order, a disposal and a text, was asked at each use first, and the second review
  showed why that is the wrong place: an enumerator's `Dispose` in a kept interface refused every array and list of the
  app's, while `t.Dispose()`, `list.Sort(t)` and a value handed on as an `object` said nothing. It is asked of the type now,
  once, as a base that stays is: a class that has `IDisposable` or `IEnumerable<T>` only from an interface that stays is
  refused where client code names it, and the code beside it is free. A record, a struct and a component are refused where
  they are declared: a page rebuilds with its class a value it only received, and names it nowhere. The third review
  walked past the table once more. A component declared inside a type that crosses was kept by the word on its one declaration,
  so one kept through an alias, on its other half or by the class it derives from was written whole; a class the browser makes
  again on what the server sent is named by the spec of the value and by no expression, so nothing refused it; and taking the
  whole of `System` for what the browser calls refused a type for its `IProgress<T>`. The three are rows of the table now.
