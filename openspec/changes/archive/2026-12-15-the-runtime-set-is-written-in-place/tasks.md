# Tasks

## 1. Measured

- [x] 1.1 Two builds of the Server with nothing changed. Verify: the same 622 files, the same bytes but `runtime.meta.json`, and every file written again
- [x] 1.2 Hot reload's start, `dotnet msbuild -t:_EQuanticCompilerArguments` on the dashboard. Verify: it builds the Server, and the set is written again

## 2. Fixed

- [x] 2.1 `RuntimeSetBuild` builds the set in the scratch folder and mirrors it into the served one. Verify: hot reload's start with nothing changed writes no file of it
- [x] 2.2 The metafile in canonical order. Verify: two builds write the same metafile, and `TheMetafile_SaysWhatBunsSays_WithEveryObjectsMembersInOrderOfTheirNames` fails with the metafile as bun wrote it and with its arrays sorted too
- [x] 2.3 `RuntimeSetIsWrittenInPlaceTests`. Verify: it fails with main's `RuntimeSetBuild` and passes with this one

## 3. Proof

- [x] 3.1 The served set built by this eqc against main's. Verify: the same files and bytes, the metafile apart
- [x] 3.2 The runtime set's suites: the set, the budgets, the change growth, the served map

## 4. Documentation

- [x] 4.1 One ledger entry under `docs/ledger/` citing #2416
- [x] 4.2 `RuntimeSetOptions` says the served folder is written file by file, no longer emptied first
