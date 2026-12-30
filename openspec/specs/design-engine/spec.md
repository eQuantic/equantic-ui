# design-engine Specification

## Purpose
The design engine as an editor or a server composes it: a library behind one door, whose methods are operations a
host can add to, which runs inside a server's process and never reaches an app.

## Requirements

### Requirement: The design engine is a library a host composes through dependency injection

`eQuantic.UI.Design` SHALL be a library of surface class `tool`, packed as its own package. A host SHALL compose it with
`services.AddDesignEngine()`, which registers the built-in operations, the built-in palette source, the session and
`DesignEngine`. `DesignEngine.Handle(DesignRequest)` SHALL find the operation registered for the request's method, apply
the request's buffers to its session, and answer a `DesignResponse` carrying the request's id and either the operation's
result or the message of the exception it threw. A method no operation answers SHALL be answered with an error naming
it, and SHALL change nothing in the session. A request's buffers say what its author has open, so they SHALL stay
applied when its operation fails.

#### Scenario: A request reaches its operation through the engine

- **WHEN** a host built with `AddDesignEngine()` hands the engine `initialize` for a project and then `compile` for one of
  its pages
- **THEN** each response carries its request's id, and the second carries the page's compiled module

#### Scenario: An unknown method is answered, not dropped

- **WHEN** the engine is handed a request whose method no operation answers
- **THEN** the response carries the request's id and an error naming the method

### Requirement: A host adds operations of its own, and a duplicate method stops the engine

A host SHALL add an operation by registering an `IDesignOperation`, and the engine SHALL reach it by its method exactly as
it reaches a built-in one. Every field of a request's params that the protocol does not declare SHALL reach the operation
in `DesignParams.Arguments`, as the request wrote it. `DesignSession.Open` SHALL answer the buffer an operation works on: its
tree, its text, the construction the origin names and the project's semantic model. When two registered operations answer the same method, building the engine SHALL throw an
`InvalidOperationException` naming the method and both operations' types.

#### Scenario: An operation defined outside the engine is reached

- **WHEN** a test project registers an operation of its own for the method `count` and hands the engine a `count` request
- **THEN** the response carries that operation's result

#### Scenario: An operation reads an argument the protocol does not declare

- **WHEN** a host's `extract` operation is handed params carrying `componentName` and `keepState`
- **THEN** it reads both from `Arguments`, and `Arguments` holds no field the protocol declares

#### Scenario: Two operations for one method

- **WHEN** a host registers an operation whose method is `compile`, beside the built-in one, and resolves the engine
- **THEN** the resolve throws, naming `compile` and both types

### Requirement: The palette and the property options take sources a host registers

The palette SHALL list the app's own components, then the framework's, then the entries of every registered
`IPaletteSource`, distinct by name with the first one kept. The options offered for a property SHALL be an enum's members,
else the first non-null answer of the registered `IPropertyOptions` in registration order, each given the
property's name, its type, the construction it belongs to, what the file writes for it and the semantic model, else the siblings of the static
scale the written value names.

#### Scenario: A registered palette source adds an entry

- **WHEN** a host registers a palette source answering an entry named `Signature`, and asks for the palette
- **THEN** the palette holds `Signature` with that source's label, after the app's and the framework's entries

#### Scenario: A registered property option answers a type the engine does not know

- **WHEN** a host registers property options that answer two values for a type the engine offers nothing for, and a node
  with a property of that type is inspected
- **THEN** the property carries those two values as its options

### Requirement: The engine runs inside a server's process

`DesignEngine` SHALL serialize the calls to its session, so concurrent calls never interleave inside it. Each resolve of
`DesignEngine` SHALL get a session of its own. The engine SHALL find the Photon renderer at
`DesignEngineOptions.PhotonRenderer` when it is set, else at `eqphoton/eqphoton.dll` beside the library's assembly, else at
`eqphoton.dll` beside it. The app's directory SHALL stand for the assembly's only when the assembly has no location, bundled
into a single-file app, where the package's targets SHALL keep `eqphoton/` on disk. A page's `Build()` SHALL run in a child
process per frame.

#### Scenario: A server renders a native frame through the engine

- **WHEN** an ASP.NET Core server built with `AddDesignEngine()` answers a request that initializes a project and asks for a
  native frame of one of its pages
- **THEN** the answer carries a PNG of the page, drawn by a child process

#### Scenario: Two engines keep their own sessions

- **WHEN** two engines resolved from one container are initialized for two different projects
- **THEN** each compiles its own project's page

### Requirement: A host names the directories a request may reach

`DesignEngineOptions.Roots` SHALL name the directories a request may reach, and `DesignEngineOptions.AllowAnyPath` SHALL
let a request name any path. A session given neither SHALL NOT be built, so neither SHALL an engine: constructing or
resolving one SHALL throw, naming both options. With roots, the session SHALL refuse a call, at the top of the method
that takes the path and before it reads anything, whichever host calls it, when the project's directory, the reference
list, the generated sources, the runtime manifest, the file being edited, an open buffer, or the file an origin or a
target names lies outside every root once made absolute, and the error SHALL name the parameter. The assemblies a
reference list names SHALL be read where they are, since a package's live outside any project, except one on the
network, which SHALL be refused on Windows unless a root is on the same server. The stdio host SHALL allow any path, since its caller
is the machine's own user.

#### Scenario: An engine with no roots

- **WHEN** a host calls `AddDesignEngine()` with neither option and resolves the engine
- **THEN** the resolve throws, naming `Roots` and `AllowAnyPath`

#### Scenario: A path outside the roots

- **WHEN** an engine whose root is a project's directory is handed `compile` for a file in another directory, or a path
  that climbs out of the root with `..`
- **THEN** the response's error names the parameter, and the session has read nothing

#### Scenario: A session built without a host

- **WHEN** a session is constructed directly with a project's directory as its root, and initialized for another
  directory
- **THEN** the call throws, naming `projectDir`, and the project inside the root is initialized

#### Scenario: A server's caller names a directory outside its workspace

- **WHEN** an ASP.NET Core server whose engine's root is its workspace receives `initialize` for `/`
- **THEN** the answer is an error, and a project inside the workspace is still initialized and rendered

### Requirement: A request takes nothing from the server, nor from what another one opened

The process that draws a frame SHALL be started with the variables a .NET program needs and none of the others the
engine's process holds. What it prints SHALL be kept up to a limit, what it leaves as the frame SHALL be read only as a
file of its own with a frame's size, and a frame SHALL be refused outside 1 to 8192 pixels a side. A project that cannot
be opened SHALL leave the session on the one it had, and one that opens SHALL forget the unsaved buffers of the last. An
operation a host adds SHALL be handed no path outside the roots in a field the protocol declares, its buffers included,
and SHALL be able to ask `DesignSession.Allows` about one in its own arguments. How much a request carries SHALL be the
host's to limit.

#### Scenario: A page reads the environment

- **WHEN** the engine's process holds a variable with a secret and a page asked for as a native frame reads it
- **THEN** the page finds no such variable

#### Scenario: A project that cannot be opened

- **WHEN** a session with a project open is initialized for a directory with no reference list
- **THEN** the call fails, and the session still compiles and draws the project it had

### Requirement: A page of an app is drawn whatever its entry point

A project whose `Program.cs` is top-level statements, as the web template writes it, SHALL be compiled into a program for
its native frame, and one with none into a library. The renderer SHALL run no entry point, and what the entry point's file
declares SHALL be in the compilation.

#### Scenario: A page of the web template's app

- **WHEN** a project holds the `Program.cs` of `dotnet new equantic-app` and a native frame of one of its pages is asked for
- **THEN** the frame is drawn, with its hit map

### Requirement: The stdio host speaks the same protocol through the library

`eqdesign` SHALL be the host of the library over stdin and stdout: one request per line in, one response per line out,
every other output of the process on stderr. It SHALL answer `shutdown` with `bye` and exit.

#### Scenario: The host answers over stdio

- **WHEN** a test starts `eqdesign`, writes `initialize` and then `shutdown`
- **THEN** it reads two responses on stdout, the second `bye`, and the process exits with 0

### Requirement: The engine never reaches an app

Neither SDK SHALL bring `eQuantic.UI.Design` into an app, as a package or as a project. eqc's build loop SHALL write no
`$eq.origin` into the modules of an app or of a project it references.

#### Scenario: The SDKs name no engine

- **WHEN** a test reads every props and targets file of `eQuantic.UI.Sdk` and `eQuantic.UI.Sdk.Native`
- **THEN** no reference names `eQuantic.UI.Design`

#### Scenario: An app's modules carry no origin

- **WHEN** eqc's build loop compiles an app and a library the app references
- **THEN** no module it writes contains `$eq.origin`

### Requirement: The property panel shows a content written as a string

`inspect` SHALL answer a parameter or a settable member declared as a node as a property of type `string`, with what the
file writes as its value, when the expression written for it has the type `string` itself and converts to the declared
type. It SHALL leave the member out when what is written builds a node, when nothing is written for it, and when it holds
a list of nodes. The rule SHALL be the same for an argument, for a member of an object initializer and for a member of a
value the construction carries.

#### Scenario: A button's label

- **WHEN** a node written as `Button("Add")` is inspected
- **THEN** its `child` is answered as an editable property of type `string` whose value is `"Add"`
- **AND** `setProperty` with `"Create"` answers the edit that makes it `Button("Create")`

#### Scenario: A content built as a node

- **WHEN** a node written as `Button(Text("Add"))`, or with a choice between a string and a node, is inspected
- **THEN** its `child` is not among the properties

#### Scenario: A content nobody wrote

- **WHEN** a node written as `Button("Add")`, whose `leading` is not written, is inspected
- **THEN** `leading` is not among the properties

### Requirement: An element of a list goes with the comments that describe it

Every edit of a list, `[ … ]` or an initializer's `{ … }`, SHALL treat as part of an element the comments on the lines
directly above it, a comment beside it on its line, and the comment that ends its line. A removal SHALL take them with the
element, a move SHALL carry them, re-indented to where the element lands, and neither SHALL change a comment of another
element. A comment SHALL stay where it is when a blank line sets it apart from the element, when it is above or at the end
of a line that several elements share, and when it is on the opening bracket's line. A preprocessor directive SHALL never
be taken or carried. An insertion SHALL go before the comments of the element it is put before, and after the comment that
ends the line of the element it is put after. The origin a move answers SHALL name the element alone.

#### Scenario: A removal between two commented elements

- **WHEN** an element with a comment above it and one at the end of its line is removed from a list whose next element has
  a comment above it
- **THEN** both of its comments go with it
- **AND** the next element keeps its own

#### Scenario: A move to another list

- **WHEN** a commented element is moved into the list of another container
- **THEN** its comments are written with it, at the depth of that list
- **AND** the origin answered covers the element and none of its comments

#### Scenario: A comment set apart

- **WHEN** an element is removed, and the comment above it is separated from it by a blank line
- **THEN** the comment stays

### Requirement: An edit of a list keeps the shape the file has

A list written on one line SHALL stay on one line, unless the element put into it has a comment that needs a line of its
own. A line break an edit writes SHALL be the one the file uses where the list is written.

#### Scenario: A commented element joins a list written on one line

- **WHEN** an element whose line ends with a `//` comment is moved into `[Text("a"), Text("b")]`
- **THEN** it is written on a line of its own, and the list still compiles

#### Scenario: A file whose lines end with a carriage return and a line feed

- **WHEN** a node is inserted into a list of such a file
- **THEN** the line it adds ends the same way

### Requirement: A native frame compiles what the project's build generated

The engine SHALL compile a native frame from the project's sources and from the files its generators wrote, the app's own
factories among them. It SHALL leave out a file that holds an interceptor, so the call the app wrote runs, and SHALL accept the
unsafe code a generator writes. No warning SHALL stop a frame, the one an `[Experimental]` API gives included: the project's
build has answered for it.

#### Scenario: A screen that calls a factory of the app's own

- **WHEN** a Photon project has been built and a native frame is asked for of a screen that composes `SettingRow(…)`
- **THEN** the frame is drawn

#### Scenario: A project .NET writes interceptors for

- **WHEN** the project's generated files hold one with `[InterceptsLocation]`, as .NET's configuration binder writes
- **THEN** the frame is drawn, and the page's own call is the one that runs

#### Scenario: A project that imports native functions

- **WHEN** the project's generated files hold unsafe code, as `[LibraryImport]` writes
- **THEN** the frame is drawn

#### Scenario: A Photon app's own Program.cs

- **WHEN** the project's `Program.cs` uses the native track's API, which is marked `[Experimental]` and whose warning the SDK
  silences in the build
- **THEN** a native frame of its screens is drawn

### Requirement: A container the palette offers takes children at once

The call the palette offers for a component SHALL write each list of components its factory takes, empty and by its name,
whether the factory requires it or not. The lists SHALL be read from the factory's signature, for the framework's components
and the app's own alike. A list of data, and a parameter that is not a list, SHALL be written only when the factory requires
it. An edit SHALL still refuse to add a list to a call that was written without one, and say so.

#### Scenario: A child goes into a container that was just added

- **WHEN** the palette's entry for `Column` is inserted into a screen, and a child is inserted into it
- **THEN** both edits are applied, and the file compiles

#### Scenario: A component of the app's own takes a list

- **WHEN** a component of the app takes `IReadOnlyList<VisualNode>? footer`, and the palette is asked for
- **THEN** its entry writes `footer: []`

#### Scenario: A component requires its list

- **WHEN** a component's factory requires a list of components
- **THEN** the palette offers it, with the list written empty

#### Scenario: A callback answers a component

- **WHEN** a factory takes an optional `Func<VisualNode>`
- **THEN** the entry leaves it out

#### Scenario: A person wrote the container without a list

- **WHEN** a child is inserted into `Row(gap: Space.S2)`
- **THEN** the edit is refused, and the reason says that the container was called without a children list

### Requirement: A frame is heard when its process ends, within the time the host gives it

The engine SHALL hear the process that draws a native frame when it ends, however busy the host's process is: reading what it
writes and waiting for its end SHALL need no thread of the thread pool. `DesignEngineOptions.FrameDeadline` SHALL be how long
that process has, from its start to its end, and SHALL be ten seconds unless the host says otherwise. A frame that is not drawn
by then SHALL be refused with a reason that names the time it had, and its process SHALL be ended. A session given no time, a
negative one, or more than a wait can hold SHALL NOT be built, so neither SHALL an engine: constructing or resolving one SHALL
throw, naming the option.

#### Scenario: A host whose threads are all taken

- **WHEN** every thread of the host's pool is busy for longer than a frame has, and a native frame is asked for of a page
  that is drawn at once
- **THEN** the frame is answered as soon as its process ends

#### Scenario: A page that never returns

- **WHEN** a host gives a frame a second and a half, and a native frame is asked for of a page whose `Build()` never returns
- **THEN** the answer is a refusal that says the frame did not finish within 1.5 seconds, and its process is ended

#### Scenario: An engine with no time for a frame

- **WHEN** a host sets `FrameDeadline` to zero, to `Timeout.InfiniteTimeSpan` or past what a wait can hold, and resolves the
  engine
- **THEN** the resolve throws, naming `FrameDeadline`

### Requirement: A component is found in each form C# writes one

The engine SHALL find the component a span names whether the file writes it as `new Type(…)`, as `new(…)` with the type said by
where it goes, or as a call. `inspect` and every edit SHALL answer the second as they answer the first, for the component
and for a value an argument of it carries. A span that names a component SHALL never answer with the one around it. A
native frame's map SHALL hold the origin of a component written in any of the three.

A `new(…)` moved to where C# reads another type SHALL take its own type with it, by the shortest name that C# reads there as
that type, so it is the component it was. An edit that would leave a `new(…)` it did not write as another component SHALL be
refused, and the reason SHALL name the type to write: one beside it, because of what a list infers its type from or which
constructor a call then means, and one inside the element that is moved, where a call around it means another method in its
new place. One that leaves it nothing to be SHALL be refused with the compiler's reason. A `new(…)` that C# read no type for,
in a list that does not compile, was no component, so the edit that repairs the list SHALL be applied. A `new(…)` whose type has no name a stamp can write, a generic component over an
anonymous type, SHALL be left out of a native frame's map, and the frame SHALL be drawn.

#### Scenario: A field that says the type

- **WHEN** a component holds `private readonly CodeEditor _editor = new("var total = 1;", "csharp") { Height = 120 };` and that
  node is inspected
- **THEN** the answer is a `CodeEditor`, with `Height` among its properties and `120` as its value
- **AND** `setProperty` with `Height` and `160` answers the edit that writes it in the same braces

#### Scenario: An argument whose parameter says the type

- **WHEN** `Held(new(0.7f))` hands a `Meter` to a method, and the argument is inspected
- **THEN** the answer is the `Meter`, and not what `Held` returns

#### Scenario: A value an argument carries

- **WHEN** a `Box` is written `new(style: new() { Padding = EdgeInsets.All(Space.S2) })`
- **THEN** the members of `style` are answered as properties, and `setProperty` with `style.Background` adds it to those braces

#### Scenario: A move into a list of another type

- **WHEN** `new(0.4f)`, a `Meter` in a list of `Meter`, is moved into a `Row`'s children
- **THEN** the row holds `new Meter(0.4f)`
- **AND** the same move into a list of `Gauge`, which has a constructor of the same shape, is refused, as `new Meter(0.4f)` is

#### Scenario: A name that is another component's there

- **WHEN** a `new(0.4f)` of the global `Odd.Meter` is moved into a `Row` of a file in `namespace App`, which has an `App.Odd.Meter`
  of its own
- **THEN** the row holds `new global::Odd.Meter(0.4f)`

#### Scenario: An edit beside one

- **WHEN** a list with no type of its own holds `[new Meter(0.8f), new(0.9f)]`, and a `Base` that `Meter` derives from is put in it
- **THEN** the edit is refused, since the `new(0.9f)` would build a `Base`, and the reason says to write `new Meter(…)` first

#### Scenario: One inside what is moved

- **WHEN** `Line(new(0.2f))`, whose `Line` takes a `Meter`, is moved into another component of the file, which has a `Line` of
  its own that takes a `Gauge`
- **THEN** the move is refused, and the reason says to write `new Meter(…)` first

#### Scenario: A list that does not compile

- **WHEN** a `Gauge` is taken out of `[new Meter(0.8f), new(0.9f), new Gauge(2f)]`, a list no one type is read for
- **THEN** the edit is applied, and `new(0.9f)` is a `Meter`

#### Scenario: A native frame

- **WHEN** a native frame is asked for of a page that holds components written `new(…)`
- **THEN** the frame is drawn, and each of them is on its map with the span of its own construction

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
by the editor or by another program, SHALL be read so at the next question, and so SHALL one made in a library's folder since the
library was last built, whenever the app is opened. The files of the app SHALL be the ones eqc finds in its folder, when it is
opened and later. What a build writes, what a library leaves out, and one more file of a folder it leaves out whole SHALL be of
neither, and a buffer of a file that is of neither SHALL change nothing. A file another program holds SHALL be read as it was, and
again at each question until it can be.

What a source generator of a library writes is in no file, and its assembly holds it: a page or a file of the library that names
it SHALL be told nothing of that name, and SHALL be told what it does wrong with it as C# says it. A name C# looks for where no
generator writes one SHALL be refused, though one writes it elsewhere. What a member's file says SHALL hold over what the last
build's assembly says of it: a statement that names a member changed since that build beside something a generator writes SHALL NOT be
refused for what the member was, and what is wrong with it for what the member is MAY be told by the next build alone. A member or a type a library
has lost since the app was opened SHALL be refused where it is named, on the server's side of a page too, and so SHALL a member lost
before it of a type written whole. A type, or a member of a partial one, lost before the app was opened reads as a generator's until the
library is built.

A native frame of a file of the app SHALL be drawn from the assemblies the app references, and one of a library's file from the
library's sources, with its assembly for what a generator writes and for nothing else: one beside a file of the library that is wrong
SHALL be refused with that mistake and its place. The lists of a build SHALL be read when the app is opened: what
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

#### Scenario: A mistyped name that a generator writes elsewhere

- **WHEN** a file of a library writes `new Text(Default)` in a class with no `Default`, and a generator writes a `Default` in another type
- **THEN** `diagnose` and `compile` say CS0103 there

#### Scenario: A member changed beside what a generator writes

- **WHEN** `Row.Show(int)` is made `Row.Show(string)` in a library's file, and a page writes `new Row().Show("x" + Gen.Name)`, where a
  generator writes `Gen`
- **THEN** nothing is said of the call

#### Scenario: A file made before the app is opened

- **WHEN** `Fresh.cs` is written in a library's folder, the library is not built, and the app is opened
- **THEN** a page that names `Fresh` is compiled

#### Scenario: A native frame beside a file that is wrong

- **WHEN** a frame of `Sheet.cs` of a library is asked for while its `Card.cs` holds `Text("typed" + )`
- **THEN** no frame is drawn, and the reason names `Card.cs`, the line and what C# says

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
in the message, and so SHALL what C# says of such a file it cannot read, and a name no file declares, and no script SHALL be answered. What the page does not reach SHALL stop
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

#### Scenario: A file that is half typed

- **WHEN** a page shows `new Card()`, and `Card.cs` holds `var a = 1 + ;` on its fifth line
- **THEN** `compile` fails with CS1525, once, and its message starts with `Card.cs(5,`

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

### Requirement: A preview holds what the page imports, whatever its module is called

A compiled preview SHALL hold every type of the project the page reaches, from whichever file declares it, under the name its module has: a
type in upper case, one in lower case, a nested one, a member of a static class that holds no state, and an interface's statics, generic or
not. The compiler SHALL be the one that names a module and says which type it comes from.

#### Scenario: A class in lower case

- **WHEN** a page of `Home.cs` calls `new item().Made()`, and `item.cs` declares `class item`
- **THEN** the preview declares `class item$`, which the page reads

#### Scenario: A method of a static class

- **WHEN** a page calls `Prices.Net(2)`, and another file declares the static class `Prices`, which holds no state
- **THEN** the preview declares `Prices$net`, where the page named a function nothing defined
