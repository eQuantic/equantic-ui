- **2026-12-27 · A Server Action takes what crosses whole, and the build says what does not**: a Bug under #3142
  ([#3166](https://github.com/eQuantic/equantic-ui/issues/3166)). The endpoint read an argument only as a type of a
  list of its own, which nothing compared with what the wire carries and eqc knew nothing of: an action that took a
  `DateOnly`, a `HashSet<T>` or an `IReadOnlyList<T>` built, and every call of it was refused. The list is one now,
  `ActionTypes`, which the endpoint and eqc both read. What crosses whole both ways enters it by name, each with the
  case that shows it, and the build refuses the rest with EQ2023, at the parameter, naming what a tuple, a list or a
  dictionary holds. A `Stack<T>` was read turned over, in silence inside a record of the app's, and keeps its top now
  ([#3183](https://github.com/eQuantic/equantic-ui/issues/3183)). For the base library the list alone answers,
  whatever an app opts in. A walk over that library fails on a type the wire reads that is neither on the list nor
  said why. Found while a tuple was let in for #3110 (`server-actions`).
