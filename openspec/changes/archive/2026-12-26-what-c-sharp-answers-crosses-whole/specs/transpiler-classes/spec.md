# transpiler-classes

## MODIFIED Requirements

### Requirement: A partial member is one member of its twin

The two halves of a partial method, constructor, property, indexer or event SHALL be one member of the twin,
whichever stands first, written from the half that implements it by every emitter, a class's, a static class's, a record's, a struct's and a
component's: the defining half SHALL hold no slot of its own, start no value in a constructor, and be
neither compared, hashed, printed nor copied as a record's or a struct's state. The property SHALL start
as its initializer says, whichever half carries it, in the order the initializer stands among the type's
others. A partial method nobody implements SHALL be in no twin, and a call of it SHALL be dropped with its arguments, as C#
drops it, behind `?.` and in a lambda's body included. The default an argument left out takes SHALL be the one the defining
half states, for a constructor as for a method, an extension called on its receiver included, since C# reads none the implementing half states.

#### Scenario: A partial property's setter

- **WHEN** a class declares `public partial int Level { get; set; }` and
  `public partial int Level { get => field; set => field = value * 2; }`, and `Level` is set to 3
- **THEN** `Level` reads 6, as in .NET, and so does a static partial property and a record's, whose
  equality and text read the property once

#### Scenario: A partial property its defining half starts

- **WHEN** a static class declares `public static partial int Started { get; set; } = 5;` and
  `public static partial int Started { get => field; set => field = value; }`
- **THEN** `Started` reads 5, as in .NET, and so do a class's instance property and a record's, where each read 0

#### Scenario: A partial indexer

- **WHEN** a class declares `public partial int this[int i] { get; }` and
  `public partial int this[int i] { get => i * 2; }`, and `new Grid()[4]` is read
- **THEN** it answers 8, as in .NET, and the build reports no EQ1007

#### Scenario: A partial event

- **WHEN** a class declares `public partial event Action? Rung;` and its implementing half with `add`
  and `remove`
- **THEN** the twin holds no field named `rung`, and `bell.Rung += handler` runs its `add`, as in .NET

#### Scenario: A component's partial method, its defining half first

- **WHEN** a component declares `private static partial VisualNode Of(string label);`, then its implementing half, and calls
  `Of("a")` in `Build`
- **THEN** the twin holds the method and the page draws, where the browser called a method that was not there

#### Scenario: A partial method nobody implements

- **WHEN** a class declares `partial void Changed(int by);` alone and runs `Changed(++count); Changed(++count);`
- **THEN** `count` keeps its value and nothing throws, as in .NET

#### Scenario: A partial constructor's default

- **WHEN** a class declares `public partial Asked(int a = 5);` and `public partial Asked(int a) { A = a; }`, and `new Asked()` runs
- **THEN** `A` is 5, as in .NET, in a class, a record, a struct, a component and an `HtmlElement`
