# A member C# calls for you is called

Closes #3098, #3286, #3291, #3292 and #3294, bugs under #3142 and its earlier parts.

## Why

C# finds some members by their name and calls them where the code names none. Each of these went to the browser as if nothing was called, or
failed the build of right C#:

- `new Bag { 1 }` over an `Add` with a `[CallerMemberName]` answered the parameter's own default (#3098).
- `Bag b = [1, 2]` over a type of the app's stayed an array, whose members of `Bag` threw, and an extension's `Add` was never asked, in a
  collection expression or in an initializer (#3286).
- `await new Wait()` over a type with its own `GetAwaiter` answered the object itself, with nothing said (#3294).
- `t.Help()` over a `sealed` member of an interface threw, and `t.Seven` was undefined (#3292).
- An interface that answers `IEnumerable.GetEnumerator()` with the generic one failed the build of every class that takes it, and a
  `foreach` over an array failed in an app where some class keeps its cursor's `Dispose` on the server (#3291).

## What Changes

- An element is added by the `Add` C# binds, an extension's included, handed what C# hands it: a caller's name and line, a `params` packed, a conversion.
- A collection expression over a type of the app's or a container of the vocabulary makes that type: by the method its `[CollectionBuilder]` names, or
  by its constructor and one `Add` an element.
- An `await` goes through the `GetAwaiter` C# binds, an extension's included, and waits for the awaiter it answers. One the browser has no form of
  fails the build with EQ2004 at the `await`.
- A `sealed` method, property, indexer or event of an interface answers through the interface, beside a member of the same name of the type's own.
- An interface's own explicit `GetEnumerator()` or `Current` stands beside the generic one, as a class's does, and a type that takes its iteration from an
  interface is walked.
- A `foreach` over an array asks for no cursor of the app's.
- A collection expression written for a type parameter fails the build with EQ2003, as `new T()` does: it went out as an array.
- Each of these members marked `[ServerOnly]` fails the build with EQ2010 where C# calls it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-expressions`: the element of an initializer, a collection expression over a type with its own members, and an `await` over a type of the app's.
- `transpiler-interfaces`: what an interface keeps for itself.
- `transpiler-sequences`: an interface's own `GetEnumerator`.
- `client-boundary`: what C# calls for the code, and what walks an array.

## Impact

eqc and one function of the runtime, which waits for an awaiter an app writes. An app writes nothing new. The served runtime grows by that function, and its
delta says by how much.
