## ADDED Requirements

### Requirement: An element is added by the Add C# binds

An element of a collection initializer, of an object initializer's nested one and of a collection expression SHALL be added by the `Add` C# binds for it, an
extension method's or an extension block's included, handed what C# hands the call: an omitted argument's default, what a caller-info parameter is filled with
where the element is written (the text of its argument, of a spread too), save the path of the file, the tail a `params` packs, and each conversion. Each element SHALL be evaluated and added before the
next one is.

#### Scenario: The caller's name

- **WHEN** `Ask()` answers `new Bag { 1 }.Seen[0]` over `void Add(int x, [CallerMemberName] string by = "none") => Seen.Add(x + by)`
- **THEN** it answers `1Ask`, as in .NET, where it answered `1none`, and `new Bag { { 1, "me" } }.Seen[0]` answers `1me`

#### Scenario: An extension's Add

- **WHEN** `new Sack { 1, 2 }` runs over a `Sack` with no `Add` of its own and `static void Add(this Sack sack, int x)` in a static class
- **THEN** each element is added by the extension, as in .NET, where the page threw

### Requirement: A collection expression makes the type it is written for

A collection expression written for a class or a struct of the app's, of a referenced project's or of the vocabulary SHALL make that type: by the method its
`[CollectionBuilder]` names, handed the elements, or by its constructor, with the arguments a `with(…)` gives, and one `Add` for each element, a spread's among them.
An empty one SHALL make an empty one. One written for a type parameter SHALL fail the build with EQ2003.

#### Scenario: A type with its own Add

- **WHEN** `int[] a = [3, 4]; Bag b = [.. a, 1]; return b.Sum();` runs over a `Bag` whose `Add` keeps ten times what it is handed
- **THEN** it answers `80`, as in .NET, where `b` was an array and `Sum` threw

#### Scenario: A builder

- **WHEN** `Pouch p = [10, 20];` runs over `[CollectionBuilder(typeof(Pouches), nameof(Pouches.Create))] class Pouch`
- **THEN** `Pouches.Create` is handed the two values and `p` is what it answers, as in .NET

#### Scenario: A type parameter

- **WHEN** `static T Of<T>() where T : Bag, new() => [1, 2];` is built
- **THEN** the build fails with EQ2003 at the expression

### Requirement: An await goes through the GetAwaiter C# binds

An `await` over a type that is no task SHALL call the `GetAwaiter` C# binds for it, an extension's included, once. Where that answers a task's awaiter, it SHALL wait
for the task. Where it answers an awaiter the app writes, it SHALL ask `IsCompleted`, hand the rest of the method to `UnsafeOnCompleted` where the awaiter has one and to `OnCompleted`
otherwise when it is not complete, and answer `GetResult()`, whose exception is the `await`'s. An `await` over a type or an awaiter the browser has no form of SHALL fail
the build with EQ2004 at the `await`, and an `async` method, local function or lambda that answers a type of the app's, which C# makes through the type's
`[AsyncMethodBuilder]`, SHALL fail it at the function.

#### Scenario: An async method of the app's own task type

- **WHEN** a page declares `async Work Go()` over `[AsyncMethodBuilder(typeof(WorkBuilder))] class Work`
- **THEN** the build fails with one EQ2004 at the method, where the browser's function would answer a promise with none of `Work`'s members

#### Scenario: An awaiter of the app's

- **WHEN** `await new Wait() + 1` runs over a `GetAwaiter()` whose awaiter gives 5, the type's own or an extension's, complete or completed later
- **THEN** it answers `6`, as in .NET, where it answered text with the object in it

#### Scenario: A task's awaiter

- **WHEN** `GetAwaiter()` answers `Task.FromResult(5).GetAwaiter()`
- **THEN** `await new Wait() + 1` answers `6`, as in .NET, where the build failed

#### Scenario: A type of a package with no twin

- **WHEN** a page awaits a type of a compiled package that is no task
- **THEN** the build fails with one EQ2004 at the `await`, naming the type
