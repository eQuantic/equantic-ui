- **2026-12-29 · A sorted collection of generic code keeps its type's order**: a Bug under #3142
  ([#3314](https://github.com/eQuantic/equantic-ui/issues/3314)). A `SortedSet<T>`, a `SortedDictionary<T, …>` or a `SortedList<T, …>`
  made over a type parameter was handed no order in the browser and compared by `<`: texts by their code units, two decimals as objects,
  an enum's members as texts. It orders by what each value shows it is now, through the comparer a tuple's items already went through
  (#3290). A `char`, a `Guid` and an enum's member are held as texts that say nothing of it, so generic code that makes one fails the
  build where it is closed over them (EQ2004), and says to keep a `List<T>` sorted by a `Comparison<T>`. Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-bcl`).
