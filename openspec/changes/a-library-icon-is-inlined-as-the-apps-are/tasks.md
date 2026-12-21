# Tasks

## 1. The compilations

- [ ] 1.1 Each referenced project's compilation holds the packs' sources, parsed once and shared with the app's. Verify: `AGlyphALibraryNamesTests.ALibrarysGlyph_IsInlinedAsTheAppsAre` fails with the sources in the app's compilation alone, on the module naming `LucideIcons`
- [ ] 1.2 A warm build passes over a pack's tree in a project's compilation, and loads cold when the pack changed. Verify: `ASaveOfThePage_StaysWarm_WhenALibrarysCompilationHoldsAPack` fails without the first half and `AnEditToAPack_ReachesTheLibraryThatNamesItsGlyph` without the second

## 2. Proof

- [ ] 2.1 The page is bundled and built in bun, and draws the pack's paths, with the app naming the pack and without. Verify: `AGlyphALibraryNamesConformanceTests` fails on main's compilations with the `ReferenceError`
- [ ] 2.2 `samples/SharedLibrary` with a glyph in the library's component, built through the SDK. Verify: no module of its bundle names `LucideIcons`
- [ ] 2.3 The wiki's BuildFlow page in its five languages, and the ledger entry under `docs/ledger/`, citing #2594
