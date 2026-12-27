## ADDED Requirements

### Requirement: A class is evaluated after the one it extends

A page SHALL load whichever of the build's modules it names first. Where modules import each other and one of them holds the base
of a class another one holds, the build SHALL write them so that every import of any of them evaluates each class after the one
it extends, and SHALL have one definition of each class however many pages reach it. A module that stands in no such cycle SHALL
be written as if there were none. An import that only an annotation names SHALL close no cycle.

#### Scenario: A page names a base whose code makes a class derived from it

- **WHEN** a page reads `Shape.Made`, and a method of `Shape` answers `new Circle(4)`, `Circle` being a class over `Shape`
- **THEN** the page loads and reads what .NET reads

#### Scenario: A base that makes two classes derived from it

- **WHEN** a method of a base makes two classes derived from it, and a page names the base or either of them first
- **THEN** the page loads

#### Scenario: Two pages that meet the classes in different orders

- **WHEN** one page names the base, another makes the derived class, and a visit goes from either to the other
- **THEN** what one page makes is an instance of the class the other page knows

#### Scenario: Two classes that name each other

- **WHEN** two classes make each other and neither extends the other
- **THEN** each one's module is written as it was

#### Scenario: A base that names the derived class as a type

- **WHEN** a base declares a property of the derived class's type and makes none
- **THEN** a page that names the base does not download the derived class

#### Scenario: A class of a referenced project

- **WHEN** the base and the class derived from it are declared in a project the app references
- **THEN** their modules are written the same way

#### Scenario: A debugger in a class of the group

- **WHEN** a developer opens a page of a Debug build whose classes were written together
- **THEN** the page's maps lead to the C# file each class was written in
