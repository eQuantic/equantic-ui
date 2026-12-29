# client-boundary Specification Delta

## MODIFIED Requirements

### Requirement: A method only the server calls stays on the server by its contract

A method that implements an interface's method marked `[ServerOnly]`, implicitly or explicitly, for the type that declares
it or for one of the same project that inherits it, or as an interface's default, or overrides one that does, or has a body
that one that does overrides, or overrides a class's method so marked, SHALL stay
out of the twin as if it were marked itself, in a component and in any class that crosses, and client code that names it
SHALL fail the build with EQ2010. A method is one in every form C# writes it: a static one, an operator, a conversion and an
event's `add` and `remove`, those of a field-like event included. What an interface asks SHALL be asked of each type that takes it,
wherever the base it overrides was read from: an override in a type that takes no such interface SHALL cross, whatever another heir of
the same base takes. Where a type that crosses takes the interface and a method of another project answers it, with nothing said there,
eqc SHALL fail the build with EQ2019 at that type, since that project's module holds the method: once for the types derived from
it, once for an event, and at the half of a partial type that takes the interface. The message SHALL say what can be written, which for
the method the browser draws a component with is to take the mark off the contract. A message that refuses a call SHALL name every
member that marks what it reaches. The contract SHALL be read alike from the app's own source, from a referenced project's and from a
compiled package, and the source generator SHALL take the method for server code. One marked `[ServerAction]` SHALL be the action it
says it is. `IHandleMetadata.ConfigureMetadata`, `IRequireAssets.ConfigureAssets`,
`IComponentAssetProvider.ConfigureAssets` and `IServerPrefetch.PrefetchAsync` SHALL be marked so, and `SeoBuilder` and
`AssetBuilder` SHALL be host-only types.

#### Scenario: A page that states its metadata

- **WHEN** a page implements `IHandleMetadata` with `public void ConfigureMetadata(SeoBuilder seo) => seo.Title("a");`, with
  a block or an expression, and carries no mark
- **THEN** the build succeeds, the server writes the title, and the page's module holds no `configureMetadata`

#### Scenario: A base that does not name the contract

- **WHEN** `abstract class SeoPage` writes `public void ConfigureMetadata(SeoBuilder seo)` and `class A : SeoPage,
  IHandleMetadata` is the page, or an interface over `IHandleMetadata` implements it by default for the page
- **THEN** the build succeeds, and no module holds the method

#### Scenario: A base whose method every page overrides

- **WHEN** `abstract class SeoPage : StatelessComponent` writes `public virtual void ConfigureMetadata(SeoBuilder seo)` with
  a body, and the page that names `IHandleMetadata` overrides it and calls `base.ConfigureMetadata(seo)`
- **THEN** the build succeeds, and no module holds either

#### Scenario: An override beside the one that fulfils it

- **WHEN** `Report : Line, IReport` fulfils a `[ServerOnly]` `IReport.Text` by its override of the abstract `Line.Text`, and
  a page calls `new Plain().Text()`, another override of it
- **THEN** the build succeeds, and `Plain`'s module holds its method

#### Scenario: A method of the page's that takes the builder

- **WHEN** a page declares `static void Share(SeoBuilder seo) => seo.Title("a");`
- **THEN** the build fails with EQ2010, and succeeds once the method is `[ServerOnly]`

#### Scenario: An event the server alone subscribes to

- **WHEN** an interface declares `[method: ServerOnly] event Action On;`, in the app, in a referenced project or in a compiled
  package, and a class that crosses writes `public event Action On { add => _ = "kept"; remove => _ = "kept"; }`
- **THEN** the class's module holds neither accessor, and a client's `s.On += a` fails the build with EQ2010, whose message says to
  take the mark off the interface's `On`

#### Scenario: The heirs of one base

- **WHEN** `abstract class Line` declares `abstract string Text();`, in the app or in a referenced project, `abstract class Mid : Line,
  IReport` takes a `[ServerOnly]` `IReport.Text`, and `Report : Mid` and `Plain : Line` override it
- **THEN** no module holds `Report`'s method, `Plain`'s holds its own, a page that calls `new Plain().Text()` builds, and one that calls
  `new Report().Text()` fails with EQ2010, whose message names `IReport.Text`

#### Scenario: A contract another project answers

- **WHEN** a referenced project's `Shelf` writes `public void Of()`, and a class of the app that crosses is `Store : Shelf, IStore`, over
  a `[ServerOnly]` `IStore.Of`
- **THEN** the build fails with one EQ2019 at `Store`, which names both methods and that project, and succeeds once `Shelf.Of` is marked
  there or `Store` answers `IStore.Of` itself

#### Scenario: An event an interface answers by default

- **WHEN** a derived interface writes `event Action IStore.On { add => Help(); remove => Help(); }` for one so marked, with a private
  `Help`, and a class that crosses takes it
- **THEN** the build succeeds, and the class's module holds neither the accessors nor `Help`

#### Scenario: A server value only a kept accessor reads

- **WHEN** a page's accessor so kept reads `options.ApiKey`, and nothing else of the page reads `options`
- **THEN** the page's data does not carry it

#### Scenario: A static member an interface asks for

- **WHEN** an interface declares `[ServerOnly] static abstract string Of();`, or an operator or a conversion so marked, and a class
  that crosses implements it
- **THEN** the class's module holds no such member, and client code that calls it fails the build with EQ2010

#### Scenario: An override of a marked method

- **WHEN** a class declares `[ServerOnly] protected virtual void Of() { }`, and one that crosses overrides it with no mark
- **THEN** the build succeeds, and neither module holds the method, where the override's body crossed

## ADDED Requirements

### Requirement: A server-only mark on a part of a method is refused where it is written

eqc SHALL fail the build with EQ2019 at a `[ServerOnly]` on a local function or a lambda of code that crosses to the browser, once,
and the message SHALL say to move the code into a `[ServerOnly]` method. One inside code that stays on the server SHALL NOT be
refused, nor one in code no module holds: the default an interface writes for a member the type writes itself, and a destructor. No
place C# takes the attribute SHALL be passed over but one: the code it stands on is in no module, or the build fails. The one is a
component's class, where the mark means nothing, since a component always ships.

#### Scenario: A local function

- **WHEN** a class that crosses writes `public string Label() { [ServerOnly] static string Of() => Prices.Read(); return Of(); }`
- **THEN** the build fails with EQ2019 at the mark, where the function's body was in the browser's module

#### Scenario: A lambda

- **WHEN** a component's `Build` holds `var of = [ServerOnly] () => "kept";`
- **THEN** the build fails with EQ2019 at the mark

#### Scenario: One in server code

- **WHEN** a `[ServerOnly]` method or a Server Action holds such a local function
- **THEN** the build succeeds

#### Scenario: One in a default the type writes over

- **WHEN** an interface writes `string N() { [ServerOnly] static string Of() => "kept"; return Of(); }` and a class that crosses writes its own `N`
- **THEN** the build succeeds, and no module holds the function

### Requirement: What a component draws itself with is refused the server-only mark

eqc SHALL fail the build with EQ2019, at the method's name, for the `Build` of a component and the `Render` of an element that is
marked `[ServerOnly]`, or that answers an interface's or a base class's method so marked, and the message SHALL say which member
carries the mark. One mark SHALL be told once, and the heirs of a base component that marks its own SHALL NOT be told again. A
method called `Build` that is not the one the component draws with, an overload, one that hides the base's or an interface's written
explicitly, SHALL stay on the server as any other does, and the component SHALL draw with the `Build` it declares or inherits.

#### Scenario: A marked method that is only called Build

- **WHEN** `Report : Card`, over a `Card` whose `Build` draws it, writes `[ServerOnly] public string Build(int year) => Ledger.Read(year);`
- **THEN** the build succeeds, `Report`'s module holds no `build` of its own, and the browser draws it with `Card`'s

#### Scenario: A marked Build

- **WHEN** a component writes `[ServerOnly] public override VisualNode Build(ComponentContext context) => Text("kept");`
- **THEN** the build fails with EQ2019 at `Build`, where the body was in the component's module

#### Scenario: A Build an interface marks

- **WHEN** an interface declares `[ServerOnly] VisualNode Build(ComponentContext context);` and a component implements it with its own `Build`
- **THEN** the build fails with EQ2019 at the component's `Build`, and the message names the interface's method
