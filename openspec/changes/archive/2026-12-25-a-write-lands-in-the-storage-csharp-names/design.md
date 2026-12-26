# Design

## Prior art

Flutter, .NET MAUI and Blazor have no part in this: Dart has no value types with members to write, and the other two run C#
itself. What decides here is C#'s own rule and what Roslyn does with it.

- The specification says when each part of an assignment is evaluated: the target's receiver and its keys, then the value, then
  the check of an array's position for a plain assignment. A compound evaluates its target once, as a variable, so an array's
  position is checked before its operand runs.
- Roslyn holds in temporaries what a compound's target is reached through, and takes the address of a value's storage, so it
  never names the storage twice. JavaScript has no address, and the twin has to put a copy where the value was. What is held
  here is the same list Roslyn spills, for the same reason.
- Roslyn decides where a method of a struct runs with one question, whether its receiver has a home the method may write, and
  makes a temporary for one that has none. The list of receivers this replaces was an enumeration of the answers to it.

## Decisions

### What the write evaluates is a list, and the nodes themselves answer what was held

`StorageWrite` reads the bound tree and lists the parts of a write in C#'s order: a part the storage is reached through, a
position of an array, a cell of a rectangular one, the value a compound reads, and the value written. Everything up to the last
one that has to run before the copy is held in a temporary.

The strategies then write what they always wrote. The converter answers a node that was held with its temporary
(`HeldNodes`), before it asks any strategy, so the strategy that writes the assignment and the copies that go before it read the
same evaluation, and neither knows of the other. The alternative was to hand each strategy the held parts: ten of them write
through a value, and the one that forgot would evaluate a part twice, which is the defect.

A write whose names nothing moves, with a value that changes nothing, holds nothing. `p.X = 3` reads as it did.

### When the value has to run first

The copy has to come after the value where the value could change the storage or keep the value it holds: it runs code while the
storage is one other code reaches, it writes the variable, or it reads the value whole (`p.Items = [p]`). Any other keeps the
copy in front, which is the shorter text. The test errs to the side of holding: a call that cannot be seen into counts as one
that writes.

### An array's position is checked where C# checks it

The runtime has two functions: `arraySet`, for a plain assignment, checks once the value ran, and `arrayIndex` answers a position
its array has, for a write that reads the element first. A read past the end stays unchecked, as it was decided for the first
arrays: it costs a call on every read of every loop, and what it answers, `undefined`, stops at the next use of it.

### What a `?.` tail names

A tail starts with a binding, `.D` in `a?.D.Move(4)`, that has no receiver of its own. The guard's lowering builds the tail
again over a placeholder, and what asks for the storage asks by the nodes the app wrote. Those nodes answer what they are over the
placeholder (`HeldNodes.Guarded`), so an assignment behind `?.` needs no lowering of its own any more: the plain one is run, and
everything it knows is known there.

### Storage or a value

`RunsOnItself` is C#'s question: a variable, a field of storage or of an object, an element, and what a `ref` refers to, unless
nothing may write them there (a `foreach` or `using` variable, an `in` parameter, a readonly field outside its constructor,
`this` in a readonly member). Anything else is a value, and its copy is taken where the value itself is converted. That does not
depend on the shape a strategy gives the call, which is what the old check read.
