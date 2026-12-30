## ADDED Requirements

### Requirement: A server-only member C# calls for the code is refused where it calls it

A `[ServerOnly]` `Add` of an element, a collection builder's method, a `GetAwaiter` and a method of the awaiter it answers, the type's own or an extension's, SHALL fail the build
with EQ2010 at the expression that has C# call it, naming the member.

#### Scenario: An extension's Add

- **WHEN** `new Bag { 1 }` or `Bag b = [1];` in a page adds through `[ServerOnly] public static void Add(this Bag bag, int x)`
- **THEN** the build fails with EQ2010 in the page, naming `BagAdds.Add`

### Requirement: A loop over an array reaches no enumerator of the app's

A `foreach` over an array SHALL build whatever cursor of the app's keeps a member on the server, since .NET's own walks an array. A `foreach` over a sequence held as an interface, which may be
that cursor's, SHALL be refused as before.

#### Scenario: A marked Dispose elsewhere in the app

- **WHEN** some class of the app declares `[ServerOnly] public void Dispose()` on an `IEnumerator<int>`, and a page runs `foreach (var n in new[] { 1, 2 })`
- **THEN** it builds and answers as .NET does, where it failed with EQ2010, and the same loop over an `IEnumerable<int>` still fails with it
