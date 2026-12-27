## ADDED Requirements

### Requirement: A theme's value with no form on the wire is a build error

The analyzer the web SDK's generator and the native SDK's generator both carry SHALL report EQ3108, an
error, on a type handed to `ThemeValues.Of`, laid over a theme with `ThemeValues.With` or
`theme.With(values: …)`, or named by `Value<T>()` or `Get<T>()`, when the type has a public member with no
form on the wire, or is itself such a type or a value type. A member has a form when it is a number, a
flag, a string, an enum, a list, an array, a set or a dictionary of members that have one, or a record or a
struct whose public members all have one; a delegate, an `object`, an interface, an abstract type, a class
that is not a record (a node, a component, a service) and any other type of the platform have none. The
message SHALL name the type and the member, by its path from the record. The calls SHALL be bound by their
symbols, never by their names. A record handed as an `object` and a type parameter SHALL NOT be reported.

#### Scenario: A delegate in a record

- **WHEN** an app declares `record Inks { public Func<int, ColorToken> Pick { get; init; } }` and passes it to
  `ThemeValues.Of`, or reads it with `theme.Value<Inks>()`
- **THEN** the build fails with EQ3108: `'Inks' cannot be a theme's value: its member 'Pick' is
  'System.Func<int, eQuantic.UI.Primitives.ColorToken>', a delegate, …`, whichever SDK builds it

#### Scenario: A record of the vocabulary's values

- **WHEN** a record holds `ColorToken`, `VariantColors`, `TypeStyle`, `FontFamily`, `EdgeInsets`, `ShadowSpec`,
  `MotionSpec`, `Curve`, numbers, flags, strings, an enum, lists and dictionaries of records, and itself
- **THEN** nothing is reported

#### Scenario: A method of another type that shares the name

- **WHEN** an app calls its own `Bag.Get<Inks>()`
- **THEN** nothing is reported
