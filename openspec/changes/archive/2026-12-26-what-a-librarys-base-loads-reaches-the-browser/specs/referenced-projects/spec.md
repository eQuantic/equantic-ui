## ADDED Requirements

### Requirement: A base with no source fails the build

A component or a record whose base is a type of an assembly that ships no source and that the runtime does not provide SHALL
fail the build with EQ2004 where it is declared, naming the base and its assembly. Any other class that derives from such a
type, itself or through a base of its own, SHALL fail the build with EQ2004 where code that crosses names it or where the
browser would build it for a page, and one that only the server's code uses SHALL build. A position the JavaScript holds no
trace of, a Server Action's parameter, a type argument or a cast, SHALL NOT count as naming it, and neither SHALL the body of
such a class itself, whose module nothing loads. Nothing writes that base, so its
members and its methods are in no module. An exception's base SHALL be the runtime's own, and a base of .NET's own SHALL be
read as it was.

#### Scenario: A row over a package's component

- **WHEN** an app's component derives from `Vendor.Loading`, a component of a package with no sources
- **THEN** the build fails with EQ2004 at the app's component, naming `Vendor.Loading` and the package's assembly

#### Scenario: A record over a package's record

- **WHEN** a page reads a record of the app's that derives from a record of such a package
- **THEN** the build fails with EQ2004 at the app's record

#### Scenario: A class only the server uses

- **WHEN** a service of the app's derives from a class of such a package and is read in a Server Action alone
- **THEN** the build says nothing of it

#### Scenario: A class the browser's code constructs

- **WHEN** a component's `Build` constructs a class of the app's that derives from a class of such a package
- **THEN** the build fails with EQ2004 at that construction, naming the class, the base and the package's assembly

#### Scenario: A class the browser's code only annotates with

- **WHEN** a page's Server Action takes such a class as a parameter, or a field of the page is a `Dictionary` of it
- **THEN** the build says nothing of it, and no module the page loads imports it
