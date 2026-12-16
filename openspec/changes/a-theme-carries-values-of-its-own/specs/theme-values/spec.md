## ADDED Requirements

### Requirement: A theme carries typed values of its own

A theme SHALL answer, through `IAppTheme.Values`, a set of records keyed by their type, empty by
default, so that a design language and an app each add the values the vocabulary does not name. The
set SHALL hold at most one record of a type, and SHALL list its records in the order they were given.
A theme that declares no values SHALL compile and draw as it did.

#### Scenario: A theme that declares none

- **WHEN** a theme an app wrote before this requirement is built against the SDK
- **THEN** it compiles unchanged and its `Values` is `ThemeValues.None`

#### Scenario: Two records of one type

- **WHEN** a theme calls `ThemeValues.Of(new Inks(), new Inks())`
- **THEN** it throws an `ArgumentException` naming `Inks`

### Requirement: A component reads a theme's own values as it reads the theme's members

`context.Theme.Value<T>()` SHALL answer the record of type `T` that the theme in effect at the
component's position carries: on the server, in the browser after hydration, and on Photon. When
that theme carries none, the read SHALL throw an exception whose message names `T` and the theme's
type, on .NET and in the browser alike. `theme.Values.Get<T>()` SHALL answer null there instead.

#### Scenario: A record's colour on both targets

- **WHEN** a theme carries `new Inks { Forest = new ColorToken(light, dark) }` and a component fills
  a box with `context.Theme.Value<Inks>().Forest`
- **THEN** Photon paints `light` in the light mode and `dark` in the dark mode, and the web writes
  the box's fill as `light-dark(light, dark)`

#### Scenario: The first build in the browser

- **WHEN** a page whose `Build` reads `context.Theme.Value<Inks>()` is rendered on the server and
  built again in the browser
- **THEN** the browser's first build writes the classes the server wrote, and a second read answers
  the same instance as the first

#### Scenario: A theme without the record

- **WHEN** a component reads `context.Theme.Value<MaterialColorRoles>()` under `PhotonTheme`
- **THEN** the read throws, and the message names `MaterialColorRoles` and `PhotonTheme`

### Requirement: A value follows the modes its type carries

A colour of a record SHALL be a `ColorToken`, and SHALL resolve by the mode and the contrast level
of the target exactly as a colour of the vocabulary's own members does, with no code in the record
or in the component that names a mode.

#### Scenario: The contrast level

- **WHEN** a record's colour states legs for `ContrastLevel.More` and the person turns their
  system's contrast up
- **THEN** Photon paints the More leg, and the web paints it under `prefers-contrast: more`

### Requirement: A subtree lays values over the theme's

`theme.With(values: [...])` SHALL answer a theme whose `Values` are the given records laid over the
theme's own: a record replaces the one of its type and leaves every other, and every other member of
the theme is forwarded.

#### Scenario: One record replaced for a section

- **WHEN** a section is wrapped in `Theme(context.Theme.With(values: [inks with { Paper = other }]), child)`
- **THEN** a component under it reads `other` as `Paper`, a component beside it reads the app's, and
  a second record the theme carries is the same under both

### Requirement: A theme's own values cross to the browser with the theme

Every record a theme carries SHALL reach the browser in the theme's JSON, under its type's full
name, written by the serializer a Server Action's result is written by and revived by the record's
own hydration spec, so that every member is, in the browser, the value it was on the server. A theme
that carries no record SHALL send the JSON it sent before this requirement.

#### Scenario: A type style with a face

- **WHEN** a record holds a `TypeStyle` that names a family with files, is italic and follows the window
- **THEN** the style the browser reads has the same family and files, the same slant and the same
  fluid size

#### Scenario: A theme with no values

- **WHEN** `PhotonTheme` is serialized
- **THEN** its JSON is byte for byte what it was, with no `values` member

### Requirement: A record that cannot cross is refused when the app builds

A record of a theme's values SHALL hold data only: tokens, type styles, families, distances, insets,
shadows, motion, numbers, flags, strings, enums, and lists and records of them. A type given to
`ThemeValues.Of` or named by `Value<T>()` that has a public member of any other type SHALL be a
build error naming the member, in an app built with the web SDK and in one built with the native
SDK.

#### Scenario: A delegate in a record

- **WHEN** an app declares `record Inks { public Func<int, ColorToken> Pick { get; init; } }` and
  passes it to `ThemeValues.Of`
- **THEN** the build fails with a diagnostic naming `Pick`, whichever SDK builds it

### Requirement: A slot's type style crosses whole

A `TypeStyle` a component slot holds SHALL reach the browser with its face, its slant, its mono flag
and its fluid size, as a role of the type scale does.

#### Scenario: A slot names a face

- **WHEN** a theme's slot holds a `TypeStyle` with a family and `Italic` set
- **THEN** the slot the browser builds holds a style with that family and that slant

### Requirement: Material publishes the roles it derives

`eQuantic.UI.Material` SHALL answer, from `MaterialTheme.Values`, a `MaterialColorRoles` record
whose members carry Material's own role names and, for the baseline theme, the values of the
baseline scheme Google publishes. The record SHALL hold no role whose value was not read from
Google's scheme.

#### Scenario: A role read by an app

- **WHEN** an app on `MaterialTheme.Instance` fills a box with
  `context.Theme.Value<MaterialColorRoles>().InverseSurface`
- **THEN** the box is Material's baseline inverse surface in each mode, on the web and on Photon

#### Scenario: A seeded theme

- **WHEN** the theme is `MaterialTheme.FromSeed(seed)`
- **THEN** the record's primary, secondary, tertiary and neutral roles are derived from that seed, so
  a seed other than the baseline's answers a `Primary` other than the baseline's
