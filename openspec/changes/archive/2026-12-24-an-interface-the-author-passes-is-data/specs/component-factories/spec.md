# component-factories delta

## ADDED Requirements

### Requirement: An interface that says it is a value is the caller's to pass

A component's constructor parameter whose type is an interface marked `[NotAService]` SHALL be a value its caller
passes: the generated factory SHALL offer it in its place, the component's twin SHALL take it in its constructor, and
every site that builds the component, a class derived from it included, SHALL hand it over. Any other interface outside
`System` SHALL stay a service the container fills, one that extends a marked interface included. The container is the
caller of a page the browser's router builds, whether an attribute or `MapPage<T>` routes it: it SHALL hand the page
what the app registers for each marked interface its constructor takes, as .NET's container does, and a required one
nobody registers SHALL fail the build with EQ2116. Every public interface of a contract assembly SHALL carry the mark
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

#### Scenario: A page another component draws

- **WHEN** a component draws that page as `new Marked(new Dots())`
- **THEN** the page has the `Dots`, on the server and in the browser
