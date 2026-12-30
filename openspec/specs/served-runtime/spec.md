# served-runtime Specification

## Purpose
How the server hands the browser the runtime: the core, the dev runtime and the modules the core does not carry are one
set, each file under one URL named by the hash of the set's files, so a module is evaluated once per document whatever
the app's build does, and a page that needs none of a module never downloads it.

## Requirements

### Requirement: The runtime's set is served under one URL per module

The server SHALL serve the runtime's set under a folder named by the set's hash, written by the build
that wrote the set, and SHALL name that folder in the page's import map: the core as
`@equantic/runtime` and the set as the prefix `@equantic/runtime/`. Every file of the set SHALL be
answered immutable and in the encoding the browser accepts. The hash SHALL change only when the set's
files change, never with the app's build.

#### Scenario: The import map names the set

- **WHEN** a page is served
- **THEN** its import map maps `@equantic/runtime` to `runtime.js` (or `runtime.dev.js` where the dev
  loop is served) inside `/_equantic/runtime/<set hash>/`, and `@equantic/runtime/` to that folder

#### Scenario: An app rebuild keeps the set's URLs

- **WHEN** the app is built again with a change to a page and no change to the SDK
- **THEN** the set's folder and every file in it keep their URLs

### Requirement: The dev runtime shares the core with the component modules

The runtime with the dev loop SHALL be an entry of the same build as the core and the component
modules, so that a page served the dev loop and the component modules it imports hold one copy of the
core. A production page SHALL load no module of the dev loop.

#### Scenario: One core under the dev loop

- **WHEN** a page is served in Development and shows a code editor
- **THEN** `runtime.dev.js` and the `CodeEditor` module import the same core chunks, and the component
  hydrates

#### Scenario: No dev byte in production

- **WHEN** the metafile of the set is read
- **THEN** the closure of `runtime.js` holds no module under `src/dev/`

### Requirement: The served runtime is the core the boot reaches

The runtime a page loads as `@equantic/runtime` SHALL hold the static import closure of the boot and
nothing else of the SDK's transpiled library. A transpiled twin SHALL be in that closure only when a
hand-written module of the core imports it. What is core SHALL be read from the metafile of the build
that writes the runtime, never from a list of types.

#### Scenario: A twin the core does not import is not in the core

- **WHEN** the runtime is built and its metafile is read
- **THEN** every transpiled twin in the closure of `runtime.js` is imported by a hand-written module
  of that closure, and the test names any other one with the modules that reach it

#### Scenario: A module has one copy

- **WHEN** the runtime's set is built
- **THEN** no input module of the build is written into two output files

#### Scenario: The budget holds the core

- **WHEN** the served runtime's size is measured as the gzip, at `SmallestSize`, of `runtime.js` and
  the chunks it imports statically
- **THEN** it is at most the value in `Budgets/served-runtime.json`, and that value is the core
  measured when the library left it

### Requirement: An SDK component reaches a page as a module of its own

The SDK's transpiled library SHALL be served as modules of one build with the core: one module per
type of the component libraries, one per engine assembly, and one per owner module the lowering table
declares deferred. A page SHALL download a component's module, and what only that component uses,
when its module graph reaches the component, and never otherwise. The developer SHALL write nothing
for it.

#### Scenario: A page without a code editor never downloads the code engine

- **WHEN** the dashboard sample's `/declarative` page is loaded first, and when the browser navigates
  to it from `/`
- **THEN** no module of the `eQuantic.UI.Code` engine and no `CodeEditor` module is requested

#### Scenario: A page with a code editor loads it, and hydrates

- **WHEN** the dashboard sample's `/code` page is loaded first in a browser
- **THEN** the `CodeEditor` module and the code engine's module are requested, and the page adopts
  the server's markup (`__EQ_HYDRATION__.hydrated` is true) with no error thrown

#### Scenario: A page reached by navigation gets the components it uses

- **WHEN** the browser navigates from `/` to `/code`
- **THEN** it requests the modules of the code family that `/` had not loaded, and the code editor is
  drawn and takes a key

### Requirement: The document preloads the modules its page reaches

The server SHALL write, in a page's document, one `modulepreload` link per module of the core's
closure and of the page's and the layout's static module graph, read from the graph the app's build
wrote, each carrying the page's nonce. No module SHALL be preloaded that the page's graph does not
reach.

#### Scenario: The code page's graph is fetched in one round

- **WHEN** `/code` is loaded first in a browser
- **THEN** every module of its graph is requested before the page's module has evaluated, and the
  page's content security policy reports no violation

### Requirement: Two builds of the runtime's set write it one at a time

A run of `eqc runtime-set` SHALL hold each folder it writes, its scratch folder and the served one, for its whole run,
through a lock the system releases when the process ends, so that two builds of the Server from one checkout, in any
two configurations, never read or remove each other's files. A run that cannot hold a folder within its patience SHALL
fail with a message naming the folder and the process holding it.

#### Scenario: Two configurations at once

- **WHEN** two runs of `eqc runtime-set` start together into the same scratch folder and the same served folder
- **THEN** both succeed, and the served folder holds every file the set's manifest names

#### Scenario: A run that waits

- **WHEN** a run starts while another build holds the served folder
- **THEN** it writes nothing until that build lets go, says that it waits, and then writes the set

#### Scenario: A holder that never lets go

- **WHEN** a run cannot hold a folder within its patience
- **THEN** it fails, naming the folder and the process holding it, and says so when that process has ended

### Requirement: The build that writes the set compresses it

`eqc runtime-set` SHALL write, where it is handed a folder for them, a copy of each module of the set in Brotli at its
best quality and in gzip at its best level, and the Server SHALL embed them. A copy that already decompresses to its
module SHALL be left as it was, any other SHALL be written again, and a copy of a module the set no longer holds SHALL be
removed. A copy SHALL have no address of its own.

#### Scenario: A build that changed nothing

- **WHEN** the set is built twice from the same source
- **THEN** the second build compresses nothing and writes no copy

#### Scenario: A module changed

- **WHEN** a module's bytes change and its copies are of the bytes before
- **THEN** its copies are written again, whatever their dates say

#### Scenario: A copy's address

- **WHEN** a browser asks for `/_equantic/runtime/<set hash>/runtime.js.br`
- **THEN** the answer is 404

### Requirement: The core holds no surface only some pages draw

The core SHALL hold no module that finishes, against the written document, the drawing of a node kind whose lowering is
deferred: a table's viewport, a canvas that fills its room, a layout builder's room, a custom layout, a web frame's channel or
a camera preview's stream. Which modules those are SHALL be read from what each module does, never from a list of names.

#### Scenario: A page with no table

- **WHEN** the runtime's set is built and its metafile is read
- **THEN** the closure of `runtime.js` holds no module that registers a surface, `shared/table-viewports.ts` among them

#### Scenario: A page with a table

- **WHEN** a page whose code builds a `TableView` is loaded first in a browser
- **THEN** the table's module brings the viewport, which is measured, scrolled and drawn as it was when the core held it

### Requirement: The core holds no capability

The core SHALL hold no module that answers a capability, nor one that only those share. Each capability a browser has SHALL be
an entry of the runtime's set, and the manifest SHALL name the class that answers each interface.

#### Scenario: A page that asks for nothing

- **WHEN** the runtime's set is built and its metafile is read
- **THEN** the closure of `runtime.js` holds no module of `shared/devices/`, and a page that asks for no capability reaches none

#### Scenario: A page that asks for the camera

- **WHEN** an app with a page that takes `ICamera` is built
- **THEN** the page's module graph holds the camera's entry and what it reaches, and no other capability's

### Requirement: A helper that takes any value names no type

A helper of the runtime that takes a value of any type, the formatter, `ICollection<T>.Add`, the guards of an argument, a
`Convert` of an `object`, an unboxing and the hydration of a field with no spec, SHALL ask the value for what depends on its
type, and SHALL import, directly or through another module, neither the decimal, nor the dates, nor the sorted collections. What it answers SHALL be what .NET
answers for the type the value has.

#### Scenario: The formatter's imports

- **WHEN** the set's metafile is read
- **THEN** no static path goes from one of these helpers to the module of a decimal, of a date or of a sorted collection, and the
  build's test names the modules on one that does

#### Scenario: A value held as an object

- **WHEN** a page writes `$"{value:d}"` of a field typed `object` that holds a `DateOnly`, in a culture
- **THEN** the text is the one .NET writes for a `DateOnly` in that culture

#### Scenario: A value of the wrong type

- **WHEN** a page unboxes an `object` that holds a `DateTime` as an `int`
- **THEN** the exception says `Unable to cast object of type 'System.DateTime' to type 'System.Int32'.`

### Requirement: The runtime decides nothing by a class's name

The build of the served set renames every class, so the runtime SHALL NOT choose between two answers by the name of a class of its own.
A message the runtime writes about a component SHALL name the class as C# does, from the identity the class carries, and one about a node SHALL
name its `NodeKind`.

#### Scenario: A component of the SDK that fails

- **WHEN** the served set lowers an `Accordion` whose build throws
- **THEN** what it reports names `Accordion`

#### Scenario: Two value types given one name

- **WHEN** two value types of the vocabulary hold the same class name in the served set
- **THEN** two values of either are equal when their members are, and a value of one never equals a value of the other

### Requirement: A value's own text brings no formatter

The module of the runtime's set that writes a value C# gives no format SHALL import, directly or through another module, neither the
number pictures, nor the currencies, nor the exact digits of a double. What rounds a number SHALL be a module without the rest of .NET's mathematics.

#### Scenario: The plain text's imports

- **WHEN** the set's metafile is read
- **THEN** no static path goes from the module of the plain text to the formatter, and the build's test names the modules on one that does
