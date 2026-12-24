## ADDED Requirements

### Requirement: A host-only type of the SDK is refused where client code names it

A type of an assembly of the SDK's marked `[ServerOnly]`, which the runtime has no twin of, and a type declared inside
one, SHALL fail the build with EQ2010 at the site where client code names it: a static read, a call, a construction, a
type test of any form and an `as`. A member such a type declares and a type that crosses inherits SHALL be read off a
value of the one that crosses, and a test for a type the runtime has SHALL be that type's, whatever its base is.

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

#### Scenario: The zero of one

- **WHEN** a page writes `default(VectorSegment)` or `new VectorSegment[2]`
- **THEN** the build fails with EQ2010 naming the type, where each was written `undefined`

### Requirement: A method only the server calls stays on the server by its contract

A method that implements an interface's method marked `[ServerOnly]`, implicitly or explicitly, or overrides one that does,
SHALL stay out of the twin as if it were marked itself, in a component and in any class that crosses, and client code that
names it SHALL fail the build with EQ2010. `IHandleMetadata.ConfigureMetadata`, `IRequireAssets.ConfigureAssets`,
`IComponentAssetProvider.ConfigureAssets` and `IServerPrefetch.PrefetchAsync` SHALL be marked so, and `SeoBuilder` and
`AssetBuilder` SHALL be host-only types.

#### Scenario: A page that states its metadata

- **WHEN** a page implements `IHandleMetadata` with `public void ConfigureMetadata(SeoBuilder seo) => seo.Title("a");`, with
  a block or an expression, and carries no mark
- **THEN** the build succeeds, the server writes the title, and the page's module holds no `configureMetadata`

#### Scenario: A method of the page's that takes the builder

- **WHEN** a page declares `static void Share(SeoBuilder seo) => seo.Title("a");`
- **THEN** the build fails with EQ2010, and succeeds once the method is `[ServerOnly]`
