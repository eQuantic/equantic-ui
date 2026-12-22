## ADDED Requirements

### Requirement: The contract's public surface is C# 14's

The SDK's own projects SHALL be built with C# 15 on .NET 10, the compiler coming from restore, while no type an app
can see in a contract assembly, public or protected inside a type it sees, SHALL be a union or a closed type, so that
an app built by a .NET 10 SDK's C# 14 meets nothing new. The types C# 15 asks of the runtime SHALL be compiled into
the projects that use them, internal, and no public type SHALL be added for them. The guard SHALL read the built
contract assemblies through the compiler that knows both shapes, every one of them, known by the surface class each
assembly says, and SHALL fail naming each type it finds and each contract project whose assembly it could not read.

#### Scenario: A public union in a contract assembly

- **WHEN** a contract assembly declares `public union Pet(Cat, Dog);`
- **THEN** the guard fails, naming `Pet` and that it is a union

#### Scenario: The same shapes kept inside

- **WHEN** an assembly declares an internal union, an internal closed record and a private union inside a public class
- **THEN** the guard names none of them, and names a protected union inside that class

#### Scenario: A contract assembly the guard cannot read

- **WHEN** the assembly of a project of `src/` that declares a public API is not in its `bin/`
- **THEN** the guard fails, naming it, rather than passing over it

#### Scenario: The SDK's tree

- **WHEN** the solution is built on the .NET 10 SDK of `global.json` after a clean restore
- **THEN** it builds with no warning, its server holds an internal union and an internal closed hierarchy, and every
  contract assembly the guard reads shows neither
