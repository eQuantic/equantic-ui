# Tasks

## 1. The binding

- [x] 1.1 The parser asks the provider for the file's tree, and gets the build's own where the text and the path match
- [x] 1.2 The provider binds that tree in the compilation that holds it, the app's or the referenced project's
- [x] 1.3 The build names every file by its full path
- [x] 1.4 The build counts the compilations it had to make
- [x] 1.5 The libraries' files the walk holds and the app's compilation does not are bound in one compilation
- [x] 1.6 That compilation keeps the assemblies built from those files out of a name's sight

## 2. Proof

- [x] 2.1 No compilation is made by a cold build, by one after a save, or by a folder handed by another spelling
- [x] 2.2 An editor's buffer and another spelling of a path keep the tree and the binding they had
- [x] 2.3 A save compiles every file whose module takes an answer another one kept
- [x] 2.4 Each wrong version of the change fails a test
- [x] 2.5 A build handed a library's directory beside the app's makes no compilation for its files, cold or after a save
- [x] 2.6 The two web samples are written the same, file by file, by both versions
- [x] 2.7 An extension method of a library handed with its assembly is called as its source declares it

## 3. Documentation

- [x] 3.1 One entry under `docs/ledger/`
