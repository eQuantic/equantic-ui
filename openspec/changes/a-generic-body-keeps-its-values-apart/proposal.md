# A generic body keeps its values apart

Closes #3363, a bug under #3142.

## Why

A body generic over a `T` holds a value of its own under each name where the `T` is a struct. In the browser two names of one share the
object, and a write copies it first; that copy was written only where the struct's own type is named. So a member of the constraint's
interface, run inside the generic body, changed every name that had the value:

```csharp
public class Box<T> where T : IDisposable
{
    public T At = default!;
    public void Go() { var g = At; g.Dispose(); }
}
```

`Go` left `At` as it was in .NET and disposed it in the browser, and so did a `using (At) { }`, a setter, a getter that counts its reads and
an event. The caller of a generic method was protected from outside, by a copy of the argument, which held for one argument and not for a
value the body kept, answered or read from a field.

## What Changes

- The generic body copies on write itself, as every other body does: before a member that may write the value, the variable, parameter,
  field or element that holds it is given a copy, and a value that is only read there (a property's, a readonly field's, an `in`
  parameter's, a `using`'s expression) is run on one.
- The body is written once for a struct and for a class, so the copy is asked for where the page runs (`$eq.structs.own`). Only a mutable
  struct is copied there: a class, a record class, a number and a readonly struct are shared as they were.
- A body is written so only where a mutable struct of the build answers a member of the constraint with one that writes it. Any other
  generic body is written as it was.
- A write counts whichever way C# lets a body write a `T`: a call, a setter, a compound assignment, a step, an event, and any of them
  behind a `?.`. On a value that is only read where it stands, a setter is run on a copy too, as .NET runs it.
- A type parameter can be the interface itself, and then what the body holds is the box, which .NET writes in place. So the box C# makes of
  a struct an interface may write is a copy known for a box (`$eq.structs.box`), which `$eq.structs.own` answers with itself.
- A `T` boxed in a generic body, as an `object` or as an interface it is not held to, is a box of its own, whatever the constraint says,
  where a struct of the build that may stand for it can be written in one.
- The caller copies nothing for a generic body any more, so the rule is written once, and an argument the body only reads costs no copy.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-records`: where a mutable struct is copied, inside a generic body.

## Impact

eqc, and the served runtime by the three functions of `utils/structs.ts`. The constants that name them (`Eq.StructsOwn`, `Eq.StructsBox`,
`Eq.StructsOf`) are on the compiler's surface, which is a tool's.
