## ADDED Requirements

### Requirement: A file of a project completes from that project

`CSharpProject.File` SHALL answer an `ICodeCompletionProvider` for that file, whose entries come from the file, the project's
other files, its references and its usings. The text SHALL be the one it is asked with, and a file whose `Document` was set since
SHALL be read as it was set.

#### Scenario: A member of the project's own type

- **WHEN** one file declares `class Circle { public double Radius; }` and `circle.` is typed in another, where `circle` is one
- **THEN** the list offers `Radius`

#### Scenario: Another file edited since

- **WHEN** a member is added to `Circle` in its own editor, whose document the app sets, and `circle.` is typed in the other
- **THEN** the list offers the new member

#### Scenario: In a window

- **WHEN** a `CodeEditor` of a Photon window is given a file of a project, `Console.` is typed, then `Wri`, and Enter is pressed
- **THEN** the document holds the name of the first entry that matches, after the dot

### Requirement: What a word or a character asks

A dot, and each character that can start an answer in C#, SHALL open a list. A place where a name is being declared SHALL offer
nothing, and a call or an index opened SHALL offer a list only where it expects a value the list can name. Where a new name may be declared, no character typed SHALL accept an entry.

#### Scenario: A lambda's parameter

- **WHEN** `list.Select(x` is typed
- **THEN** a list shows, and typing a space after it leaves `x` as it was typed

#### Scenario: A call opened

- **WHEN** `(` is typed after a method that takes a `DayOfWeek`, and after one that takes an `int`
- **THEN** the first opens a list on `DayOfWeek`, and the second opens none

#### Scenario: The second letter of a word

- **WHEN** a list is asked for in the middle of a word typed before
- **THEN** it offers what the word can be

### Requirement: An entry says what it is, and writes what it means

An entry SHALL carry the kind of what it names, and once selected its signature and its documentation, where the reference has
any. An entry whose change is more than its name SHALL write that change, as one step, with the caret where the change puts it.
An entry whose change is outside the line SHALL NOT be offered.

#### Scenario: An override

- **WHEN** `override ` is typed in a class, `ToString()` is selected and Enter is pressed
- **THEN** the line holds `public override string ToString()` over the keyword typed, its body is indented as the class is, and
  one undo gives back what was typed

#### Scenario: A type that is not imported

- **WHEN** a word is typed in a file with no `using System.Text.Json;`
- **THEN** no entry offers `JsonSerializer`

### Requirement: A question does the work of what changed

An edit of one line SHALL leave every other file of the project and every reference as they were bound. A question SHALL NOT run
on the thread that asks it, and one cancelled SHALL stop. Making a project SHALL start composing the service, once a process.

#### Scenario: One line edited among many files

- **WHEN** a line of one file of a project of forty is edited and the file is asked again
- **THEN** the trees of the other thirty-nine and the symbols of the references are the same instances

#### Scenario: The next key

- **WHEN** a question is cancelled while it is being answered
- **THEN** it ends as cancelled, and the project answers the next one

### Requirement: The service runs where .NET does

A page's code that names the package SHALL be refused by eqc. A published app SHALL answer as one that runs from its build,
documentation included, with nothing declared by the app: published trimmed, in a single file, or for a machine with no .NET
installed.

#### Scenario: A page

- **WHEN** a component's `Build` makes a `CSharpProject`
- **THEN** eqc fails with EQ2010, naming the type

#### Scenario: An app published trimmed, in one file

- **WHEN** an app that asks a member of `string` is published with trimming and in a single file, and run where no .NET is found
- **THEN** it completes the member with the documentation the reference pack has
