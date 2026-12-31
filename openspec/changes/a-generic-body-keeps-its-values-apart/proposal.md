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
- The body is written once for a struct and for a class, so it asks the value for the copy. Only a mutable struct's twin answers one: a
  class, a record class, a number and a readonly struct are shared as they were.
- A body is written so only where a mutable struct of the build answers a member of the constraint with one that writes it. Any other
  generic body is written as it was.
- The caller copies nothing for a generic body any more, so the rule is written once, and an argument the body only reads costs no copy.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-records`: where a mutable struct is copied, inside a generic body.

## Impact

eqc alone: the served runtime and the public surface do not move.
