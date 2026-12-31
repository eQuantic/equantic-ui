# Design

## Prior art

Dart has no value types, so Flutter has no answer here. Blazor runs .NET, which makes a body of its own for each struct a `T` is closed
over. The transpiler writes one body for all of them, as Java does, so what differs by the type has to be asked of the value.

## Who takes the copy

Three places could:

- **The caller**, which knows the type. That is what the transpiler did, and it answers for the argument alone: a field of a generic class,
  a value the body keeps under two names and one it answers are out of its reach.
- **A body for each struct**, as .NET makes. The module of a generic class would grow with the types an app closes it over, and a library's
  body would be written again in each app.
- **The body itself**, by the rule every other body follows. The value answers whether there is a copy to take: a mutable struct's twin has
  carried `$clone` since the copies are taken on write, and nothing else carries it. `x = x?.$clone?.() ?? x` is the class's own object for
  a class.

The third is the rule already written, asked of a `T` too, so the change is what `ValueCopies.IsCopied` answers and what the copy is
written as. The copy the caller took goes.

## What a member may write

Inside the body a member of the constraint is an interface's, which says nothing of what answers it. The build knows every struct that
does: those of the app, and of the projects it references. A member writes where one of them answers it with a method that writes its
value, which is the question already asked of a struct's own (`Mutates`), or with a setter or an event's accessor, which C# may write
itself. A struct whose own member runs a writing one on a field of its type parameter (`void Go() => Inner.Step();`) writes its value too.

The interface a library's body names and the one an app's struct answers can be two symbols, one of each compilation, so a member is known
by its documentation id. The answers are kept beside the files they were read from: a save that makes a struct's method write its value
compiles the generic bodies again.

## What is left

- An overridden `ToString`, `Equals` or `GetHashCode` that writes its struct, called on a `T`: no constraint names it, so every generic body
  would pay for it.
- A default body of an interface's member, which .NET runs on a box.
- A value boxed as an `object` from an unconstrained `T` and cast there to an interface that writes it.
