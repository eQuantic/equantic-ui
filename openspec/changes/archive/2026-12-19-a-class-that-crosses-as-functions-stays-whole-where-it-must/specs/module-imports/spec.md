## ADDED Requirements

### Requirement: A class that crosses as functions writes each module to a file of its own

The build SHALL keep a static class whole, one module of its own, when two of the modules it would write as functions
differ only in case, and SHALL refuse a runtime type compared with a class that crosses as functions with EQ2004, naming
the class.

#### Scenario: A nested type and a method that differ in case

- **WHEN** a static class declares a nested type `Net` and a method `net`
- **THEN** it is one class, and no two modules the build writes share a name on a disk that ignores case

#### Scenario: A type compared with such a class

- **WHEN** a page evaluates `x.GetType() == typeof(Prices)` and `Prices` crosses as functions
- **THEN** the build fails with EQ2004, naming `Demo.Prices`, and no module of `Prices` is imported
