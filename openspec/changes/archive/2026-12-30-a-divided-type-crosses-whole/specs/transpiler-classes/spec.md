## ADDED Requirements

### Requirement: A partial type is one module, written from every declaration of it

eqc SHALL write one module for a type declared `partial`, whatever number of declarations it has and whichever files hold them, with the
members, the attributes, the interfaces and the base class of all of them. What a type starts SHALL run in the order C# runs it: declaration by
declaration, and in each from top to bottom. The names a declaration writes SHALL be read by the usings of its own file, and what they name
SHALL be imported. The build SHALL tell what it refuses at the file and the line of the declaration it is about.

#### Scenario: A page whose Build is in another file

- **WHEN** one file declares `partial class Home : StatefulComponent` with its fields, and another `partial class Home` with its `Build`
- **THEN** the build writes one module `Home`, which extends the component and draws, with nothing said

#### Scenario: A class in two files

- **WHEN** `partial class T { public int A() => 1; }` and `partial class T { public int B() => A() + 2; }` stand in two files, and code
  reads `new T().A() + new T().B()`
- **THEN** it answers 4, as in .NET, where the page threw `a is not a function`

#### Scenario: What a type starts

- **WHEN** three declarations of a class hold field initializers that write to a log, and the second holds its constructor
- **THEN** the log holds them declaration by declaration, and the constructor's body last

#### Scenario: A half that reads a file

- **WHEN** a page reaches a class whose second declaration, in a file of its own, holds a method that calls `File.Exists`, with no mark
- **THEN** the build fails with EQ2112 at that file and that line

#### Scenario: Two overloads of a static class in two files

- **WHEN** two declarations of a static class each hold a method `A`, over an `int` and over a `string`, and a page calls any function of it
- **THEN** the build fails with EQ1007, once, naming both

#### Scenario: A save of one half

- **WHEN** a body changes in one file of a type while the build is served
- **THEN** the module is written again with it
