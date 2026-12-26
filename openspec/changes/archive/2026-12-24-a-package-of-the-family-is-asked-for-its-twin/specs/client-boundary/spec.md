## ADDED Requirements

### Requirement: A host-only type of the SDK is refused where client code names it

A type of an assembly of the SDK's marked `[ServerOnly]`, which the runtime has no twin of, and a type declared inside
one, SHALL fail the build with EQ2010 at the site where client code names it: a static read, a call, a construction, and a
type test of any form or an `as` that narrows to it. A member such a type declares and a type that crosses inherits SHALL be
read off a value of the one that crosses, and a test for a type the runtime has SHALL be that type's, whatever its base is.
A member of a type that crosses, marked `[ServerOnly]` itself or, for a property, on its accessors, SHALL be refused the
same way.

#### Scenario: A test for a base the runtime has no class of

- **WHEN** a page writes `node is FlexNode`, `node as SingleChildNode` or a switch arm over either
- **THEN** the build fails with EQ2010 naming it, where the page built and stopped in the browser at a class nothing
  defines, and `node is Row` builds

#### Scenario: What only a host uses

- **WHEN** a page constructs `new OpenUrlPolicy()`, tests `o is SystemSettings` or calls `SvgDocument.Parse(text)`
- **THEN** the build fails with EQ2010 naming the type

#### Scenario: A type inside a host-only one

- **WHEN** a page constructs `new ComponentBoundary.Expansion()`
- **THEN** the build fails with EQ2010 naming it

#### Scenario: What a host-only base declares

- **WHEN** a page reads `pressable.Child`, which `SingleChildNode` declares
- **THEN** the build succeeds, and the browser reads the child

#### Scenario: What arms a component's services

- **WHEN** a page calls `CapabilityScope.Require<IClock>("Page")` or `CapabilityScope.With<IClock>(clock)`, or reads
  `CapabilityScope.Current`
- **THEN** the build fails with EQ2010 naming the member, and `CapabilityScope.Resolve<IClock>()` builds and asks the
  browser's registry

#### Scenario: A component with a service, composed by its factory

- **WHEN** a screen writes `Ticker("r")` for `class Ticker(IClock clock, string text)`, or for one that takes `IClock?`
- **THEN** the build succeeds, and the twin is given the text alone, the scope's call in the factory asked for no translation

#### Scenario: The zero of one

- **WHEN** a page writes `default(VectorSegment)` or `new VectorSegment[2]`
- **THEN** the build fails with EQ2010 naming the type, where each was written `undefined`

### Requirement: A method only the server calls stays on the server by its contract

A method that implements an interface's method marked `[ServerOnly]`, implicitly or explicitly, for the type that declares
it or for one of the same project that inherits it, or as an interface's default, or overrides one that does, SHALL stay
out of the twin as if it were marked itself, in a component and in any class that crosses, and client code that names it
SHALL fail the build with EQ2010. One marked `[ServerAction]` SHALL be the action it says it is. `IHandleMetadata.ConfigureMetadata`, `IRequireAssets.ConfigureAssets`,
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

#### Scenario: A method of the page's that takes the builder

- **WHEN** a page declares `static void Share(SeoBuilder seo) => seo.Title("a");`
- **THEN** the build fails with EQ2010, and succeeds once the method is `[ServerOnly]`
