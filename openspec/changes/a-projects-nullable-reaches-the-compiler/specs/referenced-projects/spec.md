## MODIFIED Requirements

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
