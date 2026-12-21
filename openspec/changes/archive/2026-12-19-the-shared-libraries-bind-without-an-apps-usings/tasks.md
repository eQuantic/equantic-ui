# Tasks

## 1. The libraries

- [x] 1.1 Implicit usings off in Components, Charts and Spreadsheets, and each file's usings stated. Verify: the three build with no error and no warning
- [x] 1.2 Implicit usings off in the twelve icon packs. Verify: their catalogs bind with no global using

## 2. Proof

- [x] 2.1 `TheSharedLibrariesBindWithoutAnAppsUsingsTests` compiles every such source with no global using. Verify: it fails on main's sources (CS0246 on `Action<>` in `UI.cs`) and passes with the fix
- [x] 2.2 A web app with `ImplicitUsings` off built through the SDK. Verify: EQ2004 in `Spreadsheet.cs` and `StatusBar.cs` on main, a build with the fix
- [x] 2.3 The ledger entry under `docs/ledger/`, citing #2520
