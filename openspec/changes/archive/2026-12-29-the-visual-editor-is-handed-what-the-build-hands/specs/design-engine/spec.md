# design-engine Delta

## ADDED Requirements

### Requirement: The engine compiles an app with what its build hands the compiler

`initialize` SHALL compile the app with the C# a build of it hands eqc beside the app's own: the source of each icon pack, and
that of each project and each source library the app references, a compilation of its own. It SHALL take them from the response
file the build wrote beside the reference list, read as eqc reads it. A native app's build writes none: there the engine SHALL
take the packages of the reference list that carry their source, by the markers the build finds them by, and the project an
icon pack's assembly was built in. A project the app references no more SHALL NOT be read, and the app SHALL have the name its
project gives its assembly.

A list that is gone, or holds another shape, SHALL leave the app open without what that list names. A type whose source the
engine did not find SHALL be refused where the page names it, with the build's own message, which names it. A host's
roots SHALL hold for each path those lists carry, a package's file being read as its assembly is, and a path SHALL be asked about
before the disk is asked for it.

A file of a project the app references SHALL be read as its author sees it, like one of the app's: its unsaved buffer, or what
was saved last, in each project that compiles it. A file made, renamed or deleted in the folder of the app or of such a project,
by the editor or by another program, SHALL be read so at the next question. What a build writes, and what is in another project's
folder, SHALL be of neither. A buffer of a file that is of neither SHALL change nothing.

What a source generator of a library writes is in no file, and its assembly holds it: a page or a file of the library that names
it SHALL be told nothing of that name, and SHALL be told what it does wrong with it as C# says it. A member or a type a library
has lost since the app was opened SHALL be refused where it is named, on the server's side of a page too, and so SHALL a member lost
before it of a type written whole. A type, or a member of a partial one, lost before the app was opened reads as a generator's until the
library is built.

A native frame of a file of the app SHALL be drawn from the assemblies the app references, and one of a library's file from the
library's sources, with its assembly for what a generator writes. The lists of a build SHALL be read when the app is opened: what
a later build writes there is read when it is opened again.

#### Scenario: A screen with an icon of a pack

- **WHEN** a page of an app, web or native, holds `new Icon(AcmeIcons.Anchor)`, where the pack comes from a package
- **THEN** `compile` answers a script that holds the glyph, `diagnose` answers nothing, and the native frame is drawn with the icon
  on its map

#### Scenario: A page that uses a class library beside the app

- **WHEN** a page of a web app writes `new Common.Greeting()`, a type of a project the app references
- **THEN** the script holds the class

#### Scenario: A library's file that is being typed in

- **WHEN** the text `Greeting` answers is changed in its file, open and not saved
- **THEN** the script holds the new text, and the saved one again once the file is closed without saving

#### Scenario: A library's file that another program writes

- **WHEN** a branch is switched while the app is open, and `Label.cs` of a library is `Caption.cs` after it
- **THEN** a page that uses the type is compiled as before, and one that names a type no file has any more is refused where it names it

#### Scenario: What a library's source generator writes

- **WHEN** a page, or another file of the library, calls `Names.Half()`, which a generator writes, and hands it one argument too many
- **THEN** nothing is said of `Half`, and the argument is refused as C# refuses it

#### Scenario: A member a library has no longer

- **WHEN** `Says` is renamed to `Speaks` in a library's file, and a `[ServerAction]` of the page still calls `Says`
- **THEN** `compile` and `diagnose` both say so where it is called

#### Scenario: A project whose source is not found

- **WHEN** a native app's page names a type of a project it references, which its build says nothing of
- **THEN** `compile` fails with one mark, at that place, whose code is EQ2004 and whose message names the type

#### Scenario: A list that was cut short

- **WHEN** the file that lists the projects' sources does not have that list's shape
- **THEN** the app opens, a page with an icon of a pack compiles, and a page that names a project's type is refused where it
  names it

#### Scenario: A project outside a server's roots

- **WHEN** a session whose root is the app's directory opens an app that references a project beside that directory
- **THEN** the project's source is not read, and a package's is

### Requirement: A page's script holds each module it reaches, or says why it cannot

The script `compile` answers SHALL hold every module the page reaches in the project's files and in those of what the app
references: a function of a static class, a nested type, and what one of those reaches in the next file, however many there
are. It SHALL follow them as the build does: from the components the page's file declares, through each name a module imports,
to the one type the import means, and from the file's every type where it declares no component. What the build refuses of
those in the page's file SHALL be marked there, a refusal with no place at the file's start. A file of a library SHALL be
shown a type at a time, as the build compiles it, so two types of one name in two of its namespaces are both shown. What it
refuses of a type the page reaches in another file SHALL be marked at the start of the page's, with that file, line and column
in the message, and so SHALL a name no file declares, and no script SHALL be answered. What the page does not reach SHALL stop
nothing and SHALL NOT be in the script, one beside it in the same file too. Two types of one name that the page reaches SHALL
be refused as the build refuses them. A refusal SHALL be gone as soon as what caused it is, in whichever file that was. A type
of the app's whose name one of the runtime's has SHALL be the app's in the modules that mean it and the runtime's in the
others. A file that holds nothing the browser can hold SHALL be answered as one with no component in it.

A type of another file that names one of the page's SHALL get it as it is being typed. What a component of a package draws SHALL
carry no origin, so what a click on it chooses is what the app made. What a component of a referenced project draws SHALL say
its file.

#### Scenario: A static class of functions in another file

- **WHEN** a page writes `Money.Of(3)`, and `Of` calls another function of `Money`
- **THEN** the script holds both functions

#### Scenario: A type the build refuses in another file

- **WHEN** a page calls `Notes.Read()`, and `Notes.cs` reads the disk there on its first line
- **THEN** `compile` fails, and the mark's message starts with `Notes.cs(1,`

#### Scenario: A type beside it

- **WHEN** a page reaches another class of `Notes.cs`, which the build takes
- **THEN** the page is compiled with nothing marked, and its script holds nothing of `Notes`

#### Scenario: What the server alone runs, in the page's file

- **WHEN** a page's `[ServerAction]` makes a class of the page's own file that reads the disk
- **THEN** the page is compiled with nothing marked

#### Scenario: Two types of one name in a library

- **WHEN** a page writes `new Common.Billing.Status()`, and the library has a `Common.Orders.Status` too
- **THEN** the script holds the one of `Common.Billing`, and nothing of the other

#### Scenario: A name the runtime has too

- **WHEN** a page writes the runtime's `Row`, and a component of another file draws the app's own `Acme.Row`
- **THEN** the script holds both, each where it is meant

#### Scenario: A refusal that is mended

- **WHEN** a page reaches a class that calls `new Label().Says()`, and the author types `Sa` for `Says` in `Label.cs` and writes it back
- **THEN** the page is refused in between, and compiled again after

### Requirement: A native frame's map holds a component however the code reached it

A call through `?.` or `?[` that answers a component SHALL be on the frame's map with the span of the call, and one that answers
null SHALL draw nothing and stop nothing. A component made as `new T()`, where `T` is held to be one, SHALL be on it. A
guarded call that assigns a variable of the code around it SHALL be drawn, and MAY be left out of the map. Whatever keeps a
frame from being drawn SHALL be answered as one that was not, with its reason.

#### Scenario: A guarded call

- **WHEN** a page adds `_held?.Next?.Make()`, `_makers?[0]()` or `_held?.Makers[0]()`, and each answers a component
- **THEN** the frame is drawn, and the component is on its map with the span of that call

#### Scenario: A component made by its type parameter

- **WHEN** a page calls `T Make<T>() where T : VisualNode, new() => new T()`
- **THEN** what it made is on the map with the span of `new T()`

#### Scenario: A guarded call with an `out`

- **WHEN** a page writes `if (_held?.Header(out var height) is { } header)` and reads `height` after it
- **THEN** the frame is drawn

#### Scenario: What the renderer wrote is no map

- **WHEN** the file the renderer leaves the map in does not hold one
- **THEN** the answer is a refusal with its reason, and no exception
