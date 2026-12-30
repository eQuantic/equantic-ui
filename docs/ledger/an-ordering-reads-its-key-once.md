- **2026-12-27 · An ordering reads each key once, and orders as the key's type does**: three Bugs under #2901 and #3142
  ([#2767](https://github.com/eQuantic/equantic-ui/issues/2767),
  [#2991](https://github.com/eQuantic/equantic-ui/issues/2991),
  [#3283](https://github.com/eQuantic/equantic-ui/issues/3283)). An ordering, a `MinBy` and a `MaxBy` read the key of both
  sides at every comparison and compared the two with `<`: a shuffle by `Random.Shared.Next()` gave some orders near
  twice as often as others, a `string` ordered by code unit, a `decimal` by its text and an enum by its name, and a
  comparer was dropped. The runtime reads every element's first key and then every element's second, as .NET's sorter
  does, and orders by the table `Max` and the sorted collections read, or by the comparer. An ordering is a value that
  holds its keys, so a `ThenBy` of one held in a local refines it. A `CompareTo`
  written as an explicit member of the interface orders its type, where a `SortedSet` found any two of its values equal and
  kept one. A sorted collection of a type that does not compare, or that compares with another type alone, throws as .NET's
  does, one held as an interface orders by what each value is, and one whose `CompareTo` stays on the server is refused where
  it is made. A collection expression under a cast, `(SortedSet<string>)["b", "a"]`, is the collection it is cast to, where it
  was an array (`transpiler-sequences`, `transpiler-bcl`).
