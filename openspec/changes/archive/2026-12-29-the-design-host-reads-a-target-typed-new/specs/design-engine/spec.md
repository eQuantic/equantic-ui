## ADDED Requirements

### Requirement: A component is found in each form C# writes one

The engine SHALL find the component a span names whether the file writes it as `new Type(…)`, as `new(…)` with the type said by
where it goes, or as a call. `inspect` and every edit SHALL answer the second as they answer the first, for the component
and for a value an argument of it carries. A span that names a component SHALL never answer with the one around it. A
native frame's map SHALL hold the origin of a component written in any of the three.

A `new(…)` moved to where C# reads another type SHALL take its own type with it, by the shortest name that C# reads there as
that type, so it is the component it was. An edit that would leave a `new(…)` it did not write as another component SHALL be
refused, and the reason SHALL name the type to write: one beside it, because of what a list infers its type from or which
constructor a call then means, and one inside the element that is moved, where a call around it means another method in its
new place. One that leaves it nothing to be SHALL be refused with the compiler's reason. A `new(…)` that C# read no type for,
in a list that does not compile, was no component, so the edit that repairs the list SHALL be applied. A `new(…)` whose type has no name a stamp can write, a generic component over an
anonymous type, SHALL be left out of a native frame's map, and the frame SHALL be drawn.

#### Scenario: A field that says the type

- **WHEN** a component holds `private readonly CodeEditor _editor = new("var total = 1;", "csharp") { Height = 120 };` and that
  node is inspected
- **THEN** the answer is a `CodeEditor`, with `Height` among its properties and `120` as its value
- **AND** `setProperty` with `Height` and `160` answers the edit that writes it in the same braces

#### Scenario: An argument whose parameter says the type

- **WHEN** `Held(new(0.7f))` hands a `Meter` to a method, and the argument is inspected
- **THEN** the answer is the `Meter`, and not what `Held` returns

#### Scenario: A value an argument carries

- **WHEN** a `Box` is written `new(style: new() { Padding = EdgeInsets.All(Space.S2) })`
- **THEN** the members of `style` are answered as properties, and `setProperty` with `style.Background` adds it to those braces

#### Scenario: A move into a list of another type

- **WHEN** `new(0.4f)`, a `Meter` in a list of `Meter`, is moved into a `Row`'s children
- **THEN** the row holds `new Meter(0.4f)`
- **AND** the same move into a list of `Gauge`, which has a constructor of the same shape, is refused, as `new Meter(0.4f)` is

#### Scenario: A name that is another component's there

- **WHEN** a `new(0.4f)` of the global `Odd.Meter` is moved into a `Row` of a file in `namespace App`, which has an `App.Odd.Meter`
  of its own
- **THEN** the row holds `new global::Odd.Meter(0.4f)`

#### Scenario: An edit beside one

- **WHEN** a list with no type of its own holds `[new Meter(0.8f), new(0.9f)]`, and a `Base` that `Meter` derives from is put in it
- **THEN** the edit is refused, since the `new(0.9f)` would build a `Base`, and the reason says to write `new Meter(…)` first

#### Scenario: One inside what is moved

- **WHEN** `Line(new(0.2f))`, whose `Line` takes a `Meter`, is moved into another component of the file, which has a `Line` of
  its own that takes a `Gauge`
- **THEN** the move is refused, and the reason says to write `new Meter(…)` first

#### Scenario: A list that does not compile

- **WHEN** a `Gauge` is taken out of `[new Meter(0.8f), new(0.9f), new Gauge(2f)]`, a list no one type is read for
- **THEN** the edit is applied, and `new(0.9f)` is a `Meter`

#### Scenario: A native frame

- **WHEN** a native frame is asked for of a page that holds components written `new(…)`
- **THEN** the frame is drawn, and each of them is on its map with the span of its own construction
