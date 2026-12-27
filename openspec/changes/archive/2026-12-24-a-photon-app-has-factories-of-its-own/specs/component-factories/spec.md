## ADDED Requirements

### Requirement: An app's surface is the same on every target

An app built with the native SDK SHALL get the factories an app built with the web SDK gets, for its own components and for
those of the projects it references, by the same rules, and the form of each of its `[FormModel]` classes. Each SDK SHALL
hand its generator the same input. `EqGenerateFactorySurface=false` in the project SHALL leave out the factories and nothing
else either SDK's generators write or check.

#### Scenario: A component both apps compile

- **WHEN** a web app and a Photon app compile the same file, which declares `BrandSpecimen` and is composed elsewhere as
  `BrandSpecimen()`
- **THEN** both build, and each has the factory in its own `AppUI`

#### Scenario: A device head, from the packages

- **WHEN** `dotnet new equantic-native --shell tabs` is built for `net10.0` and for `net10.0-android` against the packages alone
- **THEN** it builds, and its profile screen composes the app's own `SettingRow("Notifications", …)`

#### Scenario: A component that needs a device

- **WHEN** a Photon app declares `Place(string label, ILocation? location = null)` and composes `Place("Here")`
- **THEN** the factory takes the label alone and resolves the location from the scope, as on the web

#### Scenario: The factories switched off

- **WHEN** an app says `<EqGenerateFactorySurface>false</EqGenerateFactorySurface>`, composes its own components with `new`
  and marks a model `[FormModel]`
- **THEN** no `AppUI` is written, and the model's form is

### Requirement: A member the caller sets keeps its component out of the surface

A component with a `required` member, its own or a base's, that the constructor its factory would mirror does not say it sets
SHALL get no factory, and SHALL be composed with `new` and its initializer.

#### Scenario: A required member

- **WHEN** an app declares `Tile` with `public required string Title { get; init; }` and composes `new Tile { Title = "a" }`
- **THEN** the app compiles, and its surface holds no `Tile`

#### Scenario: A constructor that sets it

- **WHEN** `Seal(string maker)` sets its `required` member and is marked `[SetsRequiredMembers]`
- **THEN** the surface holds `Seal(string maker)`

#### Scenario: Two constructors elected

- **WHEN** a component with a `required` member marks two constructors `[UiFactory]`
- **THEN** the build says so with EQ3101, as it does for any component

### Requirement: A factory takes what the constructor takes

The surface SHALL compile in every app that compiles without it, one that treats warnings as errors included, and a call that
leaves a parameter out SHALL build, in .NET and in the browser, what the constructor builds without it. A component whose
constructor takes a parameter by `ref` or `out`, or a pointer, SHALL get no factory. A parameter whose name is a word of C#'s own SHALL keep its sign. A default SHALL be written as
the value it is: a text or a character escaped, a number no literal writes by its name, an enum's value cast to its type where
no member has it, and the same under a nullable type. A `params` collection SHALL be a parameter the caller may leave out,
which hands the constructor an empty one. A component or a constructor marked `[Obsolete]` or `[Experimental]` SHALL have a
factory marked the same, so a call of it is told what `new` would tell.

#### Scenario: A parameter named by a keyword

- **WHEN** a component's constructor takes `string @event`
- **THEN** the app compiles, and its factory takes `string @event`

#### Scenario: Flags with no member of their own

- **WHEN** a component's constructor takes `SafeEdges edges = SafeEdges.Top | SafeEdges.Start`, and a screen composes it with no
  argument
- **THEN** the component gets the top and the start, and not `None`

#### Scenario: A collection after a default

- **WHEN** a component's constructor is `Tally(string tag, int size = 2, params int[] items)`
- **THEN** the app compiles, and `Tally("a")` builds one of size 2 with no items

#### Scenario: A collection on the stack

- **WHEN** a component's constructor is `Marks(string tag, params ReadOnlySpan<int> items)` and reads `items.Length`, and a page
  composes `Marks("a")`
- **THEN** the page draws one with no items, as `new Marks("a")` does

#### Scenario: An obsolete component in an app whose warnings are errors

- **WHEN** an app with `TreatWarningsAsErrors` declares `Old`, marked `[Obsolete("Use Tile.")]`, and composes it nowhere
- **THEN** the app builds, and a screen that composes `Old()` gets the warning `new Old()` would

## MODIFIED Requirements

### Requirement: A referenced project's components get factories

The factory surface SHALL give a factory to every public component, with the rules of the app's own
components, of an assembly the app references that came from a project the build compiles from source
(not the SDK's own projects, not an icon pack), and to none of an assembly that came from a package. Every
such project SHALL get its factories wherever it comes in the app's references and whatever characters its
assembly's name holds. The surface SHALL stay in the namespace the app's own components share, or, for an
app with none or whose components share none, in the one its assembly's name gives, written as an identifier. A component of the app and one of a referenced
project with one name SHALL leave the factory to the app's, with EQ3102 naming the other.

#### Scenario: A library's component composed by a page

- **WHEN** a page of an app that references the project `Brand.Common` calls `Wordmark("Since 1998")`,
  and `Brand.Common` declares a public `Wordmark(string tagline = "")`
- **THEN** the surface holds `Wordmark(string tagline = "")` building `global::Brand.Common.Wordmark`, and
  the app compiles

#### Scenario: A project that is not the first referenced

- **WHEN** an app references `Domain`, a project with no component, and `Lib`, which declares
  `Seal(float size = 32)`, and a page calls `Seal(24)`
- **THEN** the app builds, and its surface holds `Seal(float size = 32f)` building `global::Lib.Sections.Seal`

#### Scenario: An assembly named with a character an analyzer config ends a value at

- **WHEN** the same `Lib` is built as an assembly named `Brand#Lib`
- **THEN** the app builds, and its surface holds `Seal(float size = 32f)`

#### Scenario: The compilation an editor loads

- **WHEN** a design-time build of the app's `Compile` alone runs
- **THEN** the compiler is handed `equantic.factory-projects.txt` among its additional files, naming
  `Domain` and `Lib`

#### Scenario: Components that share no namespace

- **WHEN** an app whose assembly is `my-shop` declares `Brand.Seal` and `Till.Screens.Desk`, and `Desk` composes `Seal(24)`
- **THEN** it compiles, and its surface is `my_shop.AppUI`

#### Scenario: A package's component

- **WHEN** `Brand.Common` came from a package rather than a project
- **THEN** the surface holds no `Wordmark`, and the page's call does not compile

#### Scenario: The shared library sample

- **WHEN** `samples/SharedLibrary/SharedLibrary.Web` composes `Wordmark()` and is built
- **THEN** its `AppUI` builds the library's `Wordmark`, its module draws it, and the page shows it in each
  of its languages
