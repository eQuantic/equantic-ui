- **2026-12-24 · Whether an iterator ends is C#'s own answer** (#2896): the build refuses an iterator that never ends, since
  the browser fills its whole sequence before it hands it over, and it read the shape of the loop to tell. A loop left by
  `break outer`, or by `?? throw`, was refused though it ends, and one whose only `break` belonged to a `foreach` that
  deconstructs built and hung the tab. Roslyn's flow analysis answers now, and what it says nothing of, a `throw` and
  whether a `catch` is sure to take it, is asked of the types.
