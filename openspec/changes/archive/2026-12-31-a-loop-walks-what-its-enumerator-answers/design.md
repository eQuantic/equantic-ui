# Design

## Prior art

- **Flutter.** Dart has the same two halves: an `async*` function answers a `Stream`, and `await for` walks one. Compiled to JavaScript, the function is
  not a generator of the browser's. It hands its body to a controller (`_asyncStarHelper`, in the SDK's `js_runtime/lib/async_patch.dart`), which
  gives the body its turn back at each `yield`, and tells it there that its listener left, so the `finally`s run. A `Stream` of an `async*` is
  listened to once.
- **Blazor and .NET MAUI.** Both run what the C# compiler wrote: a class that is the sequence and its enumerator, which starts over for each loop
  from the arguments the call was handed, and whose `DisposeAsync` runs the `finally`s.
- **Here.** The body goes to the runtime, as Dart's does, and each loop starts it over, as .NET does.

## Decisions

- **The body is an async arrow and not an async generator.** A JavaScript generator runs once, waits for a promise it is asked to yield, where C#
  hands the task on, and cannot be an arrow, so `this` and `base` inside a local function would be lost. The arrow is handed a function it gives
  each item to and waits on (`await $give$(item)`), and `$eq.linq.produced` is the coroutine around it.
- **A loop that leaves throws into the body where it yields.** C# lets no `catch` hold a `yield`, so what is thrown there meets only the `finally`s.
- **A parameter the body writes is its run's own**, handed to the body again for each loop. One it only reads is the function's, and the module says
  nothing about it. A struct's `this` is copied once at the call and once for each loop, as C# copies it, whether the
  body writes it or only reads it: a member that asked for the sequence may write `this` before the loop starts. An `async` method of a struct had
  the same defect, so the rule is one (`ValueCopies.StartsOnACopy`).
- **An iterator that waits for nothing stays an array.** Every sequence in the browser is one, and LINQ reads it as one. An async sequence is read by
  its loop alone, so it can be lazy.
- **One place answers what a loop walks** (`IterableTwin.ForEachSource`), for both loops and both kinds of loop, and a class's twin carries
  `[Symbol.asyncIterator]` where it carries `[Symbol.iterator]`.
- **What a loop calls is called as a written call is.** The bound tree shows no arguments of it, so they are read from the method's parameters
  (`BoundArguments.NoneGiven`), and the loop is one of the operations that run a member on a value (`ValueCopies.RunBy`), as an `await` is,
  so the copies before a write are the same rule. The runtime steps an enumerator by the names it is told where the twin holds a member
  under another (`ImpliedCall.Told`), which an awaiter's members already were.
- **.NET's operators over an async sequence are refused, not written.** They have the names of LINQ's, and `IsLinqExtension` took them by their
  namespace. Writing them is a feature of its own.

## Outside this

- A Server Action that streams its result to the loop (#640).
- The exception a loop hands on where its body threw and closing the enumerator throws too: C#'s `finally` hands on the second, and JavaScript's
  loops, both of them, the first (#3400).
- `WithCancellation` and `ConfigureAwait` over an async sequence, and an enumerator the code moves by hand, which EQ2004 refuses today.
