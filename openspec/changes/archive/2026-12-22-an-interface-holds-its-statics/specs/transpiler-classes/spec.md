## MODIFIED Requirements

### Requirement: A partial member is one member of its twin

The two halves of a partial property, indexer or event SHALL be one member of the twin, written from
the half that implements it by every emitter, a class's, a static class's, a record's, a struct's and a
component's: the defining half SHALL hold no slot of its own, start no value in a constructor, and be
neither compared, hashed, printed nor copied as a record's or a struct's state. The property SHALL start
as its initializer says, whichever half carries it, in the order the initializer stands among the type's
others.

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
- **THEN** the twin holds no field named `rung`
