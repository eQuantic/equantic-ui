## 1. A save keeps what a referenced project compiled (#2224)

- [x] 1.1 `AppBuild` keeps each referenced type's compile beside the app's files' (`_typeCompiles`), takes one as it is when the save changed bodies alone, the compile succeeded and what it read is not what changed, and carries the referenced modules' scans from the build before; verify "A page that reaches no referenced type" with `AWarmBuildKeepsWhatAReferencedProjectCompiledTests`, failing with the reuse off
- [x] 1.2 The container's registrations are fingerprinted, and a change to them compiles every file and every referenced type again; verify "A registration changed inside a body", failing without the fingerprint (`'singleton'` left in the module)
- [x] 1.3 The cost tests hold the property: a save of a page that reaches no referenced type costs at most three times the same save without the package, plus 30 ms, and compiles no referenced type (`TheFormulaPackageHasACostTests`, `ASourcePackageHasACostTests`); the records move from 1011 to 59 ms and from 885 to 78 ms
- [x] 1.4 The dashboard references the formula package again; its edit-to-view measured with the `samples` job's command under the budget (fastest warm save 463 ms, median 529, against a ceiling of 1500; 968 ms before, and 2044 on the macOS runner)
- [ ] 1.5 The full local suites, one at a time under the locks; OpenSpec validates strictly
- [ ] 1.6 Archive this change before the pull request merges
