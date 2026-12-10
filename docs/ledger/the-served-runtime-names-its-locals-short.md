- **2026-12-10 · The served runtime names its locals short and keeps every class's and function's name**: a Task
  under #2194 ([#2195](https://github.com/eQuantic/equantic-ui/issues/2195)). Every page downloads the served runtime
  before its own module, and the Server's `BundleRuntime` minified its syntax and whitespace but not its identifiers,
  so every local kept the long name it has in the TypeScript. Both bundles, `runtime.js` and `runtime.dev.js`, are now
  built with `--minify-identifiers --keep-names`: what nothing reads by name is renamed short, and every class and
  function keeps the `name` a component's identity, the hydration registry and a stack trace read. The served runtime
  went from 1,736,798 to 1,300,896 bytes, from 425,490 to 363,999 gzipped (60,888 less at the budget's level) and from
  336,820 to 292,751 with brotli, with no source changed. The Conformance suite, which runs every case on the served
  runtime, passes whole (8,766), and so do the Server's tests (752).
