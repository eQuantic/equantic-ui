# Tasks

## 1. The order

- [x] 1.1 The writer of a class's header records its base (`WrittenTwins.WroteBase`), and the module's result carries it. Verify: `ABaseIsEvaluatedFirstConformanceTests` has a record, a component, a plain class, a generic base and an exception
- [x] 1.2 `ModuleFiles` answers the files of the modules a build writes, and `ImportCycles` finds the ones that import each other with no recursion. Verify: `AGroupIsWrittenBasesFirstTests`
- [x] 1.3 `AppBuild` writes its modules through it, after the walk. Verify: the modules of a failed build, and a save that opens the cycle and closes it again
- [x] 1.4 bun answers which imports are of a value. Verify: `AGroupInTheBundleTests.ABaseThatOnlyNamesTheDerivedClass_IsLoadedWithoutIt`
- [x] 1.5 The import statements of a module are read in one place (`SiblingImports`), where three patterns read them

## 2. Who else writes modules

- [x] 2.1 The conformance suite's module graph writes the same files
- [x] 2.2 The designer's preview puts a base first. Verify: `ThePreviewDefinesABaseFirstTests` fails without it

## 3. Proof

- [x] 3.1 Every way into each graph answers as .NET, bundled and as written. Verify: the cases fail on the build before
- [x] 3.2 A visit from either page meets one class, the page's graph names the files that hold it, and its map leads to its C# file. Verify: `AGroupInTheBundleTests`, and the bundle run in Node
- [x] 3.3 What the change adds to real apps, measured over their written modules: the dashboard sample (473 modules), the shared library sample (22), the documentation site (187) and the company site (526) hold no such group, so each of their files is the one it was
- [x] 3.4 The library's own set does not have the defect: `EveryModuleOfTheServedSetLoadsAloneTests` loads each module as the first one a page names
- [x] 3.5 The ledger entry and `CLAUDE.md`'s list of the compiler's parts
