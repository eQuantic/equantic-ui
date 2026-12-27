## MODIFIED Requirements

### Requirement: A type named like an enum's union is its own

A vocabulary enum's union SHALL be named, in every module eqc writes, with a character C# cannot spell
(`$DensityValue` for `Density`), so a type of any name an app or the vocabulary declares beside the enum
SHALL be that type, imported from its own module, and never taken for the union. Every top-level non-flags enum
of the vocabulary's assemblies SHALL have its union, an internal one included, since a twin imports the union of
whatever enum its C# names. A `file` enum, whose metadata name no code can say, SHALL have none. A twin SHALL name
a union only for an enum that has one: a nested enum, which is its owner's, and a `file` enum SHALL cross as the
member string they are.

#### Scenario: An app's record named like the union

- **WHEN** an app declares `record DensityValue(int Rows)` and a component whose constructor takes a
  `Density` and a `DensityValue`
- **THEN** the component's module imports `DensityValue` from the app's module and `$DensityValue` from
  the runtime, and it builds and runs as .NET runs it, with type annotations on and off

#### Scenario: An internal enum has its union

- **WHEN** an assembly holds an internal top-level enum, a `file` enum and a public class with a nested enum
- **THEN** the generator's list of unions holds the internal enum, and neither the `file` one nor the nested one

#### Scenario: A twin names no union the runtime does not write

- **WHEN** a class of the vocabulary holds a field of a private nested enum, one of a `file` enum, one of an internal
  top-level enum, and a static array of a public top-level enum
- **THEN** the nested and the `file` fields are annotated `string`, the internal one `$HeldValue`, the array
  `$ProbeErrorValue[]`, and the module imports no union but those two
