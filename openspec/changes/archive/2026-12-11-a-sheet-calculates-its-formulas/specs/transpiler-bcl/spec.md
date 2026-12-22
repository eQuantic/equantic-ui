## MODIFIED Requirements

### Requirement: A .NET property or field nothing carries fails the build

A read of a property or a field of a .NET type that no translation answers SHALL fail the build with
EQ2004, naming the member, unless a value the browser holds carries the member by its own name: a
string's, an array's and a span's `Length`, the members an exception's twin carries, a decimal's
`Scale`, a `KeyValuePair`'s `Key` and `Value`, the scalar members of a `NumberFormatInfo`, the separators
of a `DateTimeFormatInfo` and the `ListSeparator` of a `TextInfo`. A member
an interface declares SHALL NOT be refused, since the value read through the interface may be a type of
the app's own. A chain of such reads SHALL be refused once, at its first member, whether it is read
through `.` or through `?.`, and a read made on a value a translation answered SHALL be asked as any
other. A culture handed to a call that reads it from how the call names it SHALL NOT be read as a value.

#### Scenario: A culture's property

- **WHEN** a component reads `CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator`
- **THEN** the build fails with one EQ2004 naming `System.Globalization.CultureInfo.CurrentUICulture`;
  in the browser `CultureInfo` was not defined

#### Scenario: A member of a culture's text info nothing carries

- **WHEN** a component reads `CultureInfo.CurrentCulture.TextInfo.CultureName`
- **THEN** the build fails with one EQ2004 naming `System.Globalization.TextInfo.CultureName`

#### Scenario: A chain through `?.`

- **WHEN** a component reads `error?.TargetSite?.Name`, where `error` is an `Exception`
- **THEN** the build fails with one EQ2004 naming `System.Exception.TargetSite`

#### Scenario: A member the runtime does not carry

- **WHEN** a component reads `Environment.NewLine`, `typeof(string).Name` or `new List<int>().Capacity`
- **THEN** the build fails with EQ2004 naming the member; each read undefined in the browser

#### Scenario: A member the browser carries

- **WHEN** a component reads `"ab".Length`, an exception's `ParamName`, a dictionary pair's `Key` or
  an `IGrouping`'s `Key`, or calls `char.ToUpper('i', CultureInfo.InvariantCulture)`
- **THEN** the build reports nothing

#### Scenario: A decimal's scale

- **WHEN** browser-side code reads `(1m / 3m).Scale` and `100.50m.Scale`
- **THEN** they are 28 and 2, as in .NET

## ADDED Requirements

### Requirement: A culture's list separator is read as .NET reads it

`CultureInfo.CurrentCulture.TextInfo.ListSeparator` SHALL read in the browser as the page's culture's list
separator, and `CultureInfo.InvariantCulture.TextInfo.ListSeparator` as the invariant culture's, each the value
.NET answers for that culture, carried by the culture's data as the decimal and group separators are and never
derived from them. A write to it SHALL fail the build with EQ2004.

#### Scenario: A list separator that does not follow the decimal separator

- **WHEN** browser-side code reads `CultureInfo.CurrentCulture.TextInfo.ListSeparator` on a de-CH page
- **THEN** it is `;`, as in .NET, where the decimal separator is `.`

#### Scenario: The cultures a formula is typed in

- **WHEN** browser-side code reads it on an en-US, a pt-BR, a de-DE and a fr-FR page
- **THEN** it is `,`, `;`, `;` and `;`, as in .NET

#### Scenario: The invariant culture on any page

- **WHEN** browser-side code on a pt-BR page reads `CultureInfo.InvariantCulture.TextInfo.ListSeparator`
- **THEN** it is `,`

#### Scenario: A write

- **WHEN** a component assigns `CultureInfo.CurrentCulture.TextInfo.ListSeparator`
- **THEN** the build fails with EQ2004
