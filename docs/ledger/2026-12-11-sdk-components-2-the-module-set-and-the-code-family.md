- **2026-12-11 · The runtime is a set of modules, and the code editor's family is one of them**: a Task under #2196
  (the second of its four changes, under #2194 and #898). `runtime.js` is now the core. The Server's `BundleRuntime`
  runs `eqc runtime-set`, one bun build with splitting of the core, the dev runtime, the modules the library's
  `modules.generated.json` leaves out of the barrel (the code engine and the components built on it) and the module that
  owns the code surface's lowering, and writes `runtime.modules.json` from the bundler's exports. eqc imports a name
  from the module that exports it (`@equantic/runtime/<Entry>`), and a twin the manifest lacks is EQ0003. The server
  serves the set at `/_equantic/runtime/<set hash>/`, one URL per module whatever the app's build, so a hot reload
  evaluates an owner module once per document and `registerLowering` stays strict. The SDK and the package carry the
  folder, and the VS Code preview follows the import map's prefix to it. Proposed and archived through OpenSpec.
