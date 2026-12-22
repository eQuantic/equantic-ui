# Tasks

## 1. The glyph

- [ ] 1.1 The initializer of a glyph a library names is read from the app's compilation. Verify: `AGlyphALibraryNamesTests.ALibrarysGlyph_IsInlinedAsTheAppsAre` and `AGlyphNamedByALibrarysFunction_IsInlined` fail without it, on the module naming `LucideIcons`
- [ ] 1.2 A glyph of a pack that is not the SDK's passes the fence on a package's statics, and nothing else of the pack does. Verify: `AGlyphOrAConstantOfAnotherPack_IsItsData` fails with the fence as it was, and `AnotherMemberOfAPack_IsRefused` with the packs' sources in the library's compilation
- [ ] 1.3 A constant a glyph's value names is its value, and a glyph the pack computes is refused. Verify: `AGlyphOrAConstantOfAnotherPack_IsItsData` fails on `Nod` with the constant left to its class, and `AnotherMemberOfAPack_IsRefused` on `Turn` without the rule
- [ ] 1.4 An edit to a pack compiles again what a library read from it, and a save of the page compiles nothing of the library. Verify: `AnEditToAPack_ReachesTheLibraryThatNamesItsGlyph` fails when the read of the pack's file is not noted

## 2. Proof

- [ ] 2.1 The page is bundled and built in bun, and draws the pack's paths, with the app naming the pack and without. Verify: `AGlyphALibraryNamesConformanceTests` fails without 1.1, with the `ReferenceError`
- [ ] 2.2 `samples/SharedLibrary` with a glyph in the library's component, built through the SDK. Verify: no module of its bundle names `LucideIcons`
- [ ] 2.3 The wiki's BuildFlow page in its five languages, and the ledger entry under `docs/ledger/`, citing #2594
