# A loop walks what its enumerator answers

Closes #2889 and #3373, bugs under #3142 and its earlier parts.

## Why

C# finds the enumerator of a loop by its name, and the browser walked the value itself:

- `foreach (var card in new Deck())` over a type whose `GetEnumerator` is an extension built, and the page threw (#3373).
- `await foreach` over a type with its own `GetAsyncEnumerator`, an extension's or one of a class that implements `IAsyncEnumerable<T>` built,
  and the page threw.
- `await foreach (var t in Ticks(4))` over an async iterator built, and the page threw: the iterator went out as an async function that filled
  an array, so the loop was handed a promise of it (#2889).
- `Ticks(4).Where(x => x > 1)`, which .NET 10 answers over an async sequence, went out as the `Where` of a list.

Nothing said so at build. A progress that shows each step as it comes, and a clock that runs until the page leaves, could not be written.

## What Changes

- An async iterator answers a sequence that hands each item to its loop when it is yielded, a method's, a static's, a record's, a struct's and a
  local function's. One that never ends is read until the loop leaves it, a `finally` runs when it does, and each loop runs the body from
  the start.
- A `foreach` and an `await foreach` walk what the enumerator C# binds answers, an extension's included.
- A class of the app's that implements `IAsyncEnumerable<T>` is walked held as the interface too.
- A loop disposes the enumerator C# disposes, and no other: a `Dispose` C# does not call is not called because of its name.
- An operator of `System.Linq.AsyncEnumerable` fails the build with EQ2004, as `WithCancellation` and `ToListAsync` do. So does a loop whose
  enumerator is an extension of a package with no source, or whose `MoveNextAsync` answers no task. A class that implements
  `IAsyncEnumerable<T>` over two types fails with EQ1007, as one over two `IEnumerable<T>` does.

An app writes nothing new.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-sequences`: what a loop walks, and what an async iterator answers.

## Impact

eqc and two functions of the runtime's core, whose growth the served runtime's delta says. `ConversionContext.IteratorBuffer`, of the
compiler's `tool` surface, goes. No contract moves. The rules of `docs/PRINCIPLES.md` it follows are the ones on asking the compiler and never the name.
