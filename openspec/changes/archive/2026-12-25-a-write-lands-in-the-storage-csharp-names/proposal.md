# A write lands in the storage C# names

## Why

The twin gives a mutable value its copy when it is written: the variable, the field or the element that holds it is assigned
a copy, and the write goes into the copy. So a write names its storage more than once, and three things went wrong around that.

- **What names the storage ran twice, or the copy was not made** (#2846). `a[i++].Name ??= "y"` read one element and wrote
  another. `d.Dots[d.Next()].X = 9` was written with no copy, because naming the element again would call `Next` again, so
  every other name that held the same struct changed with it.
- **The copy was made before the value ran** (#2886). In `t[0].A += V()`, where `V` writes `t[0]` too, the write went into
  the value `V` had replaced, and was lost.
- **A write past an array's end grew the array** (#2886), where .NET throws. A write behind `?.` had a lowering of its own,
  which knew no list and no array: a list's moved no version, so a `foreach` over it was not stopped.

And a method that writes its own value was given a copy by a list of the receivers met so far (#2857). A choice between two
values, a `switch`, a `??`, an assignment, an unboxing, a nullable behind `?.` and the text, the hash and the `==` of a
property's value were not on it, and each of them changed the original.

## What Changes

- What a write into a value evaluates is listed in C#'s order, and what has to run before the copy is held once: the array, the
  position, and the value where it could change the storage or keep what it holds.
- A `??=` evaluates what its target is reached through once.
- A write to an element of an array past its end throws `IndexOutOfRangeException`, whatever the write is: an assignment, a
  compound, a step, a `??=`, a deconstruction, an `out` or a `ref`, a member of the element, a method of it, and each of them
  behind `?.`. A read past the end is as it was.
- An assignment behind `?.` is the one a plain target gets, over the receiver the guard took.
- A method that writes its value runs on the storage it is called on, and on a copy of anything that is no storage. What the
  receiver is decides, not which receivers were met.
- An iterator and an async method of a struct that write it start from a copy, as C#'s state machine does.
- A getter, `ToString`, `GetHashCode` and a record struct's `==` that write their value follow the same rule.

## Impact

- Affected specs: `transpiler-expressions`.
- Affected code: `StorageWrite` and `HeldNodes` (new), `ValueCopies`, `Place`, `ReadModifyWrite`, `ConditionalAccessStrategy`,
  `NullConditionalAssignment`, `AssignmentExpressionStrategy`, `NullCoalescingAssignmentStrategy`, `UnaryExpressionStrategy`,
  `ObjectInitializer`, `DeconstructionPattern`, the converter's dispatch, and the runtime's `array-element.ts` (new).
- The served runtime grows by the two functions an array's write is checked with, and by each of the library's own array
  writes, which go through them.
