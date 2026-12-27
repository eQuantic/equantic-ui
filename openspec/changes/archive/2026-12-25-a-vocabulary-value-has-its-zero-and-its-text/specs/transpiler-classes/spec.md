## MODIFIED Requirements

### Requirement: A member TypeScript reads as never null starts as a value TypeScript takes

A member whose start is C#'s null, or the `undefined` a struct with no twin starts as, SHALL be said to be one where
TypeScript reads the member as never null, so the runtime's strict build takes the twin. A member that may be null SHALL
keep its bare start, and a member of a vocabulary struct SHALL start as the struct's zero.

#### Scenario: A struct with no zero of its own

A vocabulary struct has a zero of its own, so the member starts as it.

- **WHEN** a class declares `public TypeStyle Code { get; }` and `public TypeStyle? Maybe { get; }`
- **THEN** its twin starts `this.code = TypeStyle.$zero();` and `this.maybe = null;`

## REMOVED Requirements

### Requirement: A component's field of a struct with no zero twin is left as a property of one is

**Reason**: every vocabulary struct's twin has its zero now, so no such struct is left.
**Migration**: none. A field of a vocabulary struct starts as its zero, as .NET's does.

## ADDED Requirements

### Requirement: A component's field of a vocabulary struct starts as its zero

A component's instance or static field whose type is a vocabulary struct (`SizeValue`, `EdgeInsets`), declared with no
initializer, SHALL start as that struct's zero, as .NET's field does. A field of a struct with no twin in the browser, one of
.NET's own, SHALL be declared with no initializer, so that its module type-checks: the instance field definitely assigned,
and the static one bare.

#### Scenario: An init setting backed by a struct field

- **WHEN** a component declares `private SizeValue _width;` and `public SizeValue Width { get => _width; init => _width = value; }`
- **THEN** its module declares `_width: SizeValue = SizeValue.$zero();`, `tsc` accepts it, and a `Width` never set reads as
  hug, as in .NET

#### Scenario: A struct of .NET's own with no twin

- **WHEN** a component declares `private static System.Range _shared;`
- **THEN** its module declares the field with no initializer, and `tsc` accepts it
