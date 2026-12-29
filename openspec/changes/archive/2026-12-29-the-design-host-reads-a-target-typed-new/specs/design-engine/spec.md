## ADDED Requirements

### Requirement: A component is found in each form C# writes one

The engine SHALL find the component a span names whether the file writes it as `new Type(…)`, as `new(…)` with the type said by
where it goes, or as a call. `inspect` and every edit SHALL answer the second as they answer the first, for the component
and for a value an argument of it carries. A span that names a component SHALL never answer with the one around it. A
native frame's map SHALL hold the origin of a component written in any of the three.

A `new(…)` moved into a list that says another type SHALL take its own type with it, written as the file names it there, so
it is the component it was. An edit that takes out what said a list's type, and leaves a `new(…)` nothing to be, SHALL be
refused with the compiler's reason. A `new(…)` whose type has no name a stamp can write, a generic component over an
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

#### Scenario: A native frame

- **WHEN** a native frame is asked for of a page that holds components written `new(…)`
- **THEN** the frame is drawn, and each of them is on its map with the span of its own construction
