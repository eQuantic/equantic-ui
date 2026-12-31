# referenced-projects Specification

## Purpose
Which types of the projects an app references reach the browser, so that a class library shared by
the projects of a solution works in a page as it does on the server: how the build finds those
projects, what it writes for a type the browser code reaches, and what it reports for one that
cannot cross.

## Requirements

### Requirement: A type of a referenced project that browser code reaches is a module of the bundle

When a module the build writes names a class, a record, a struct or a static class declared in a
project the app references, the build SHALL write that type's module and import it, by the rules it
transpiles the app's own types by. It SHALL do the same for every type that module names in turn,
in whichever referenced project it is declared.

#### Scenario: A static member of a referenced project

- **WHEN** a page reads `Palette.Colors`, a `static readonly` member of a static class the
  referenced project `Common` declares
- **THEN** the bundle holds a module `Palette`, the page's module imports it, and the page reads
  the same values in the browser as on the server

#### Scenario: A record of a referenced project built in the browser

- **WHEN** a page's handler runs `new Cursor(3)`, a record the referenced project declares
- **THEN** the bundle holds a module `Cursor` and the value equals another `new Cursor(3)`, as in C#

#### Scenario: A component of a referenced project in a page's tree

- **WHEN** a page's `Build` places `new Wordmark()`, a component the referenced project declares
- **THEN** the server renders it, the bundle holds a module `Wordmark`, and the hydrated page
  rebuilds it in the browser

#### Scenario: A type reached through another referenced project

- **WHEN** a page builds a record of project `Common` whose member is a record of project `Domain`,
  which `Common` references
- **THEN** the bundle holds a module for each

### Requirement: Only what the browser code reaches is compiled

A type of a referenced project that no written module names SHALL NOT be compiled or written, and
SHALL raise no diagnostic, whatever it contains. A type is reached when a written module writes a
reference to it, and for no other reason: code that does not cross, a name the build writes nothing for
(inside `nameof`, in an attribute, or a constant written as its value), and syntax that names a type and
writes nothing of it (a cast of a null, a `default`, a delegate's type, a constant in the old `is` form, a
member of an enum nested in the type) reach nothing. An import of a sibling's name SHALL mean the types
whose twin the module's writers wrote under that name, and where a writer wrote the name and recorded no
type, every type of the name the module's symbols name.

#### Scenario: A referenced project that holds server code

- **WHEN** the referenced project also declares a class that reads a file with `System.IO`, and no
  page names it
- **THEN** the build succeeds and the bundle holds no module of that class

#### Scenario: A Server Action names the referenced project's server code

- **WHEN** a page's Server Action builds that class in its body, and nothing else of the page names it
- **THEN** the build succeeds and the bundle holds no module of that class

#### Scenario: A Server Action maps a referenced project's type of the app's name

- **WHEN** a page shows the app's own `Order`, and its Server Action, or a `[ServerOnly]` method of
  it, builds that `Order` from the referenced project's `Order`, a class that reads a file
- **THEN** the build succeeds with the app's `Order` as the module, and the referenced project's is
  not compiled

#### Scenario: A Server Action's answer is named by its return type alone

- **WHEN** a Server Action answers a record of the referenced project, and nothing else of the page
  names that record
- **THEN** the page's module imports the record, and the bundle holds its module

#### Scenario: A constant read off a referenced project's class

- **WHEN** a static class of the app declares `const string Serif = Theme.Serif;`, where `Theme` is a
  class of the referenced project that also reads a file
- **THEN** the app's module holds the constant's value, imports nothing of `Theme`, and the build
  succeeds with no module of `Theme`

#### Scenario: A name written nowhere names a referenced project's type of the app's name

- **WHEN** a page shows the app's own `Order`, and names the referenced project's `Order`, a class
  that reads a file, only inside `nameof`, in an attribute, or by reading a constant of it
- **THEN** the build succeeds with the app's `Order` as the module, the name and the constant are
  written as text, and the referenced project's `Order` is not compiled

#### Scenario: A constant written as a reference

- **WHEN** a page reads a constant of a referenced project's static class by its bare name, under
  `using static`
- **THEN** the page's module reads it off that class's twin and imports the class, and the bundle
  holds its module

#### Scenario: Syntax that writes no reference names a referenced project's type of the app's name

- **WHEN** a page shows the app's own `Order`, and names the referenced project's `Order`, a class that
  reads a file, only in a cast of a null, a `default`, a delegate's type, a constant in the old `is` form
  or a member of an enum nested in it
- **THEN** the build succeeds with the app's `Order` as the module, and the referenced project's is not
  compiled

#### Scenario: The app's own type is written another way beside such syntax

- **WHEN** the page writes the app's `Order` as a parameter's annotation, a property's, a static read off
  the type or a Server Action's answer, and casts a null to the referenced project's `Order`
- **THEN** the build succeeds with the app's `Order` as the module, and the referenced project's is not
  compiled

### Requirement: A referenced project's name is imported only where a symbol names its type

A module SHALL import a referenced project's type only where a symbol of the module's own code is
that type. A name bound to another type, or to none, SHALL NOT import a referenced project's module
of that name.

#### Scenario: A package's type of the same name

- **WHEN** a page reads `Status.Label`, a static of a class of a package, and a referenced project
  declares a class named `Status` that nothing reaches
- **THEN** the build fails with EQ2004 naming the package's `Vendor.Status.Label`, never the referenced
  project's, and the bundle holds no module of the referenced project's

### Requirement: A reached type that cannot cross is reported where it is declared

When a reached type holds what the browser cannot carry, the build SHALL fail with the diagnostic
the same construct raises in the app's own project, at the referenced project's file. A reached
type or member marked `[ServerOnly]` SHALL be refused where the browser code names it. A member
marked so SHALL be refused in the code of its own type too, in a referenced project as in the app:
a component's twin has no such member to call.

#### Scenario: A reached class that reads a file

- **WHEN** a page calls a method of a referenced project's class whose body uses `System.IO.File`
- **THEN** the build fails naming that file of the referenced project and the construct

#### Scenario: A record that crossed as data holds a method a browser cannot run

- **WHEN** a Server Action answers a record of a referenced project that declares a method whose
  body uses `System.IO.File`, and no page calls that method
- **THEN** the build fails naming that method's file, where the same record read from an assembly
  crossed as data alone

#### Scenario: A component calls its own server-only method

- **WHEN** a component, the app's or a referenced project's, calls a `[ServerOnly]` method of its
  own from its `Build`
- **THEN** the build fails with EQ2010 at that call, in the component's file

#### Scenario: A server-only type of a referenced project

- **WHEN** a page names a type the referenced project marks `[ServerOnly]`
- **THEN** the build fails with EQ2010 at the page, and the bundle holds no module of that type

### Requirement: Two reached types of one name are refused

When a reached type of a referenced project has the name of a type the build already writes, the
app's own or another referenced project's, the build SHALL fail naming both declarations (EQ1005).
A type of a referenced project that is not reached SHALL NOT collide with anything.

#### Scenario: The app and the library both declare `Status`, and a page uses the library's

- **WHEN** a page reads a member of the referenced project's `Status` and the app declares a
  `Status` of its own
- **THEN** the build fails with EQ1005 naming the two files

#### Scenario: The app and the library each declare a type of one full name, and both are reached

- **WHEN** the app and the referenced project each declare `internal static class Guard` in the same
  namespace, a page calls the app's, and the page calls a type of the referenced project that calls
  its own
- **THEN** the build fails with EQ1005 at the referenced project's file, and reports no type as
  declared twice (EQ1006)

#### Scenario: One file of the library declares two types of one name, and a page reaches one

- **WHEN** a file of the referenced project declares a `Status` in each of two namespaces, the
  second of which reads a file, and a page builds the first
- **THEN** the build succeeds with the first as the module, and the second is not compiled

#### Scenario: The library's `Status` is never used by the browser code

- **WHEN** the app declares `Status`, the referenced project declares another, and no written
  module names the referenced project's
- **THEN** the build succeeds with the app's `Status` as the module

### Requirement: The build finds the referenced projects by itself

The SDK SHALL hand the build every project the app references with a `ProjectReference`, directly
or through another referenced project, with no property or item set by the developer. The SDK's own
projects and icon packs SHALL NOT be among them. A list that was handed and does not hold SHALL stop
the build with a diagnostic, and SHALL never be read as fewer projects, a list that holds no project
included.

#### Scenario: An app that references a class library

- **WHEN** an app's project file holds `<ProjectReference Include="../Common/Common.csproj" />` and
  nothing else about it
- **THEN** a page that uses a type of `Common` builds and runs in the browser

#### Scenario: The list the SDK handed does not hold

- **WHEN** the file the build was handed is not there, holds no project, has a line that is not a
  project, or a line names an assembly or a project that is not there
- **THEN** the build fails with EQ0001 naming the list and what did not hold, and writes no module

### Requirement: Each project keeps its own C# scope

A referenced project's source SHALL be read with that project's own `global using` directives and
its own internal types. Neither SHALL reach the app's source or another project's, and a type
declared under one full name in two projects SHALL NOT be an error. The app SHALL be known to the
build by the assembly name its project evaluates to, which is the name a friend declaration names.

#### Scenario: Two projects each declare an internal `Guard`

- **WHEN** the app and a referenced project each declare `internal static class Guard` in the same
  namespace, and a page uses the app's
- **THEN** the build succeeds and the page's module calls the app's `Guard`

#### Scenario: A referenced project declares the app as a friend

- **WHEN** the referenced project's build declares `InternalsVisibleTo` for the app in a generated
  file, and a page builds an internal record of that project
- **THEN** the build succeeds and the bundle holds that record's module

#### Scenario: An app whose assembly is named apart from its project file

- **WHEN** an app's project file sets `<AssemblyName>` to a name that is not the file's, the
  referenced project declares `InternalsVisibleTo` for that name, and a page builds an internal
  record of that project
- **THEN** the build succeeds and the bundle holds that record's module

### Requirement: A value of a referenced project's type crosses the wire as its type

A record or a struct of a referenced project that a Server Action answers, or that a page's state
holds, SHALL be revived in the browser by its own shape, as one the app declares is: a `long`, a
`decimal`, a date and a `Guid` member read as they read in C#.

#### Scenario: A Server Action answers a referenced project's record

- **WHEN** a Server Action answers a record of a referenced project that holds a `long`, a
  `DateTimeOffset` and a `Guid`
- **THEN** the browser reads each member as its C# type, and not as the text the wire carries

### Requirement: A string of a referenced project's catalogue reaches the browser

When a reached type reads a string from a `.resx` of its own project, the client string catalogs
SHALL hold that string for each culture the project has a `.resx` for. A catalogue SHALL be told
apart from every other one of the app and of its referenced projects, whichever file reads it: two
catalogues of one class name SHALL NOT share a key.

#### Scenario: A component of a referenced project reads its project's `Strings.Brand`

- **WHEN** a page places a referenced project's component that reads `Strings.Brand` from that
  project's `Strings.resx`, which has a `Strings.pt-BR.resx` beside it
- **THEN** the neutral catalog and the `pt-BR` one hold that string, and the hydrated page shows it

#### Scenario: The app and the referenced project each have a `Strings`

- **WHEN** a page reads `Title` from the app's own `Strings` and places a referenced project's
  component that reads `Title` from that project's `Strings`, each with a `pt-PT` and a `pt-BR`
  `.resx`, and the two texts differ
- **THEN** the neutral, the `pt-PT` and the `pt-BR` catalogs each hold both strings, and each read
  shows its own project's text in each culture

### Requirement: A value written for a constant is converted where C# converts it

A constant of a referenced project that is written as its value, and `nameof`, SHALL still be
converted where C# applies a user-defined conversion to it, and the module that writes the
conversion SHALL import the type that declares it.

#### Scenario: A constant handed to an indexer that takes a converted type

- **WHEN** a referenced project declares `record struct Slot(int Index)` with an implicit conversion
  from `int`, a class whose indexer takes a `Slot`, and `const int First = 1`, and a page reads
  `board[Limits.First]`
- **THEN** the page's module writes the conversion around the value and imports `Slot`

#### Scenario: nameof handed to an indexer that takes a converted type

- **WHEN** the indexer takes a `Tag` with an implicit conversion from `string`, and a page reads
  `shelf[nameof(Home)]`
- **THEN** the page's module writes the conversion around the name and imports `Tag`

### Requirement: What the SDK hands the build reaches it as it is

The paths and the name the SDK hands the build SHALL reach it as they are, whatever characters they
hold that a file name or an assembly name may hold: a dollar sign, a backtick, a bar, a space, a
quote. No shell SHALL read them on the way, and each program of the build SHALL receive a path as an
argument of its own.

#### Scenario: The list of projects under a directory whose name holds a bar

- **WHEN** the projects the build is handed sit under a directory named `a|b $c`, on a system whose
  paths may hold a bar
- **THEN** each project is read whole, and a type of the library that a page uses is a module of the
  bundle

#### Scenario: An app under a directory whose name holds a dollar sign and quotes

- **WHEN** an app and the class library it references sit under a directory named `app $b 'c'`, and
  the app is built from packages alone
- **THEN** the build succeeds, and the bundle holds the library's types the page uses

#### Scenario: An app under a directory whose name holds a double quote

- **WHEN** an app and the class library it references sit under a directory named `app "e"`, on a
  system whose paths may hold a double quote, and the app is built from packages alone
- **THEN** the build succeeds, and the page runs as it does under any other directory

#### Scenario: An app whose assembly name holds a dollar sign

- **WHEN** an app's project file sets `<AssemblyName>Cash$Flow</AssemblyName>`
- **THEN** the build is handed `Cash$Flow`, and a library's `InternalsVisibleTo("Cash$Flow")` opens
  its internal types to the app

### Requirement: A library's code reads the projects it references

The code of each project the app references SHALL bind against the projects that project references,
as the C# compiler binds it, whatever it reads of them. The build SHALL take which project references
which from the graph NuGet's restore wrote for the app, the app's assets file, and never from the
projects' assemblies, which name no reference that only a constant or a method body makes.

#### Scenario: A library reads a constant of a project it references

- **WHEN** a library the app references declares `private const string Serif = Fonts.Serif;`, where
  `Fonts` is a class of a project the library references and reads nothing else of
- **THEN** the build succeeds, and a page that shows the library's value shows `Newsreader` in the
  browser

#### Scenario: A library uses a type of a project it references only inside a method

- **WHEN** a method body of the library builds `new Ruler()`, a class of that project, and no
  signature of the library names it
- **THEN** the build succeeds and the library's module imports `Ruler`'s module

#### Scenario: A project reached through one with no source of its own

- **WHEN** the library references a project that holds no C# of its own, which references the
  project the library's code reads
- **THEN** the build succeeds, as references flow through the project in between

#### Scenario: Projects handed with no graph

- **WHEN** the build is handed the projects and no assets file
- **THEN** it stops with EQ0001, naming `--project-assets`

### Requirement: The build compiles what the C# compiler compiled

For the app and for each project it compiles from source, the build SHALL read the project's evaluated
`Compile` items, parse them with the symbols of its `DefineConstants`, the implicit symbols of its
target framework among them, and read them in the nullable context its `Nullable` sets, off where it sets
none, as the C# compiler did. A list that does not say a project's symbols or its nullable context SHALL
stop the build. A host that hands no such list SHALL read the project's directory, with no symbol defined
and with nullable annotations on.

A service a component's constructor takes SHALL be asked of the app in a project that leaves annotations off
as in one that has them on: the build refuses one the browser cannot have, unless the parameter says the
component works without it, with a `?`, or with a null default where no `?` can be written.

#### Scenario: A branch under #if

- **WHEN** a type of the app answers `debug` under `#if DEBUG`, `net10` under `#elif NET10_0_OR_GREATER`
  and `neither` under `#else`
- **THEN** its module answers `debug` in a Debug build and `net10` in a Release build

#### Scenario: A referenced project's own symbols

- **WHEN** a referenced project defines `PRO` and the app does not, and a type of it reads `#if PRO`
- **THEN** its module takes the `PRO` branch

#### Scenario: A removed file and a linked one

- **WHEN** the app's project removes one of its files with `<Compile Remove>` and links one from outside
  its directory
- **THEN** the removed file's class is no module, and the linked file's class is a module a page imports

#### Scenario: A file the build generated under obj

- **WHEN** the app's build generates a class under `obj` that a browser cannot run, and a page reads a
  constant of it
- **THEN** the page reads the constant's value, and the class is no module of the app

#### Scenario: A Release build after a Debug one

- **WHEN** both configurations' generated usings are under `obj` and a Release build runs
- **THEN** the build reads the Release usings alone

#### Scenario: A null text of a project that leaves nullable types off

- **WHEN** a project sets no `Nullable`, or `disable`, and joins, interpolates or appends a `string` or a
  class of its own that is null
- **THEN** the browser shows nothing for it, as .NET does

#### Scenario: A service nobody registers, in a project that leaves nullable types off

- **WHEN** a component of a project that sets no `Nullable` takes `ILedger ledger`, and the app registers none
- **THEN** the build stops with EQ2116; it takes `ILedger ledger = null` as one the component works without

#### Scenario: A referenced project's own nullable context

- **WHEN** an app with `<Nullable>enable</Nullable>` references a class library whose project sets none, and
  a page shows a null text the library answers
- **THEN** the page shows nothing for it, in a line the library writes and in one the page does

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

### Requirement: A glyph a library names is inlined as the app's own

A glyph of an icon pack that a referenced project's code names SHALL be written in the project's module as the glyph's
data, read from the pack's source, as one the app's code names is. It SHALL hold whether or not the app's own code names
the pack, and the pack's class SHALL be neither named by a module nor written as one. A constant of the pack SHALL be
written as its value, where the project's code names it and where the glyph's own value does. A glyph whose value is not
made of constants alone, and any other member of a pack's class that a referenced project's code calls or reads, SHALL be
refused as a package's member is (EQ2004). A save of the app's files SHALL compile no type of a project that names a pack, and a build
after an edit to the pack SHALL read it again.

#### Scenario: A page places a library's component that draws a glyph

- **WHEN** a library's component returns `Icon(LucideIcons.Hand)`, and a page of the app places the component
- **THEN** the page draws the path data `LucideIcons.Hand` holds, and nothing of the bundle names `LucideIcons`

#### Scenario: The app names a glyph of the same pack

- **WHEN** the page also returns `Icon(LucideIcons.Camera)`
- **THEN** it draws both glyphs, each from the pack's data

#### Scenario: A glyph made of the pack's constants

- **WHEN** a library's component returns `Icon(AcmeIcons.Nod)`, whose value is `new("nod", NodPath)` over a private
  constant of the pack
- **THEN** the module holds the constant's value, and names no class of the pack

#### Scenario: A glyph the pack computes

- **WHEN** a library's component returns `Icon(AcmeIcons.Turn)`, whose value is `new("turn", Turned(NodPath))`
- **THEN** the build fails with EQ2004, naming the glyph

#### Scenario: A pack's helper method

- **WHEN** a library's component returns `Icon(AcmeIcons.ByName("wave"))`, a method of a pack that is not the SDK's
- **THEN** the build fails with EQ2004, naming the method

#### Scenario: A save of the page

- **WHEN** a served eqc compiles the page again after a save that changed its text alone
- **THEN** it keeps the library's compilation, and compiles no type of the library

#### Scenario: An edit to the pack

- **WHEN** the pack's source changes the data of a glyph the library names, between two builds of one process
- **THEN** the second build writes the library's module with the new data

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

### Requirement: A base with no source fails the build

A component or a record whose base is a type of an assembly that ships no source and that the runtime does not provide SHALL
fail the build with EQ2004 where it is declared, naming the base and its assembly. Any other class that derives from such a
type, itself or through a base of its own, SHALL fail the build with EQ2004 where code that crosses names it or where the
browser would build it for a page, and one that only the server's code uses SHALL build. A position the JavaScript holds no
trace of, a Server Action's parameter, a type argument or a cast, SHALL NOT count as naming it, and neither SHALL the body of
such a class itself, whose module nothing loads. Nothing writes that base, so its
members and its methods are in no module. An exception's base SHALL be the runtime's own, and a base of .NET's own SHALL be
read as it was.

#### Scenario: A row over a package's component

- **WHEN** an app's component derives from `Vendor.Loading`, a component of a package with no sources
- **THEN** the build fails with EQ2004 at the app's component, naming `Vendor.Loading` and the package's assembly

#### Scenario: A record over a package's record

- **WHEN** a page reads a record of the app's that derives from a record of such a package
- **THEN** the build fails with EQ2004 at the app's record

#### Scenario: A class only the server uses

- **WHEN** a service of the app's derives from a class of such a package and is read in a Server Action alone
- **THEN** the build says nothing of it

#### Scenario: A class the browser's code constructs

- **WHEN** a component's `Build` constructs a class of the app's that derives from a class of such a package
- **THEN** the build fails with EQ2004 at that construction, naming the class, the base and the package's assembly

#### Scenario: A class the browser's code only annotates with

- **WHEN** a page's Server Action takes such a class as a parameter, or a field of the page is a `Dictionary` of it
- **THEN** the build says nothing of it, and no module the page loads imports it
