## ADDED Requirements

### Requirement: A property's store is of the type C# gives its backing field

The store of a property that uses `field`, in a class, a record, a struct, a static class or a component, on the
instance or on the type, SHALL be declared with a null beside the property's own type where C# takes its backing field
for one that may be null: where the getter answers for a null field, and where an attribute on the field says so. Every
other store SHALL be declared with the property's own type. The property itself SHALL keep the type it declares.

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
