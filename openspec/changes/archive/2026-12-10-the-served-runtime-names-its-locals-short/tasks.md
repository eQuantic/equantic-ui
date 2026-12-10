## 1. The bundle

- [x] 1.1 `BundleRuntime` passes `--minify-identifiers --keep-names` to `runtime.js` and `runtime.dev.js`
- [x] 1.2 The served runtime's budget records the drop as this change's delta

## 2. Proof

- [x] 2.1 The Conformance suite, which runs every case on the served `runtime.js`, passes whole
- [x] 2.2 The Server's tests pass whole, the runtime's source map and its composition with the C# included
- [x] 2.3 The dashboard sample builds and serves, and a page hydrates and navigates in a browser
