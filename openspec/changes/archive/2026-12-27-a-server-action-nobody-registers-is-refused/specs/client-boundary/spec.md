# Spec Delta: client-boundary

## MODIFIED Requirements

### Requirement: A server mark on an accessor is refused where it is declared

eqc SHALL fail the build with EQ2019 where the accessor is declared, naming the type, the member and the
accessor, for `[ServerAction]` on any accessor, of an event, a property or an indexer, in any type it
writes; and for `[ServerOnly]` on an accessor of a property or an indexer. The mark SHALL be read from
the accessor's symbol, so an alias marks it too, and on either half of a partial property.
`[ServerOnly]` on an event's `add` or `remove` SHALL keep the accessor on the server, as before, and SHALL
NOT be refused. An accessor of an extension block's member is asked as one of the type that holds the block, and an
interface's SHALL be refused, once, where a type that crosses takes the interface, whether it takes the default or writes the
member itself. The mark of a compiled package's interface is in no source, so it SHALL be refused at the accessor the app writes, and
the message SHALL say to implement the interface in a `[ServerOnly]` class, since the mark is not the app's to take off.

#### Scenario: A Server Action on an accessor

- **WHEN** a component declares `public event Action Fired { [ServerAction] add => _f += value; remove => _f -= value; }`
  or `public string Label { [ServerAction] get => "x"; }`, or a class declares an event whose `add` is
  `[ServerAction]`
- **THEN** the build fails with EQ2019 at the declaring file, naming `Fired` or `Label`, where it built, the
  component's `add` was left out of its twin in silence, its getter crossed, and the class's `add` crossed

#### Scenario: A server-only accessor of a property or an indexer

- **WHEN** `record Card(int Id)` declares `public string Note { [ServerOnly] get => "kept on the server"; }`, or
  `class Ledger` declares `public int this[int i] { [ServerOnly] get => i + 42; }`, and client code reads it
- **THEN** the build fails with EQ2019 at the declaring file, naming the member, where the getter crossed into
  the twin with its body

#### Scenario: A mark on the half of an interface's static that defines it

- **WHEN** `partial interface IVault` declares `static partial string Secret { [ServerOnly] get; }` and
  `static partial string Secret { get => "kept on the server"; }`, and client code reads `IVault.Secret`
- **THEN** the build fails with EQ2019 at the declaring file, naming `Secret`, and so does a `[ServerAction]` there

#### Scenario: A mark on an extension's or an interface's accessor

- **WHEN** a static class declares `extension(int n) { public string Kept { [ServerAction] get => "kept on the server"; } }`
  and client code reads `1.Kept`, or an interface declares `string Label { [ServerAction] get; }` and two classes that cross
  write `Label`
- **THEN** the build fails with EQ2019 at the accessor, once, where the getter's body crossed, and so it does for `[ServerOnly]`

#### Scenario: A server-only event accessor

- **WHEN** an event's `remove` is `[ServerOnly]` and client code subscribes with `+=`
- **THEN** the build succeeds, and no twin holds the `remove`'s body
