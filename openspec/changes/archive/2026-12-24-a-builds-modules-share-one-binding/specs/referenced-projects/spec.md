## ADDED Requirements

### Requirement: Every module of a build is bound in the build's own compilation

A build SHALL write each module from the tree its compilation holds for the file, the app's compilation or the one of the
referenced project the file belongs to, and SHALL make no compilation for a file whose text and path are the ones it
read. A text the build does not hold, an editor's buffer among them, SHALL be bound against the project in the place of
the file it is a text of. A save SHALL compile every file whose module was written from an answer another file's compile
found, when what that answer read has changed.

#### Scenario: A cold build and a save

- **WHEN** an app that reaches types of two projects it references is built, one of its pages is saved, and it is built
  again
- **THEN** neither build makes a compilation beside the project's own, and the second writes the page as saved

#### Scenario: A folder handed by another spelling

- **WHEN** the build is handed the app's folder with a `./` in it and reads the folder itself
- **THEN** each file is compiled with the tree the compilation holds, and no compilation is made

#### Scenario: An editor's buffer

- **WHEN** the design engine compiles a page with a method the saved file does not have
- **THEN** the page is bound with that method, beside the project's other files, and the project's own compilation is as
  it was

#### Scenario: A body two pages were written from

- **WHEN** two pages call a struct's method that writes its value through a method of another file, and that method's body
  stops writing it
- **THEN** both pages are compiled again, and each is written as a cold build writes it

### Requirement: An app's build compiles nothing the runtime provides

A build of an app SHALL compile the app's own files, the types its pages reach of the projects it references, and those
of a package that carries its sources, and SHALL compile no file of a library whose types the runtime provides: the
components, the charts and the spreadsheets. It SHALL read their types from their assemblies, and their packages SHALL
ship no source of theirs. A component of the app's own that has the simple name of one of theirs SHALL be the app's,
imported from its own module.

#### Scenario: An app of five files

- **WHEN** `samples/SharedLibrary`, whose pages compose components of the library, is built
- **THEN** eqc compiles the app's five files and the types its pages reach of the projects it references, and none of the
  129 files of the three libraries

#### Scenario: A component of the app's named like one of the library's

- **WHEN** the app declares its own `Badge`, and a page places it
- **THEN** the page's module imports `Badge` from the app's own, and not from the runtime

#### Scenario: A type of .NET's named like a component of the library

- **WHEN** a class of the app names `List<T>`, and the library has a component `List`
- **THEN** the class's module imports nothing of the library for it

## RENAMED Requirements

- FROM: `### Requirement: The SDK's shared libraries bind the same in any app`
- TO: `### Requirement: The icon packs bind the same in any app`

## MODIFIED Requirements

### Requirement: The icon packs bind the same in any app

Every source the SDK puts in an app's compilation beside the app's own, which is each icon pack's catalog, SHALL bind
with the usings its own file states, never with the app's. An app SHALL build whether its implicit usings are on or off,
and no build SHALL report an error in a pack's code that the pack's own build does not. Each pack's project SHALL turn
implicit usings off, so its own build fails on a file that names a type of the implicit set without its using.

#### Scenario: An app with implicit usings off

- **WHEN** a web app with `ImplicitUsings` off references an icon pack and is built through the SDK
- **THEN** it builds, and eqc reports nothing in the pack's catalog

#### Scenario: A library file that forgets a using

- **WHEN** a file of an icon pack names `List<>` or `Math` without its using
- **THEN** that pack's own build fails, and so does the test that compiles every such source with no global using
