# Transpiler sequences

## ADDED Requirements

### Requirement: A loop walks what the enumerator C# binds answers

A `foreach` SHALL walk what the `GetEnumerator()` C# binds answers and an `await foreach` what the `GetAsyncEnumerator()` it binds answers: the
type's own, the interface's or an extension's, a classic one or an extension block's, over a class, a struct or an interface, whether the item
is taken whole, converted or taken apart. An enumerator the app writes SHALL be walked by its `MoveNext` or `MoveNextAsync` and its `Current`, and
disposed once when the walk ends, however it ends, where C# disposes it, each the member C# binds where one hides another. A `foreach` disposes an
enumerator that is an `IDisposable`, whatever its type says, and a `ref struct` with a `Dispose()`. An `await foreach` disposes one whose type
has a `DisposeAsync()` C# can call. Any other SHALL be left as it is, a method of that name included. The method SHALL be handed what C# hands
for the parameters a loop gives nothing for. It SHALL run on the variable the loop walks where C# runs it there, so a struct that writes itself
in it changes and nothing it was copied to does, and the loop SHALL step a struct enumerator of its own, whatever else keeps the one the
method answered. A class that implements `IAsyncEnumerable<T>` SHALL be walked so held as the interface too. A loop
through an extension of a package that carries no source, or through an enumerator whose `MoveNextAsync` or `DisposeAsync` answers no task,
SHALL fail the build with EQ2004 at what it walks. A type that implements `IAsyncEnumerable<T>` or `IAsyncEnumerator<T>` over two types SHALL fail
it with EQ1007.

#### Scenario: An extension's GetEnumerator

- **WHEN** `foreach (var card in new Deck()) sum += card;` runs over a `Deck` with no `GetEnumerator` of its own and a `static IEnumerator<int> GetEnumerator(this Deck deck)` that yields 0, 1 and 2
- **THEN** `sum` is `3`, as in .NET, where the page threw

#### Scenario: An enumerator the app wrote

- **WHEN** an `await foreach` over a class whose `GetAsyncEnumerator()` answers a cursor of the app's leaves at the first item
- **THEN** the cursor's `DisposeAsync` has run once when the loop is left, as in .NET

#### Scenario: An enumerator C# does not dispose

- **WHEN** a `foreach` walks a cursor of a class with a public `Dispose()` that is no `IDisposable`, and an `await foreach` one whose `DisposeAsync()` is private
- **THEN** neither method has run when the loops end, as in .NET

#### Scenario: Two on one class

- **WHEN** a class has a public `GetAsyncEnumerator()` that yields 1 and an explicit `IAsyncEnumerable<int>.GetAsyncEnumerator` that yields 2
- **THEN** a loop over the class has 1 and one over the interface has 2, as in .NET

#### Scenario: A token the loop gives nothing for

- **WHEN** an `await foreach` walks, as the interface, a class whose explicit `GetAsyncEnumerator(CancellationToken token)` declares no default and asks `token.ThrowIfCancellationRequested()`
- **THEN** it is handed a token that never cancels, as in .NET

#### Scenario: A struct enumerator something else keeps

- **WHEN** two loops walk one object whose `GetEnumerator()` answers a struct cursor held in a field
- **THEN** each starts where the field stands, as in .NET

#### Scenario: An enumerator whose step hides its base's

- **WHEN** a cursor declares `new ValueTask<bool> MoveNextAsync()` over its base's
- **THEN** the loop steps it by its own, as C# binds it

#### Scenario: An enumerator that answers no task

- **WHEN** `MoveNextAsync()` answers a type of the app's that has a `GetAwaiter()`
- **THEN** the build fails with one EQ2004 at what the loop walks

### Requirement: An async iterator hands each item to its loop

A method or a local function that is `async` and yields SHALL answer a sequence an `await foreach` walks: its body SHALL run when a loop asks for the
first item, up to each `yield return` as the next one is asked for, and end at its `yield break`. One that never ends SHALL build, and be read
until its loop leaves it. A loop that leaves, by a `break`, a `return` or an exception, SHALL run the body's `finally` blocks and close the loops
its `yield return` stands in before what is after it, and what one of them throws SHALL reach a loop left by a `break` or a `return`. What the body throws SHALL reach the loop after the items before it. Each loop SHALL run the body from the start, over the arguments
the call was handed, an extension block's receiver and a struct held as a `T` among them, and, in a struct, over what `this` was when it was called. A task it yields SHALL be handed on and not waited for. An
operator of `System.Linq.AsyncEnumerable` SHALL fail the build with EQ2004.

#### Scenario: Each item as it comes

- **WHEN** an iterator logs before each `yield return` and its loop logs each item it has
- **THEN** the two logs alternate, as in .NET

#### Scenario: One that never ends

- **WHEN** `await foreach (var t in Endless()) { if (t == 2) break; }` runs over `try { for (var i = 0; ; i++) { await Task.Yield(); yield return i; } } finally { … }`
- **THEN** the loop ends at 2, and the `finally` has run when it does, as in .NET

#### Scenario: What closing a loop of the body throws

- **WHEN** an async iterator yields inside a `foreach` whose enumerator's `Dispose` throws, and its loop leaves with a `break`
- **THEN** the exception leaves the loop, as in .NET

#### Scenario: Two loops over one sequence

- **WHEN** `var down = Down(2);` is walked twice, over `while (n > 0) { await Task.Yield(); yield return n--; }`
- **THEN** each loop has 2 and 1, as in .NET

#### Scenario: A struct that writes itself after the call

- **WHEN** a member of a struct at 1 runs `var seen = Seen(); At = 2; return seen;`, over an `async` iterator that yields `At`
- **THEN** the loop has 1, as in .NET, and so does a task its `async` method answers

#### Scenario: A task it yields

- **WHEN** an async iterator of `Task<int>` yields a task that failed
- **THEN** the loop has the task, and its exception is thrown where the loop awaits it, as in .NET

#### Scenario: An operator over an async sequence

- **WHEN** a page writes `Ticks(4).Where(x => x > 1)` over an async iterator
- **THEN** the build fails with EQ2004 at the call, where it went out as the operator of a list
