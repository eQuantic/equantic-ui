# Tasks

## 1. The binding

- [x] 1.1 The parser asks the provider for the file's tree, and gets the build's own where the text and the path match
- [x] 1.2 The provider binds that tree in the compilation that holds it, the app's or the referenced project's
- [x] 1.3 The build names every file by its full path
- [x] 1.4 The build counts the compilations it had to make

## 2. The libraries

- [x] 2.1 eqc takes one source folder, the app's
- [x] 2.2 `eQuantic.UI.Components` ships its strings, and neither it nor the charts nor the spreadsheets ship a source
- [x] 2.3 The SDK hands the folder of the strings, from the package and from the source tree
- [x] 2.4 The catalogues carry the library's strings whole, with nothing of the library compiled
- [x] 2.5 A folder that holds no strings fails the build

## 3. Proof

- [x] 3.1 No compilation is made by a cold build, by one after a save, or by a folder handed by another spelling
- [x] 3.2 An editor's buffer and another spelling of a path keep the tree and the binding they had
- [x] 3.3 A save compiles every file whose module takes an answer another one kept
- [x] 3.4 An app's catalogues hold the library's strings, key for key and culture for culture, with text of its own and without
- [x] 3.5 A build of an app compiles the app's files alone
- [x] 3.6 The web samples are served the same, file by file, by both versions, and the TypeScript behind them loses only an
      import that nothing read
- [x] 3.7 Each wrong version of the change fails a test

## 4. Documentation

- [x] 4.1 `CLAUDE.md`, the shared components' plan and the wiki's Package Architecture and Build Flow
- [x] 4.2 One entry under `docs/ledger/`
