## ADDED Requirements

### Requirement: A base with no source fails the build

A class, a record or a component the browser's code reaches, whose base is a type of an assembly that ships no source and
that the runtime does not provide, SHALL fail the build with EQ2004 at the class, naming the base and its assembly. Nothing
writes that base, so its members and its methods are in no module. A base of .NET's own SHALL be read as it was.

#### Scenario: A row over a package's component

- **WHEN** an app's component derives from `Vendor.Loading`, a component of a package with no sources
- **THEN** the build fails with EQ2004 at the app's component, naming `Vendor.Loading` and the package's assembly

#### Scenario: A record over a package's record

- **WHEN** a page reads a record of the app's that derives from a record of such a package
- **THEN** the build fails with EQ2004 at the app's record
