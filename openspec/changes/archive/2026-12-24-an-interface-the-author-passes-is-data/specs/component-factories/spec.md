# component-factories delta

## ADDED Requirements

### Requirement: An interface that says it is a value is the caller's to pass

A component's constructor parameter whose type is an interface marked `[NotAService]` SHALL be a value its caller
passes: the generated factory SHALL offer it in its place, the component's twin SHALL take it in its constructor, and
every site that builds the component, a class derived from it included, SHALL hand it over. Any other interface outside
`System` SHALL stay a service the container fills, one that extends a marked interface included. The container is the
caller of a page the browser's router builds, whether an attribute, its own or one it inherits, or `MapPage<T>` routes it,
named in the app's sources or reached from them through a type parameter, of a method or of a type, a base list, an
interface, an override and the name of a method included: it SHALL hand the page the class the app registers for each
marked interface its constructor takes, the app's own or one of the SDK's with a twin, as .NET's container does, and a
required one nobody registers SHALL fail the build with EQ2116. A page written as DOM SHALL be handed the services its
browser code reads too, a guard of its constructor included, and one only server code reads SHALL stay on the server.
Where neither the app nor the SDK declares the service, such a page SHALL be built without it. Every public interface of a contract assembly SHALL carry the mark
unless a host registers it or an app does.

#### Scenario: A rule of the vocabulary's

- **WHEN** a component declares `Field(ITextInputFormatter? rule = null)` and a screen writes `new Field(new Upper())`
- **THEN** the browser's field reads `Upper`, as .NET's does, and the factory is `Field(ITextInputFormatter? rule = null)`

#### Scenario: An interface of the app's, beside a service

- **WHEN** `[NotAService] interface IMark` is declared and a component takes `(string label, IClock? clock, IMark mark)`
- **THEN** the twin takes `label` and `mark`, and resolves the clock

#### Scenario: A page the router builds

- **WHEN** a page takes `IMark mark` in its constructor, and `Program.cs` registers `AddSingleton<IMark, Stars>()`
- **THEN** the browser's router builds it with a `Stars`, whether `[Page]` or `MapPage<T>` routes it

#### Scenario: A class of the SDK

- **WHEN** a page takes `ICodeLanguage? language = null`, and `Program.cs` registers `AddSingleton<ICodeLanguage, JsonLanguage>()`
- **THEN** the browser's page has the `JsonLanguage`, as .NET's does

#### Scenario: A page routed through a method of the app's

- **WHEN** `Program.cs` calls `Section<Marked>("/m")`, whose body is `app.MapPage<TPage>(route)`
- **THEN** the browser's router builds `Marked` as one `MapPage<Marked>` routes

#### Scenario: A page routed through a type of the app's

- **WHEN** `class Area<TPage>` maps `app.MapPage<TPage>(route)`, and a class says `: Area<Marked>`
- **THEN** the browser's router builds `Marked` as one `MapPage<Marked>` routes

#### Scenario: The default theme, registered

- **WHEN** a page takes `IAppTheme theme`, and `Program.cs` registers `AddSingleton<IAppTheme, PhotonTheme>()`
- **THEN** the browser's page has a `PhotonTheme`, as .NET's does

#### Scenario: A service a DOM page's prefetch alone reads

- **WHEN** `class Blog(IPosts posts) : HtmlElement, IServerPrefetch` reads `posts` in its `[ServerOnly]` prefetch alone, and
  the class registered for `IPosts` reads a file
- **THEN** the app builds, and the browser's page asks for no `IPosts`

#### Scenario: A service a DOM page's constructor guards

- **WHEN** that page's constructor writes `_posts = posts ?? throw new ArgumentNullException(nameof(posts))`
- **THEN** the browser's page asks for the `IPosts`, and one whose class only the server can run fails the build

#### Scenario: A page another component draws

- **WHEN** a component draws that page as `new Marked(new Dots())`
- **THEN** the page has the `Dots`, on the server and in the browser
