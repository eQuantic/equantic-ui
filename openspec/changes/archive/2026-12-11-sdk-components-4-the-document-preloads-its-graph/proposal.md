## Why

The last of four changes toward #2196 (under #2194 and the 1.0 epic #898). Its pull request closes
#2196. The design and the before numbers are in the first change's design: `openspec/changes/sdk-components-1-a-stateless-static-class-crosses-as-functions/design.md` (under `openspec/changes/archive/` once the first change has shipped).

With the components as modules, a first load is a waterfall: HTML, `runtime.js`, the page's module,
its component modules, then their chunks. The projection is 40 to 60 modules per first load, against 4
today.

## What Changes

- eqc writes `wwwroot/_equantic/modules.graph.json`, which holds the static closure of each page and
  layout module, in the app's bundle and in the runtime's set.
- The server writes one `<link rel="modulepreload">` per module of the core's closure and of the page's
  and the layout's graph, with the page's nonce, so the browser fetches the graph in one round.
- The after table, for every route, goes into the first change's design, beside the before one.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `served-runtime`: the document preloads the modules its page reaches.

## Impact

- **eqc**: the bundle worker's answer carries each output's imports, and a writer of
  `eQuantic.UI.Codegen` writes the graph.
- **The Server**: the shell's head, and the CSP nonce on each link.
- **Photon**: nothing. **Public surface**: none. **Developer surface**: none.
- **Principles followed**: 1 (nothing to write), 9 (the graph is the bundler's, not a second record),
  12 (a generated file has a writer). None is bent.
