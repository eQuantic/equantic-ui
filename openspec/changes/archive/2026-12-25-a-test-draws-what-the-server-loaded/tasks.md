# Tasks

## 1. The rule

- [x] 1.1 The rule of what a parent hands in `src/Shared`, linked into eqc and into the generator, which writes `HandedMemberAttribute` beside each entry of the manifest. Verify: `HydrationMapManifestTests` compares the twin's list with the manifest's for every shape it transpiles, `HydrationManifestGeneratorTests` pins the entries, and `ServerValueProjectionTests` hands the generator a base of another project both ways
- [x] 1.2 `ComponentFields`, `HandedValues`, `ContentText` and `ContentCopy` in `eQuantic.UI.Web`: what a component was handed, read from the manifest and told by what it holds. Verify: `LoadedDataTests` fails with the manifest unread, and with any one of the exceptions taken out (a focus node, a handler, a list filled in place, an argument that cannot be read, content made anew, a base of another project, a pair and a collection that never changes)
- [x] 1.3 `LoadedClaim` and `LoadedData`: whose the data is once the page changes. Verify: `LoadedDataTests` fails with the place alone deciding and with the arguments alone deciding
- [x] 1.4 `ServerDataRounds` leaves it on a live host once a page settles, and `MarkupHost` asks it before a component builds. Verify: `AStatelessComponentThatLoads_KeepsWhatItLoaded_WhenItsPageBuildsAgain` fails without it
- [x] 1.5 `Uncarried`: a value the page's data cannot carry stays with its instance. Verify: `UncarriedTests` holds the answer to the server's own writer, and `AHandlerAComponentKeepsInWhatItMakes_RunsOnTheComponentOnThePage` fails when it lands
- [x] 1.6 `ToldByWhatItHoldsAttribute` on the SDK's classes that are what they hold, and `ContentShape` tells a query by its items. Verify: `CatalogContentTextTests` makes every node of the catalog twice and names one that has two texts
- [x] 1.7 The manifest says its assembly was read, so a component it names nothing of carries nothing. Verify: `ComponentFieldsTests` compiles an app over a library, with the generator and without it

## 2. Proof

- [x] 2.1 The suites of `eQuantic.UI.Testing`, `eQuantic.UI.Web`, `eQuantic.UI.Server` and `eQuantic.UI.Compiler`, which share the rounds and the rule. Verify: they pass whole on a Linux runner, and on Linux and Windows in CI
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2726
- [x] 2.3 The wiki's Testing page, in its five languages, and the entry of 0.3.0-preview.3 in Upgrading, on the branch of the same name
- [x] 2.4 The company site: `src/` on its `origin/main` names no tester
