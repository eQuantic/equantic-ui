# Every operator a type declares is called

## Why

A type's own `+` or `==` is a static of its twin, and each place that applies it calls the static. A shift, `&`, `|` and `^` had
no name there: the twin left them out, and the place that applied one was written with JavaScript's operator over two
objects, which answers a number, with no message from the build (#2898). `operator true` and `operator false` had none
either, so a condition over the type was always true, and `&&` answered its right side.

Two more calls C# binds were written by their text. Over a `bool?`, `&`, `|` and `^` are C#'s three-valued logic, and the
browser answered 0 and 1 (#2907). A delegate held in a tuple's item is an element of an array there, and `t.F(4)` read a
member named `f` off the array and threw (#2847).

## What Changes

- `<<`, `>>`, `>>>`, `&`, `|` and `^` are statics of the twin, called by the binary form, the compound form and the lifted form.
- `operator true` and `operator false` are statics too. A condition calls the first. `a && b` answers `a` where `operator false`
  says so of it and `a & b` otherwise, and `a || b` answers `a` where `operator true` says so and `a | b` otherwise, with `a`
  evaluated once and `b` only where C# evaluates it.
- A component's operators and conversions are statics of its twin, as a plain class's are. It had none, so `badge + 1` threw.
- An operator with no static, C# 14's instance `void operator +=(…)` among them, is refused where it is applied (EQ1004), and
  never written as JavaScript's own.
- `&`, `|` and `^` over a `bool?`, and their compounds, answer as C#'s three-valued logic does.
- `!` over a `bool?` that is absent answers null.
- A compound behind `?.` computes its value as one without it. It had a rule for a decimal and wrote JavaScript's operator for every other
  type, so a byte did not wrap, an int divided into a fraction and a type's own operator stored 0.
- A compound converts between its target's type and the operator's, both ways, as C# does.
- A delegate held by a member, a tuple's item included, is called as the value a read of that member gives.

## Impact

- Affected specs: `transpiler-expressions`, `transpiler-statements`.
- Affected code: `RecordTypeEmitter`, `TypeScriptEmitter`, `UserDefinedOperators`, `ValueFlow`, `BinaryExpressionStrategy`, `BoolLogic`,
  `AssignmentExpressionStrategy`, `EventSubscriptionStrategy`, `UnaryExpressionStrategy`, `DefaultInterfaceMembers`,
  `InvocationStrategy`.
- Two overloads of one of these operators, and one beside a method named as its static (`OpOr`), meet EQ1007 now, as `+` does.
- The served runtime does not change.
