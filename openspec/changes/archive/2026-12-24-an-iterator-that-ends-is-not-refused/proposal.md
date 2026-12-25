# An iterator that ends is not refused, and one that never does is

## Why

The browser fills an iterator's whole sequence before it hands it over, so one that never ends is refused with EQ2005. The
build read the shape of the loop to tell, and three shapes were read wrong (#2896). A loop left by `break outer` and one that
ends by `?? throw` were refused, though both end. One that never ends built, and hung the tab, because the `break` of a
`foreach` that deconstructs, inside it, was taken for its own.

## What Changes

- C#'s own flow graph answers whether a loop is left: a way out of one of its blocks leads outside it. It knows a label, a
  `goto`, a nested loop's `break` and a `switch`'s, what a `for` starts from, and code that cannot run, and a lambda's or a
  query's code is not in it. A constant asked of a pattern or of a `case` has the answer it gives.
- A `throw` ends the loop, written as a statement, as an expression or in a `finally`, unless a `catch` inside the loop is sure
  to take it, by a base of its type or by none, with no filter. The arm that closes a `switch` expression by taking every value,
  `_ => throw` or `var other => throw`, is no way out.
- An exit, or a throw, that a constant keeps from running ends nothing.
- An iterator that yields and then never ends is refused too, whether or not the loop is the one that yields.
- The three rules that read shapes, for a `break`, for a condition and for a way out, go.

## Impact

- Affected specs: `transpiler-statements`.
- Affected code: `EndlessLoop`, `IteratorShapeExtensions`, `SemanticHelper`, `FunctionBody`.
- `IteratorShapeExtensions.FindEndlessYieldLoop` is no longer public. It is the compiler's own surface, which no app compiles
  against.
- A loop that yields and ends only by what a method it calls throws is refused, as it was, unless a `catch` leaves it.
- An app that builds today can stop building: a loop that yields nothing was never looked at, and one that nothing leaves is
  refused now, where the tab hung. One that ends by what a method throws, with a `catch` around it, still builds.
