- **2026-12-11 · The component library leaves the core**: a Task under #2196 (the third of its four changes, under #2194
  and #898). `runtime.js` is now what `boot.ts` reaches and nothing else of the SDK's transpiled library: the generated
  barrel `shared/components/index.ts` is gone, `runtime-exports.ts` re-exports no twin but the element classes that extend
  `Element` (a base and its derived classes import each other), and every other component, engine and deferred owner
  module is a module of the runtime's set that a page imports where it reaches it. Two guards read the bundler's
  metafile, `EveryTwinInTheCoreIsImportedByTheCore` and `NoModuleIsInTwoOutputs`, and the served runtime's budget came
  down to the core. Every route of the dashboard loads fewer bytes on first load than before the first change.
