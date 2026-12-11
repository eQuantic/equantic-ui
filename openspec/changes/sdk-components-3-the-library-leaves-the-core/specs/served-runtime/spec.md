## ADDED Requirements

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
