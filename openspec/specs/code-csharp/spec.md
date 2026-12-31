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
any. An entry whose change is more than its name SHALL write that change whole, as one step, with the caret where the change puts it:
what stands at the caret is the entry's text, and the rest is written away from it, once, whatever the carets, on the caret's own line
too when what stands at the caret takes the place of the word alone. A member written whole SHALL be indented as its
file is, with tabs or with spaces, and the `using`s its types need SHALL be written with it. Roslyn's own snippets SHALL NOT be
offered.

An entry whose change does not reach the caret SHALL NOT be offered, and one found to be so once it is resolved SHALL raise the
session's failure and write nothing.

What an entry writes SHALL be worked out where its own list was asked, whatever was asked since, in its file, in another or by another
person's editor.

A type or an extension method of a namespace the file does not import SHALL be offered with its namespace beside it, after the
entries the file can see that match the word as well, and accepting it SHALL write its `using` where the file keeps them. No character
typed SHALL take it, nor another entry that its name begins, unless the place expects that one. Its namespace SHALL stay beside it once
it is resolved.

An entry inside a string, of a regular expression or of a date's format, SHALL write what the string must hold, its escapes
included, and be found by it. An entry Roslyn suggests and no more SHALL be taken by no character. The lines an entry writes SHALL
end as the editor's do, on every system.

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
- **THEN** the first writes `await client.GetAsync("")`, and the second writes `await ` where the call starts, the dot and the word gone
  from the line below

#### Scenario: An `await` in a method written on one line

- **WHEN** `await` is accepted in `void M() { aw }`
- **THEN** the line reads `async Task M() { await }`, and one undo gives back what was typed

#### Scenario: An `await` in two methods at once

- **WHEN** it is accepted with a caret in each of two methods, each written on one line
- **THEN** both read `await` where the caret is, the first is `async`, and the second is as it was but for the word

#### Scenario: A type typed whole before a list holds it

- **WHEN** `XmlWriter.` is typed, `System.Xml` not imported, with a list that holds `XmlWriterTraceListener` and was cut before `XmlWriter`
- **THEN** the line reads as it was typed

#### Scenario: A conversion after a chain

- **WHEN** `(byte)` is accepted after `a.Length.`, and where the chain starts on a line above
- **THEN** the first writes `((byte)a.Length)`, and the second opens the conversion where the chain starts and closes it at the dot

#### Scenario: An escape of a regular expression

- **WHEN** a list is asked for after the backslashes of `new Regex("\\")`, and `\A` is accepted
- **THEN** the string holds `\\A`, which C# reads as the escape

#### Scenario: A date's format

- **WHEN** `DateTime.Now.ToString("` opens the list of formats on `G`, and `%d` is typed
- **THEN** the string holds `%d` alone

#### Scenario: A type that is not imported

- **WHEN** `JsonSer` is typed in a file with no `using System.Text.Json;` and `JsonSerializer` is accepted with Enter
- **THEN** the word reads `JsonSerializer`, the `using` stands among the file's in its order, and one undo takes both back

#### Scenario: Two people's editors on one server

- **WHEN** one editor lists `JsonSerializer`, another lists it further down a longer file, and the first accepts it
- **THEN** the name and its `using` are written in the first one's file where it was typed, and both go on being offered it

#### Scenario: A type that is not imported, typed whole

- **WHEN** `Socket ` is typed in a file with no `using System.Net.Sockets;`, whose list has `SocketsHttpHandler`
- **THEN** the line reads `Socket `

#### Scenario: Roslyn has no change for an entry

- **WHEN** the change of the entry accepted stands nowhere near the caret
- **THEN** the session raises the failure, naming the entry, and the text is as it was

#### Scenario: An operator in a documentation comment

- **WHEN** a list is asked for inside `cref=""` in a file whose type declares `operator +`
- **THEN** it offers the operator by its signature, beside the types

#### Scenario: A member of an interface that is not imported

- **WHEN** a list is asked for after `numbers.` in a file with no `using System.Linq;`
- **THEN** it offers `Select` with `System.Linq` beside it, after the array's own members

#### Scenario: An override that names types not imported

- **WHEN** `override SendAsync` is accepted in a file that imports no `System.Net.Http`
- **THEN** the method is written with the short names, and the usings they need are written with it

#### Scenario: A name of the file and one that is not imported

- **WHEN** `Reg` is typed in a file that declares `Registry` and does not import `Regex`
- **THEN** `Registry` is listed first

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

### Requirement: A name says what it is

A file of a project SHALL answer a hover with the signature of what is named there, as the call binds it, and its documentation.
A caret right after a name SHALL be on it. A comment, a word of the language and a name that binds to nothing SHALL answer none.

#### Scenario: An overload

- **WHEN** the pointer rests on `Grow` in `c.Grow("twice")`, and `Grow` takes an `int` or a `string`
- **THEN** the card says the one that takes a `string`, with its documentation

### Requirement: A call says its signatures

Inside a list of arguments, of an index, of an attribute or of type arguments, a file SHALL answer the signatures that can be
called there, those the code can reach and no other, with the parameter of the argument at the caret in each. An index that an
initializer sets SHALL be one of what is being made. The one that applies SHALL be the one the call binds to, and, while it is not
whole, the first whose parameters take what is written. Where the innermost list can call nothing, the signatures SHALL be those
of the list around it. A list SHALL be one from its opening character on, whatever C# reads there until it is whole: the empty
brackets an editor closes where a statement starts, and type arguments with no `>` yet. Each signature SHALL say its documentation,
with what it inherits where it says so, and a member with none the one of what it overrides or implements.

#### Scenario: The second argument

- **WHEN** `c.Grow("a", ` is typed, and `Grow` takes nothing, an `int`, or a `string` and a `bool`
- **THEN** the panel shows the third, with its `bool` marked

#### Scenario: An argument by its name

- **WHEN** the caret is on `true` in `c.Grow(twice: true, by: "")`
- **THEN** the parameter marked is `twice`, wherever it stands in the signature

#### Scenario: An index inside a call

- **WHEN** the caret is on the index of an array in `c.Grow(names[0], `
- **THEN** the panel stays on `Grow`, since an array's index has no signature

#### Scenario: An index in an initializer

- **WHEN** `new Dictionary<string, int> { [` is typed
- **THEN** the panel shows the dictionary's index, with its `key` marked

#### Scenario: An index that starts a statement

- **WHEN** `d[` is typed on a line of its own, `d` is a `Dictionary<string, int>`, and the editor closes the bracket
- **THEN** the panel shows the dictionary's index, with its `key` marked

#### Scenario: Type arguments being typed

- **WHEN** `N<int, ` is typed, and `N` takes two type arguments
- **THEN** the panel shows `N<T, U>`, with its `U` marked

#### Scenario: A comparison

- **WHEN** `list.Count < ` is typed
- **THEN** no panel shows for the `Count<TSource>` of LINQ

#### Scenario: A summary that inherits a part

- **WHEN** a method's comment is `<summary>First. <inheritdoc cref="O" path="/summary"/></summary>`
- **THEN** the panel says `First.` and the words of the summary of `O`

#### Scenario: A method with no comment of its own

- **WHEN** `b.N(` is typed, and `N` has no comment and implements one of an interface that has
- **THEN** the panel says the words of the interface's

#### Scenario: A static method

- **WHEN** a static method calls `N(`, and its class has an instance `N` and a static one
- **THEN** the panel shows the static one alone

#### Scenario: The statements of a lambda

- **WHEN** the caret is on a statement of a lambda given to `Task.Run`
- **THEN** no panel shows for `Task.Run`

### Requirement: A name leads to where it is written

A file SHALL answer every place of the project a name is defined at, each part of a partial type or member among them; the
definition of its type, through an array, a task or a collection of the framework; and what implements or overrides it. References
SHALL be those of the whole project, its declarations among them. A caret right after a name SHALL be on it, whatever stands after
it, and a name alone in a tuple or an anonymous object SHALL lead to what it reads. A place in an assembly, or in what the project
writes itself, SHALL NOT be answered.

#### Scenario: A partial type

- **WHEN** the definition of `Circle` is asked for, and two files declare a part of it
- **THEN** both parts are answered, each with the name of its file

#### Scenario: A caret between a name and an operator

- **WHEN** the definition is asked for with the caret after `i` in `i++`
- **THEN** it is where `i` is declared

#### Scenario: A swap

- **WHEN** the definition of the first `a` in `(a, b) = (b, a)` is asked for
- **THEN** it is where `a` is declared, and not the tuple's element

#### Scenario: A name in two scopes

- **WHEN** the references of a local `a` are asked for, and another block of the method declares its own `a`
- **THEN** the other's are not among them

### Requirement: The symbols and the folds are the syntax's

A file SHALL answer what it declares as a tree, each with its kind, its type and its parameters, and what of it folds, from its
syntax alone, so a file that does not compile has both. A body SHALL fold onto the line that names it, and take the line of its
closing brace when nothing goes on after it there and no other body folds onto that line.

#### Scenario: A brace on its own line

- **WHEN** a method's brace opens on the line under its name, and the method is folded
- **THEN** one line is left, the one with its name

#### Scenario: A condition of several lines

- **WHEN** an `if` tests a lambda whose brace closes on a line of its own, and its body opens on the next
- **THEN** the lambda folds onto the line that opens it, and the body onto the one that ends the condition

#### Scenario: An else

- **WHEN** the body before `} else {` is folded
- **THEN** the line with `} else {` stays

### Requirement: A project is forked for each who edits

`CSharpProject.Fork()` SHALL answer a project with the settings, the references and the files of the one it is asked of, as they
stand at that moment. What is typed, added or removed in either afterwards SHALL NOT be in the other. The references SHALL be shared
and never read again.

#### Scenario: Two people in one file
- **WHEN** a project with `Shapes.cs` is forked twice, `class Circle` is typed in `Program.cs` of the first, and `Program.cs` of the
  second is asked for the names at a word that starts with `C`
- **THEN** `Circle` is not among them, and a type of `Shapes.cs` is

#### Scenario: What a fork costs
- **WHEN** ten forks of a project each answer one question
- **THEN** the references of the project were read once
