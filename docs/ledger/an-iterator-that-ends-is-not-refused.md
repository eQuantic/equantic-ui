- **2026-12-24 · Whether an iterator ends is C#'s own answer** (#2896): the build refuses an iterator that never ends, since
  the browser fills its whole sequence before it hands it over, and it read the shape of the loop to tell. A loop left by
  `break outer`, or by `?? throw`, was refused though it ends, and one whose only `break` belonged to a `foreach` that
  deconstructs built and hung the tab. Roslyn's flow graph answers now, read with what it leaves open: a condition or a
  pattern whose answer is known, what a `finally` goes on to, what a `catch` takes and what can throw at all, and the arm of a
  `switch` that says no value is left. A loop that yields nothing and that nothing leaves is refused too, where the tab hung.
