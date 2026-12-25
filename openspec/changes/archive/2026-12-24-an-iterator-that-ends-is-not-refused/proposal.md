# An iterator that ends is not refused, and one that never does is

## Why

The browser fills an iterator's whole sequence before it hands it over, so one that never ends is refused with EQ2005. The
build read the shape of the loop to tell, and three shapes were read wrong (#2896). A loop left by `break outer` and one that
ends by `?? throw` were refused, though both end. One that never ends built, and hung the tab, because the `break` of a
`foreach` that deconstructs, inside it, was taken for its own.

## What Changes

- C#'s own flow analysis answers whether the loop is left: its end is reachable, or something in it goes out. It knows a
  label, a nested loop's `break` and a `switch`'s, a constant condition, and code that cannot run.
- A `throw` ends the loop, written as a statement or as an expression, unless a `catch` inside the loop is sure to take it, by
  a base of its type or by none, with no filter. The arm that closes a `switch` expression, `_ => throw`, is no way out.
- An exit, or a throw, that a constant keeps from running ends nothing.
- The three rules that read shapes, for a `break`, for a condition and for a way out, go.

## Impact

- Affected specs: `transpiler-statements`.
- Affected code: `EndlessLoop`, `IteratorShapeExtensions`, `SemanticHelper`, `FunctionBody`.
- `IteratorShapeExtensions.FindEndlessYieldLoop` is no longer public. It is the compiler's own surface, which no app compiles
  against.
- A loop that ends only by what a method it calls throws is still refused, as it was.
