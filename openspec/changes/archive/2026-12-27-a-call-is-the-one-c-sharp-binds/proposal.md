## Why

Six ordinary forms of C# gave the browser a value .NET does not have, a module that threw, or a refusal. All were found while
other issues of the transpiler were proved.

- `(point.Deconstruct)(out x, out y)` (#2682). C# reads the parentheses around a call's method as nothing. The strategies know
  a call by what stands before its arguments, so the receiver was read off `this`, and `("b".Trim)()` was refused.
- `Set(out _)` over a variable named `_` (#2683). It was dropped by its spelling, where C# drops it only when nothing in scope
  has that name. And what a generic method wrote in an `out` or a `ref` did not know its closed type, so a `Box<int>` equalled a
  `Box<double>`.
- `base.Deconstruct` as a delegate (#2684) threw when it was made. What `base` reads of an automatic property came with #2999.
- `spot.Deconstruct(out xs[Reset()])` (#2685). A struct's method takes the variable itself. A record struct no member of which
  is written was read before the places its outs name, so a place that replaced it was not seen.
- What a `switch` and a `foreach` go over (#2687). It is outside the scope they open, and a local of the block with the name of an
  outer variable hid it. What the sections of a `switch` share came with #2959.
- `using static LucideIcons;` and a bare `Hand` (#2688). The glyph was written `LucideIcons.hand`, a module nobody writes.

## Prior art

Flutter, Blazor and .NET MAUI run the language they are written in, so none of them translates these forms. The answer is .NET's,
and every row is measured against it.

## What Changes

- A call is read without the parentheses around its method before any strategy is asked, and the model answers for each node by
  the one it stands for. What is said of a node, an error or a line of the source map, is said where it is written.
- An `out`, a target of an assignment and one of a deconstruction is a discard where the model says so, in one place (`Discards`).
- What a generic method writes by reference is marked with the type arguments the caller knows, as its answer is.
- A record's own `Deconstruct` taken as a delegate on `base` reads this object's members, as on any other receiver.
- A record struct's own `Deconstruct` reads each part from the variable that holds it, whether or not a member of it is written.
- A name the block of a `switch` or the item of a `foreach` declares hides nothing from what the statement reads.
- A glyph named alone under a `using static` is written as its construction. A static glyph the app may assign is read.

## Impact

- Affected specs: `transpiler-expressions`, `transpiler-records`, `transpiler-expression-variables`, `transpiler-constants`
- Affected code: `ParenthesizedCallee`, `Discards`, `OuterNames`, `VariableReference`, `DeconstructionPattern`,
  `InvocationStrategy`, `MethodGroupStrategy`, `InlinedConstantStrategy`, the strategies of `switch` and of `foreach`
- No public surface moves, and an app writes nothing for it.
