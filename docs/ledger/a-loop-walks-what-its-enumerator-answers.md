- **2026-12-30 · A loop walks what its enumerator answers, an async one item by item** ([#2889](https://github.com/eQuantic/equantic-ui/issues/2889),
  [#3373](https://github.com/eQuantic/equantic-ui/issues/3373)): an async iterator went out as an async function that filled an array, so its
  `await foreach` was handed a promise and threw. Its body now goes to the runtime, which runs it again for each loop, up to each item as the loop asks for it: one that
  never ends is read until the loop leaves, and its `finally`s run when it does. A `foreach` and an `await foreach` call the enumerator C# binds, an extension's included,
  where the browser walked the value itself, and dispose it where C# does. An `async` member of a
  struct that only reads it had what the struct became after the call, and runs on the copy C# makes. The LINQ .NET 10 has over an async sequence went out as a
  list's, by its namespace, and is refused.
