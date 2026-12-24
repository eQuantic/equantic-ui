# Tasks

## 1. The rule

- [x] 1.1 `HandedValues` and `ContentText` in `eQuantic.UI.Web`: what a component was handed, read off its type and told by what it holds. Verify: `LoadedDataTests` fails with any one of the exceptions taken out (a time, a focus node, a handler, a list filled in place)
- [x] 1.2 `LoadedClaim` and `LoadedData`: whose the data is once the page changes. Verify: `LoadedDataTests` fails with the place alone deciding and with the arguments alone deciding
- [x] 1.3 `ServerDataRounds` leaves it on a live host once a page settles, and `MarkupHost` asks it before a component builds. Verify: `AStatelessComponentThatLoads_KeepsWhatItLoaded_WhenItsPageBuildsAgain` fails without it

## 2. Proof

- [ ] 2.1 The suites of `eQuantic.UI.Testing`, `eQuantic.UI.Web` and `eQuantic.UI.Server`, which share the rounds, on Linux and on Windows. Verify: they pass in CI
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2726
- [x] 2.3 The wiki's Testing page, in its five languages, and the entry of 0.3.0-preview.3 in Upgrading, on the branch of the same name
- [x] 2.4 The company site: `src/` on its `origin/main` names no tester
