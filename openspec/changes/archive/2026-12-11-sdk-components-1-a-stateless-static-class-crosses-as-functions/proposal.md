## Why

The first of four changes toward #2196, a sub-issue of #2194 ("A page downloads only the components
it reaches, and the served runtime is its core"), under the 1.0 epic #898. Its pull request is part of
#2196, and the fourth change's pull request closes the issue. This change holds the design all four
share (`design.md`: the before numbers, the decisions and the order).

Every page of an app downloads the whole SDK before its own module loads. Measured on the dashboard
sample, `runtime.js` is 1,324,662 bytes raw (536,853 served gzip), and 54.5% of it is transpiled twins.
The plan makes the SDK's components modules a page imports where it reaches them. This change goes
first because of the declarative surface. The `UI` factory class's twin is one class whose module
imports 93 library modules, 272,693 bytes, and every page of the sample reaches it through an app
chunk all of them load. While a factory call reaches the whole surface, no page can skip a component,
and the module set the later changes bring would measure nothing.

## What Changes

- **A static class that holds no state crosses as functions.** A static class with no static field,
  no static auto-property and no static constructor crosses as one module per method, each exporting
  `<Class>$<method>`. A call imports the function it calls, so a page that calls `Button(…)` reaches
  `Button` alone.
- **The rule reaches every such class**: the SDK's `UI` and `ChartsUI`, a referenced project's, and
  the app's own, the generated `AppUI` included. In the app's bundle, bun splits the functions by
  page, so no app chunk carries every app component any more.
- **Until the module set exists** (the second change), the runtime's barrel exports the SDK's
  functions as it exports `UI` today, so the runtime's bytes do not move yet. The app's own chunks
  shrink.
- No developer line changes: the C# is the same, `UI` stays a C# class, and Photon is untouched.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `module-imports`: a call to a stateless static class imports only the method it calls.

## Impact

- **eqc** (`src/eQuantic.UI.Compiler`): the emitter of a static class, and the call and the import of
  its members. The rule is read from the semantic model.
- **The runtime**: the embedded `shared/components/UI.ts` (and the other stateless static classes'
  twins) become one module per method, and `export-parity.spec.ts` reads them.
- **Pins**: the component pins and the embedded twins move, by `UI.x(` becoming `UI$x(` and by their
  imports, regenerated with their variables.
- **Public surface**: none. **Developer surface**: none.
- **Principles followed**: 2 (the general capability, not the dashboard's case), 9 (the structural
  fix), 10 (decided by the semantic model, no list of classes), 13 (the old twin shape goes). None is
  bent.
