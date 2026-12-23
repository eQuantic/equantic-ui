## ADDED Requirements

### Requirement: Every module of a build is bound in the build's own compilation

A build SHALL write each module from the tree its compilation holds for the file, the app's compilation or the one of the
referenced project the file belongs to, and SHALL make no compilation for a file whose text and path are the ones it
read. The files of the libraries whose sources the SDK hands beside the app's SHALL be bound together in one more
compilation, the app's with those files beside its own. When those files declare every public type of a library's assembly,
each name of the library's SHALL be the one its source declares and never the assembly's, and the SDK SHALL hand the sources
of every public type of a library it hands. A text the build does not hold, an editor's buffer among them, SHALL be bound
against the project in the place of the file it is a text of. A save SHALL compile every file whose module was written from an answer another file's compile
found, when what that answer read has changed.

#### Scenario: A cold build and a save

- **WHEN** an app that reaches types of two projects it references is built, one of its pages is saved, and it is built
  again
- **THEN** neither build makes a compilation beside the project's own, and the second writes the page as saved

#### Scenario: A folder handed by another spelling

- **WHEN** the build is handed the app's folder with a `./` in it and reads the folder itself
- **THEN** each file is compiled with the tree the compilation holds, and no compilation is made

#### Scenario: A library's sources handed beside the app

- **WHEN** the build is handed the app's folder and a library's, and a component of the library calls a class another of
  the library's files keeps internal
- **THEN** the component's module calls that class, and no compilation is made for either file

#### Scenario: A library handed by its sources and by its assembly

- **WHEN** a component of the library calls an extension method another of the library's files declares, and the app
  references the library's assembly
- **THEN** the call is the one the source declares, a static call to the class that declares it

#### Scenario: An editor's buffer

- **WHEN** the design engine compiles a page with a method the saved file does not have
- **THEN** the page is bound with that method, beside the project's other files, and the project's own compilation is as
  it was

#### Scenario: A body two pages were written from

- **WHEN** two pages call a struct's method that writes its value through a method of another file, and that method's body
  stops writing it
- **THEN** both pages are compiled again, and each is written as a cold build writes it
