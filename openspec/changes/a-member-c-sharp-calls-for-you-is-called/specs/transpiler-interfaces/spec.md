## ADDED Requirements

### Requirement: A member an interface keeps for itself answers through the interface

A `sealed` method, property, indexer or event of an interface, which no type implements, SHALL run the interface's own body wherever it is reached through the interface, on
a class, a record, a struct and a type below one that takes the interface, the interface the app's or a referenced project's. A type's own member of that name SHALL
answer where C# binds the type's, and an interface's that hides another's SHALL be apart from it. What the body calls, the interface's private members among it, SHALL answer as in .NET.

#### Scenario: A method and a property

- **WHEN** `IShown t = new Shown(); return t.Help() + t.Seven;` runs over `sealed string Help() => "help";` and `sealed int Seven => 7;` of `IShown`
- **THEN** it answers `help7`, as in .NET, where `Help` threw and `Seven` was undefined

#### Scenario: A type with its own member of the name

- **WHEN** the class declares `public string Help() => "mine";`
- **THEN** `new Shown().Help()` answers `mine` and `((IShown)new Shown()).Help()` answers `help`, as in .NET
