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
