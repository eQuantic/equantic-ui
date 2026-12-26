# code-csharp Specification

## Purpose
What `eQuantic.UI.Code.CSharp` answers a code editor with: C# completed from the project a file is in, by Roslyn, in the process
of the app. It says what a project is, what a question costs, what an entry writes, and where the service runs.

## Requirements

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
nothing, and an argument begun, by a parenthesis, a bracket or the space after one or after a comma, SHALL offer a list only
where it expects a value the list can name. Where a new name may be declared, no character typed SHALL accept an entry. A tuple's
type SHALL NOT be offered after `new`, where C# takes none, and a space after `new` SHALL open no list where a tuple is expected.
A bracket and a brace SHALL NOT accept the type expected after `new`, since an array and an anonymous object have a type of their
own.

#### Scenario: A lambda's parameter

- **WHEN** `list.Select(x` is typed
- **THEN** a list shows, and typing a space after it leaves `x` as it was typed

#### Scenario: A call opened

- **WHEN** `(` is typed after a method that takes a `DayOfWeek`, and after one that takes an `int`
- **THEN** the first opens a list on `DayOfWeek`, and the second opens none

#### Scenario: The next argument on its own line

- **WHEN** `M(a, ` is typed for a method whose second parameter is an `int`, and Enter is pressed
- **THEN** the line ends after the comma

#### Scenario: A tuple made where one is expected

- **WHEN** `return new (1, "a");` is typed in a method that returns `(int, string)`
- **THEN** the line reads as it was typed

#### Scenario: An array made where an object is expected

- **WHEN** `M(new [] { 1, 2 });` is typed for a method that takes an `object`
- **THEN** the line reads as it was typed, and the array is one of `int`

#### Scenario: An anonymous object for one of several overloads

- **WHEN** `numbers.Aggregate(new { Sum = 0 }, ` is typed, whose first overload takes a function
- **THEN** the line reads as it was typed

#### Scenario: The second letter of a word

- **WHEN** a list is asked for in the middle of a word typed before
- **THEN** it offers what the word can be

### Requirement: An entry says what it is, and writes what it means

An entry SHALL carry the kind of what it names, and once selected its signature and its documentation, where the reference has
any. An entry whose change is more than its name SHALL write that change, as one step, with the caret where the change puts it.
A member written whole SHALL be indented as its file is, with tabs or with spaces, and SHALL be written without the `using` its
types need. Any other entry whose change is outside the line SHALL NOT be offered, and `await` in a method that is not `async`
SHALL be offered as the keyword alone, and not at all after a dot. An entry inside a string, of a regular expression or of a
date's format, SHALL write what the string must hold, its escapes included, and be found by it. An entry Roslyn suggests and no
more SHALL be taken by no character, and neither SHALL one whose name begins with a type that is not imported, unless the place
expects it. The lines an entry writes SHALL end as the editor's do, on every system.

#### Scenario: An override

- **WHEN** `override ` is typed in a class, `ToString()` is selected and Enter is pressed
- **THEN** the line holds `public override string ToString()` over the keyword typed, its body is indented as the class is, and
  one undo gives back what was typed

#### Scenario: An override accepted at once

- **WHEN** Enter is pressed on `ToString()` before what it writes is known
- **THEN** the whole method is written when it is

#### Scenario: An override in a file indented with tabs

- **WHEN** `override ToString()` is accepted under one tab
- **THEN** the method's braces go under one tab and its body under two

#### Scenario: An `await` after a call

- **WHEN** `await` is accepted after `client.GetAsync("").`, and where the call starts on the line above
- **THEN** the first writes `await client.GetAsync("")`, and the second offers no `await`

#### Scenario: An `await` in a method written on one line

- **WHEN** `await` is accepted in `void M() { aw }`
- **THEN** the keyword is written, and the method stays as it was

#### Scenario: A conversion after a chain

- **WHEN** `(byte)` is accepted after `a.Length.`, and where the chain starts on a line above
- **THEN** the first writes `((byte)a.Length)`, and the second offers no conversion

#### Scenario: An escape of a regular expression

- **WHEN** a list is asked for after the backslashes of `new Regex("\\")`, and `\A` is accepted
- **THEN** the string holds `\\A`, which C# reads as the escape

#### Scenario: A date's format

- **WHEN** `DateTime.Now.ToString("` opens the list of formats on `G`, and `%d` is typed
- **THEN** the string holds `%d` alone

#### Scenario: A type that is not imported

- **WHEN** a word is typed in a file with no `using System.Text.Json;`
- **THEN** no entry offers `JsonSerializer`

#### Scenario: A type that is not imported, typed whole

- **WHEN** `Socket ` is typed in a file with no `using System.Net.Sockets;`, whose list has `SocketsHttpHandler`
- **THEN** the line reads `Socket `

#### Scenario: An operator in a documentation comment

- **WHEN** a list is asked for inside `cref=""` in a file whose type declares `operator +`
- **THEN** it offers the operator by its signature, beside the types

### Requirement: The code is read as a build reads it

A project SHALL define the symbols the .NET SDK defines for the framework it references, besides those its settings name.

#### Scenario: Code for a version and later

- **WHEN** a member is asked for inside `#if NET8_0_OR_GREATER` in a project that references .NET 10
- **THEN** the list offers it

### Requirement: A question does the work of what changed

An edit of one line SHALL leave every other file of the project and every reference as they were bound. A question SHALL NOT run
on the thread that asks it, and one cancelled SHALL stop. Making a project SHALL start composing the service, once a process.

#### Scenario: One line edited among many files

- **WHEN** a line of one file of a project of forty is edited and the file is asked again
- **THEN** the trees of the other thirty-nine and the symbols of the references are the same instances

#### Scenario: The next key

- **WHEN** a question is cancelled while it is being answered
- **THEN** it ends as cancelled, and the project answers the next one

#### Scenario: A key typed while the project is read

- **WHEN** a file's text is set while a question about it is being read
- **THEN** the next question is answered over the new text

### Requirement: The service runs where .NET does

A page's code that names the package SHALL be refused by eqc. A published app SHALL answer as one that runs from its build,
documentation included, with nothing declared by the app: published trimmed, in a single file, or for a machine with no .NET
installed. An app that carries its .NET SHALL answer the same from its build, and SHALL NOT offer the assemblies that are its own.
A phone's app SHALL NOT receive the reference assemblies: its SDK would pack them as its own.

#### Scenario: A phone's app

- **WHEN** a project that references the package is published for Android
- **THEN** its list of files has none of the reference pack's

#### Scenario: A page

- **WHEN** a component's `Build` makes a `CSharpProject`
- **THEN** eqc fails with EQ2010, naming the type

#### Scenario: An app published trimmed, in one file

- **WHEN** an app that asks a member of `string` is published with trimming and in a single file, and run where no .NET is found
- **THEN** it completes the member with the documentation the reference pack has

#### Scenario: An app that carries its .NET, from its build

- **WHEN** an app with `SelfContained` is built, and run from its output where no .NET is found
- **THEN** it completes the member with that documentation, and no assembly of the app is a reference of the project
