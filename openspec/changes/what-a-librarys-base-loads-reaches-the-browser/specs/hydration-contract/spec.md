## ADDED Requirements

### Requirement: What a base of another project loads crosses

What a component holds SHALL cross to the browser wherever its type or a base of it is declared: in the app, in a project
the app references, directly or through another, or in a package that ships its sources. The developer SHALL write nothing
for it. What the assembly's own manifest cannot say, because the source generator reads the source of its project alone,
eqc SHALL say in `_equantic/hydration.json`, beside the modules whose names it speaks of: for each component a module of
the bundle holds that its assembly does not say whole, the type that declares each member, the member as C# declares it,
its kind and its projection. The component's twin SHALL adopt the same members, under the names it declares them by.

A component with nothing to carry SHALL be listed with nothing, and one its assembly says whole SHALL NOT be listed. A build
with no component to list SHALL write no file, and SHALL leave none that lists one. The same rule SHALL describe a component
for the manifest and for the file, so what is a hand of the host stays, a server's value crosses as its projection, and what
the build refuses with EQ2114 or EQ2117 in the app it SHALL refuse in the library, naming the library's file, once for each
mistake however many components stand on it. A value the app's own code loses behind a member of the library's that answers
it SHALL be refused at the app's file.

The server SHALL read the file with the assembly's manifest, and again after it changes. A file caught halfway through a
write SHALL leave the last reading in place. For a component the file is needed for and does not list, the server SHALL log
once the component, the base whose members do not cross and the file's path.

#### Scenario: A price a library's base loads

- **WHEN** an app's row derives from a class of a referenced project whose `PrefetchAsync` sets the private `_rate` it
  declares, and the page is served and hydrated
- **THEN** the file lists `_rate` for the row under the library's type, the payload carries it, and the browser draws the
  rate the server drew

#### Scenario: A component of the library

- **WHEN** a page places a component that a plain class library declares, which loads what it shows
- **THEN** the browser draws what the server loaded for it

#### Scenario: A client navigation

- **WHEN** a link opens that page from another one
- **THEN** the navigation's payload carries the same members as the document's

#### Scenario: A page of the library that lets a service go

- **WHEN** a page a plain class library declares takes a server value and hands it whole to `string.Concat` as it builds
- **THEN** the build fails with EQ2114 at that line of the library's file

#### Scenario: A server value behind a property of the library

- **WHEN** a library's base answers a server value from its property `Current`, and a page of the app calls
  `Current.Describe()` as it builds
- **THEN** the build fails with EQ2114 at that line of the page

#### Scenario: A base of the library that fills in a controller

- **WHEN** the library's base validates its `FormController` in its `PrefetchAsync`, and two rows of the app stand on it
- **THEN** the build fails with EQ2117 at the library's file, once

#### Scenario: An app with no such component

- **WHEN** every component of an app and every base of one is declared in the app
- **THEN** the build writes no `hydration.json`

#### Scenario: A save of the library's base

- **WHEN** under hot reload a save adds a member the base's prefetch sets
- **THEN** the file lists it, and the next document the server sends carries it

#### Scenario: A deployment without the file

- **WHEN** the app is served from a web root that lacks `_equantic/hydration.json`
- **THEN** what the app's own types declare crosses, and the log names the row, the library's base and the path, once

## MODIFIED Requirements

### Requirement: The payload carries only what the build described

The server SHALL write a component's state only as the build described it, in the assembly's hydration manifest
and in the file eqc writes beside the bundle ("What a base of another project loads crosses"). A component whose
type neither describes SHALL carry no state, and a value the server's container hands out as a service,
registered as its own type or as an interface or a base type it derives from outside `System`, SHALL never
be written whole, whatever the description says.

#### Scenario: A service behind a field typed object

- **WHEN** a component's field is declared `object`, so the build describes it as data, and at run time
  it holds an instance of a type the container registers as a service
- **THEN** the served HTML carries nothing for that field, and the server logs which field it left out
  and why

#### Scenario: A service registered under an interface it implements

- **WHEN** that field holds an instance the container hands out only under an interface its type
  implements, as `AddSingleton<IAccountView, AccountSecrets>()` registers it
- **THEN** the served HTML carries nothing for that field, and the server's log names the interface

### Requirement: The manifest describes in a workspace the app a build describes

The hydration manifest SHALL read only the declarations the app's compilation holds, so that a
referenced project yields the same manifest and the same diagnostics whether it arrives as metadata,
as a command-line build hands it over, or as another compilation, as the workspace of `dotnet watch`
or of an IDE hands it over. What such a project declares is eqc's to describe ("What a base of another
project loads crosses").

#### Scenario: A page on another project's base

- **WHEN** a page taking a server value derives from a class declared in a referenced project, and the
  project is passed once as metadata and once as a compilation reference
- **THEN** both runs write the same manifest, which projects the value's `Title`, and neither reports
  CS8785

#### Scenario: A server value handed to another project's method

- **WHEN** a page hands a server value whole to a method declared in a referenced project, passed both
  ways
- **THEN** both runs report the same EQ2114, that the build does not have the method's source

### Requirement: The manifest names what a component's parent hands it

For each component whose members the hydration manifest carries, the manifest SHALL name every member its parent hands it,
by the rule eqc writes the component's twin with ("What the server loaded stays with its component"). Each SHALL be named
by the component, the type that declares the member and the member as C# declares it. A member that never crosses SHALL be
named too, since its instance tells it, and the server SHALL send nothing for it. A member a base of another project
declares SHALL be left out, however that project reaches the build, since the generator that writes the manifest reads
the app's own source.

An assembly with a component that prefetches SHALL say that its manifest was written, even where it names nothing, so that
a component it names nothing of is told from one that no build described. A component that loads over a base of another project SHALL have what it is handed
named as well, where nothing of its own crosses, since that base may keep what it loaded.

#### Scenario: A title kept in a field of the component's own

- **WHEN** a component that loads takes `Title` through a property whose setter trims it into `_title`, and its
  constructor takes nothing
- **THEN** the manifest names `_title` as handed, as the twin does, and names no member the prefetch alone writes

#### Scenario: A row on another project's base

- **WHEN** a component that loads derives from a class of a referenced project, which declares a `Symbol` a parent sets,
  and the project is passed once as metadata and once as a compilation reference
- **THEN** both runs write the same manifest, which names the component's own `market` and not `Symbol`

#### Scenario: A member the component starts by itself

- **WHEN** the constructor of a component that loads takes `symbol`, and a field of it starts from `Guid.NewGuid()`
- **THEN** the manifest names the symbol's field alone

#### Scenario: A component with nothing of its own

- **WHEN** a component that loads declares no member, over a base of another project that holds what it loads
- **THEN** the assembly says its manifest was written, and names no member of the component
