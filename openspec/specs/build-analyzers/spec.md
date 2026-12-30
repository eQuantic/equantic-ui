# build-analyzers Specification

## Purpose
What the SDK's Roslyn analyzers report in an app's code, in every build and in the editor as it is
typed: the mistakes that compile, render on the server and fail only where a page is built or read in
another language. Both SDKs hand them to an app, the web one and the native one.

## Requirements

### Requirement: A constant outside the values its parameter allows is a build error

The analyzer the web SDK's generator and the native SDK's generator both carry SHALL report EQ3106, an
error, where a call hands a compile-time constant to a parameter marked
`System.ComponentModel.DataAnnotations.AllowedValuesAttribute` and the constant is none of the values
the mark lists. Numbers SHALL compare by their value, whatever type each is written in. The message
SHALL name the value, the parameter, its method, the values it takes, and the mark's `ErrorMessage`
when it has one. A value known only when the code runs, a default the parameter writes for itself and
a `params` array SHALL NOT be reported. Every factory parameter that mirrors a constructor parameter
SHALL carry the same mark and words. `Icon`'s `size` SHALL carry no mark: any size above zero is one.

#### Scenario: An icon of any size

- **WHEN** an app's code writes `Icon(Icons.Search, 18)` or `new Icon(Icons.Search, 22.5f)`
- **THEN** nothing is reported: any size above zero is an icon's

#### Scenario: An icon of a named size, written any way

- **WHEN** the size is `20`, `16`, `(float)32d`, `IconSize.Lg`, omitted, or a variable
- **THEN** nothing is reported

#### Scenario: An app's own mark

- **WHEN** an app declares `Mode([AllowedValues("grid", "list")] string mode)` and calls `Mode("table")`
- **THEN** the build fails with EQ3106: `"table" is not a value 'mode' of Mode(…) allows: it takes "grid" or "list".`

#### Scenario: An app's component, through its generated factory

- **WHEN** an app's component takes `[AllowedValues(1, Spans.Wide)] int span` and a screen calls `Tile(span: 3)`
- **THEN** the generated factory's parameter carries the mark with its values written as literals, and the
  build fails with EQ3106

#### Scenario: A mark of ints on a double

- **WHEN** a parameter `[AllowedValues(1, 2)] double zoom` is handed `2` and `3.0`
- **THEN** only `3` is reported

### Requirement: A resx accessor read once into a static is a warning

The same analyzer SHALL report EQ3107, a warning, where a resx catalog's accessor (the shape Visual
Studio's `ResXFileCodeGenerator` writes, recognised as eqc recognises it) is read in a static field's
initializer, a static property's initializer or a static constructor, and SHALL name the accessor and
what runs once. A read in a getter, a method, a lambda, a local function or an instance's field SHALL
NOT be reported, nor a static property of a class that is not a catalog.

#### Scenario: A static field

- **WHEN** an app writes `static readonly string Heading = Strings.Title;`
- **THEN** the build warns EQ3107: `'Strings.Title' is read once, when the static 'Heading' is initialized, …`

#### Scenario: A getter

- **WHEN** an app writes `static string Heading => Strings.Title;`
- **THEN** nothing is reported

#### Scenario: Every accessor of a collection

- **WHEN** an app writes `static readonly string[] Lines = [Strings.Title, Strings.Subtitle];`
- **THEN** each of the two accessors is reported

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

### Requirement: An image built from constants that needs an aspect nobody states is a build error

The analyzer the web SDK's generator and the native SDK's generator both carry SHALL report EQ3109, an
error, where a call to `Image`'s constructor, or to a factory that mirrors it, hands `source` a `string`
constant, and either leaves `width` or `height` out (or writes `SizeValue.Hug` for it) with `aspectRatio`
left out or a constant 0, or leaves both out, whatever `aspectRatio` says: a string states no size, and a
ratio states a side only from the other one, so the image could only throw where it is built. The message
SHALL name the source, the axis left out and what to write: an `aspectRatio`, the other size, or a source
that states its size, a member of `Images` or an `ImageSource` built with one. A source that is not a
`string` constant, a call that gives both sizes, and a call that gives one size and an `aspectRatio` that is
not a constant SHALL NOT be reported: the constructor's own check holds them.

#### Scenario: A constant address that fills

- **WHEN** an app's code writes `Image("/images/hero.jpg", SizeValue.Fill)` or
  `new Image("/images/hero.jpg", height: 200)`
- **THEN** the build fails with EQ3109, naming `/images/hero.jpg` and the axis left out

#### Scenario: A ratio and no size

- **WHEN** an app's code writes `Image("/images/hero.jpg", aspectRatio: 1.5f)`
- **THEN** the build fails with EQ3109, naming both sides

#### Scenario: What is not reported

- **WHEN** the call is `Image("/images/hero.jpg", 640, 360)`, `Image("/images/hero.jpg", SizeValue.Fill, aspectRatio: 16f / 9)`,
  `Image(Images.Hero, SizeValue.Fill)`, `Image(photo.Url, SizeValue.Fill)` or
  `Image(new ImageSource("/images/hero.jpg", 1600, 900), SizeValue.Fill)`
- **THEN** nothing is reported

#### Scenario: A constant declared elsewhere

- **WHEN** the source is `const string Hero = "/images/hero.jpg";` and the call is `Image(Hero, SizeValue.Fill)`
- **THEN** the build fails with EQ3109

#### Scenario: A Photon app meets it too

- **WHEN** an app built with `eQuantic.UI.Sdk.Native` writes `Image("photo.png", SizeValue.Fill)`
- **THEN** its build fails with EQ3109
