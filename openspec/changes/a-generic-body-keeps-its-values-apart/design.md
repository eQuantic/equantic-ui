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
  carried `$clone` since the copies are taken on write, and nothing else carries it. `x = $eq.structs.own(x)` is the class's own object for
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

## A type parameter that is the interface

`Go<IStep>(cell)` hands the body a box. `var g = at; g.Step();` writes the one box both names hold, where `Go<Cell>(cell)` writes `g` alone,
and the module holds one body for both. What differs is the value: a box, or a struct. The twin of a struct and its box are the same
class, so the box is told apart by a set the runtime keeps (`utils/structs.ts`), filled where C# boxes:

- `$eq.structs.box(x)`, where a value is converted to a class or an interface: a copy, as it already was, and known for a box.
- `$eq.structs.own(x)`, where a generic body copies before it writes: a copy of a struct, and a box itself.
- `$eq.structs.of(x)`, where a cast, an `as`, a pattern or a typed `foreach` takes the struct out: a copy, which is no box.

A set and not a wrapper: everything else that reads a boxed struct, its members, its equality and its text, reads the object as before.

Only a struct some interface member writes can show the difference, so only that struct's boxes are marked, and a build with none calls none
of the three. Inside a generic body the same question is asked of the structs that may stand for the type parameter: those that answer
every interface it is held to. A box may be cast to any interface the struct answers, so what counts is all of them and not the one in the
conversion.

## What writes a variable of the body

One list says what an operation writes into, for the copy before it, for the variable's declaration and for the value that is only read:

- the receiver of a member that writes, called, read, or named behind a `?.`;
- the owner of a property, an indexer or an event that is assigned, stepped or subscribed to;
- a variable a pattern tests in place.

`foreach` and `using` declare their variable `let` where the body writes into it by any of these. C# refuses to assign such a variable, and
lets a body call a setter of a `T` on it, since the `T` may be a class.

`held?.Step()` writes `held`, so the copy goes before the test, in the one place every other write is made ready (`StorageWrite`), which
also evaluates `All[at++]` once.

## What is left

- A box opened as a type parameter, `(T)boxed` or `boxed is T found`, stays known for a box: the body is not told whether its `T` is the
  struct or the interface. So is what LINQ's `Cast<Cell>()` and `OfType<Cell>()` answer. A generic body handed such a value writes it in place.

- An overridden `ToString`, `Equals` or `GetHashCode` that writes its struct, called on a `T`: no constraint names it, so every generic body
  would pay for it.
- A default body of an interface's member, which .NET runs on a box.
