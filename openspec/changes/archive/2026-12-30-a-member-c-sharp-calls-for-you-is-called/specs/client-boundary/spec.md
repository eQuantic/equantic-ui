## ADDED Requirements

### Requirement: A server-only member C# calls for the code is refused where it calls it

A `[ServerOnly]` `Add` of an element, a collection builder's method, a `GetAwaiter` and a method of the awaiter it answers, the type's own or an extension's, SHALL fail the build
with EQ2010 at the expression that has C# call it, naming the member. An `Add` reached through a collection's interface, whose twin fills .NET's collections by a lowering of its own,
SHALL be refused where a class of the app's behind that interface keeps it on the server.

#### Scenario: An extension's Add

- **WHEN** `new Bag { 1 }` or `Bag b = [1];` in a page adds through `[ServerOnly] public static void Add(this Bag bag, int x)`
- **THEN** the build fails with EQ2010 in the page, naming `BagAdds.Add`

#### Scenario: An Add behind an interface

- **WHEN** a page writes `new Box { Items = { 1 } }` over `ICollection<int> Items { get; } = new Kept()`, whose `Kept` declares `[ServerOnly] public void Add(int x)`
- **THEN** the build fails with EQ2010 at the element, naming `Kept.Add`

### Requirement: What a collection expression constructs is read as what `new` constructs

A collection expression over a class of the app's SHALL be asked, of an object both sides hold, what a `new` of that class is: what the initializers of its members read, what its construction gives them,
and that an empty one is an object of the class. EQ2021 SHALL refuse the one where it refuses the other.

#### Scenario: A member that starts with another value on each side

- **WHEN** a held `Cart` starts with `private readonly Ids _ids = [1];` and `Ids` declares `public Guid Key = Guid.NewGuid();`, which the browser's code reads
- **THEN** the build fails with EQ2021, as it does for `new Ids { 1 }`

### Requirement: A loop over an array reaches no enumerator of the app's

A `foreach` over an array SHALL build whatever cursor of the app's keeps a member on the server, since .NET's own walks an array. A `foreach` over a sequence held as an interface, which may be
that cursor's, SHALL be refused as before.

#### Scenario: A marked Dispose elsewhere in the app

- **WHEN** some class of the app declares `[ServerOnly] public void Dispose()` on an `IEnumerator<int>`, and a page runs `foreach (var n in new[] { 1, 2 })`
- **THEN** it builds and answers as .NET does, where it failed with EQ2010, and the same loop over an `IEnumerable<int>` still fails with it
