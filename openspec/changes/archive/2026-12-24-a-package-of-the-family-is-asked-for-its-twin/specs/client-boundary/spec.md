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
