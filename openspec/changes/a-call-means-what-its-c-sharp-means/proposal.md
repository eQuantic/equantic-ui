# Proposal

Closes #2682, #2683, #2684, #2685, #2686, #2687 and #2688, seven Bugs found while the cases of #2561 and #2652 were run on
main's transpiler.

## Why

Seven ordinary forms of C# gave the browser a value .NET does not have, or a module that threw. The build refused one of them
and said nothing of the others.

- **`(point.Deconstruct)(out x, out y)`** (#2682). C# reads the parentheses around a call's method as nothing. The strategies
  know a call by what stands before its arguments, so each took this one for something else: the receiver was read off
  `this`, and a method of the platform was refused with EQ2004.
- **`Set(out _)` over a variable named `_`** (#2683). An out named `_` was dropped by its spelling, where C# makes it a
  discard only when nothing in scope has that name. A generic method with an `out` closed the wrapper that carries the outs
  and not the record it answers, so `Make<int>(1, out _)` equalled a `Box<double>`.
- **`base.Total`** (#2684). An automatic property nothing overrides is a field of the object, and `super`, which reads the
  base's prototype, answered undefined. `base.Deconstruct` taken as a delegate threw when it was made.
- **`spot.Deconstruct(out xs[Reset()])`** (#2685). A struct's method takes the variable itself. The value was taken before
  the places its outs name, so a place that replaced the variable was not seen.
- **`cell.Value = Keep(cell)` and `Step(ref a)`** (#2686). A value is copied on write, and the copy was taken before the
  right side or the arguments ran, so what they stored was the copy written next. A method that writes a `ref` parameter
  wrote the object every other name holds. The same variable handed to a constructor, to a member of `extension(ref Cell c)`,
  to a generic method or to the value's own indexer was shared too, and a number a constructor assigned reached nobody.
- **A local of one `switch` section used in another** (#2687). C# gives the whole block one scope. The `let` stood in its own
  section, and the others threw a ReferenceError.
- **`using static LucideIcons;` and a bare `Hand`** (#2688). The glyph was written `LucideIcons.hand`, a module nobody writes.

## Prior art

Flutter, Blazor and MAUI run the language they are written in, so none of them translates these forms. The answer is .NET's,
and every row is measured against it.

## What Changes

- A call is read without the parentheses around its method before any strategy is asked, and the model answers for each node
  by the one it stands for.
- An out is a discard where the model says so, and so is a target of a tuple assignment, `(a, _) = …`, which threw. The answer of a generic call and each value it hands back are closed over the
  call's type arguments.
- `base` names this object for a field and for an automatic property no override can reach. A record's own `Deconstruct`
  taken as a group on `base` is refused as it is on any other receiver.
- A record struct's own `Deconstruct` reads each part from the variable that holds it, when the part is assigned.
- The copy a write takes is taken when the write is due, after the value or the arguments are evaluated, where evaluating
  them can hand the value to another name. A `ref` parameter is the caller's variable: the caller gives it a value of its
  own before the call, the method writes it in place, and what the method gives away is a copy. A constructor's `ref` is one
  too, in a `new`, a `: this(…)`, a `: base(…)` and a primary constructor.
- What would have to travel back beside the value where nothing carries it fails the build: a number or an `out` a
  constructor assigns (EQ2004), and a number a member of `extension(ref …)` assigns (EQ2008).
- A local, the names of a deconstruction and a local function that more than one section of a `switch` names are declared in
  the block the switch opens. One that only its own section names stays where it was. What the switch reads is read before
  that block, so a name of the block hides nothing from it.
- A glyph named alone under a `using static` is written as its construction. A static glyph the app may assign is read.

No public surface moves.

## Capabilities

### Modified Capabilities

- `transpiler-expressions`: a call whose method is in parentheses, a variable named `_`, `base`, and a struct's own
  `Deconstruct`.
- `transpiler-records`: when a value is copied, what a `ref` parameter is, and the closed type of what a call hands back.
- `transpiler-expression-variables`: what the sections of a `switch` share.
- `transpiler-constants`: a glyph named alone.
