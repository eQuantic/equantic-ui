## MODIFIED Requirements

### Requirement: A class's state is written as a field, never through an accessor of its name

A plain class's twin SHALL hold each member of its instance state as the instance's own property,
defined before its constructor writes it, so that the constructor's write never reaches an accessor or
a method of the member's name along the chain, as C# writes a field and never a property. The order
the constructor writes them in SHALL stay the order `a-class-is-built-as-csharp-builds-it` gives it.

A member that starts at a number, a boolean or a null, in a class or in a component, SHALL be defined
with that value, and the constructor SHALL write nothing for it, except where a base's constructor may
have written the member before: there it starts as `A base's constructor reads what its derived types
started` says.

#### Scenario: A field beside the property that exposes it

- **WHEN** `class Tally { private int count; public int Count => count; public void Inc() => count++; }`
  is built with `new Tally()` and `Inc()` is called twice
- **THEN** `Count` answers `2`, as in .NET, and the construction does not throw

#### Scenario: A number a filter keeps

- **WHEN** `class Tone { private double _level; private double _rate = 0.5; }` crosses
- **THEN** its twin's fields are declared `_level = 0` and `_rate = 0.5`, and its constructor writes neither

#### Scenario: A base's constructor that calls into the derived type

- **WHEN** `Square : Shape` declares `private int counted = 4;` and overrides the method `Shape`'s constructor calls, which counts
  its calls in a field of its own
- **THEN** the method reads 4 and its count is kept once `Square` is built, as in .NET
