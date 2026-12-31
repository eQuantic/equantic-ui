## MODIFIED Requirements

### Requirement: A number a Flexible cannot hold is refused where it is written

A negative weight, a negative shrink, and a basis that is negative or not a finite number SHALL be
refused where they are written, never clamped: with an `ArgumentOutOfRangeException` naming the
parameter, through the constructor and through the factory, in C# and in the browser's twin.

#### Scenario: A negative weight in C#

- **WHEN** an app builds `Flexible(child, flex: -1)` or `new Flexible(child, -1)`
- **THEN** an `ArgumentOutOfRangeException` whose parameter is `flex` is thrown

#### Scenario: A basis that is not a size

- **WHEN** an app builds `Flexible(child, basis: float.NaN)` or `Flexible(child, basis: -20)`
- **THEN** an `ArgumentOutOfRangeException` whose parameter is `basis` is thrown

#### Scenario: The twin's trailing config

- **WHEN** a hand-written call of the runtime writes `new Flexible(child, 1, 0, 1, false, { flex: -1 })`
- **THEN** the runtime's `tsc` refuses it: what follows the parameters holds what every node carries, and no weight

### Requirement: A flexible Spacer's weight is one or more

A flexible `Spacer`'s weight SHALL be 1 or more, and a weight below 1 SHALL be refused where it is
written, never raised to 1: with an `ArgumentOutOfRangeException` whose parameter is `flex`, through
the constructor and the factory alike, in C# and in the browser's twin. The rigid form,
`Spacer.Fixed` (`Gap` through the factories), SHALL keep a weight of zero and the length it was
given.

#### Scenario: A weight below one in C#

- **WHEN** an app builds `Spacer(0)` or `new Spacer(-3)`
- **THEN** an `ArgumentOutOfRangeException` whose parameter is `flex` is thrown

#### Scenario: A weight below one in the twin

- **WHEN** the browser builds `new Spacer(0)`, `new Spacer(0.5)` or what `Spacer(0)` was written as
- **THEN** the same exception is thrown

#### Scenario: The rigid form and a weight as written

- **WHEN** an app builds `Spacer.Fixed(24)` or `Gap(24)`, and a row that holds `new Spacer(3)`
- **THEN** the rigid spacer's weight is 0 and its length 24, and the row's spacer is lowered to `flex: 3 1 0%`
