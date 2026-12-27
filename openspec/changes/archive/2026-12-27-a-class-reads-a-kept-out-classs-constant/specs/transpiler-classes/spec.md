## ADDED Requirements

### Requirement: A property's store is of the type C# gives its backing field

The store of a property that uses `field`, in a class, a record, a struct, a static class or a component, on the
instance or on the type, SHALL be declared with a null beside the property's own type where C# takes its backing field
for one that may be null: where the getter answers for a null field, and where an attribute on the field says so. Every
other store SHALL be declared with the property's own type. The property itself SHALL keep the type it declares: what its
getter answers of a store declared with a null SHALL be written as a value, in TypeScript, where C#'s flow analysis says the
field is one and where the getter answers the field itself, the getter eqc writes included.

#### Scenario: A getter that answers for a null field

- **WHEN** a class declares `public string Text { get => field ?? ""; set => field = value.Length == 0 ? null : value; } = "";`,
  which C# compiles with no warning
- **THEN** its twin declares `$text: string | null`, and the runtime's strict `tsc` reads the write of the null

#### Scenario: A getter that does not

- **WHEN** the property is `public string Text { get => field; set => field = value.Trim(); } = "";`
- **THEN** its twin declares `$text: string`

#### Scenario: A nullable property and a value type

- **WHEN** the property is a `string?`, an `int` or an `int?`
- **THEN** its store is declared `string | null`, `number` and `number | null`, as the property is

#### Scenario: A function that answers a null

- **WHEN** the property is a `Func<string?>` whose getter answers for a null field
- **THEN** its store is declared `(() => string | null) | null`, the null the function answers being none of the store's

#### Scenario: A field C# proves a value

- **WHEN** a property is `[field: AllowNull] public string Loose { get; set => field = value; } = "";`, or its getter answers
  `field` after `ArgumentNullException.ThrowIfNull(field)`, in `field?.Length > 3 ? field : ""`, or reads `field.Length` in a
  lambda written after `if (field is null) return "";`
- **THEN** its twin reads `this.$loose!` there, and the runtime's strict `tsc` takes it, in a class as in a record and a component
