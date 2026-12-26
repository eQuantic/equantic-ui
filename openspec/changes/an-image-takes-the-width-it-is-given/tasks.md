# Tasks

Issue #682, slice 10 of feature #2451. One pull request, 8 points (design.md, Open 7). The groups land in
this order: the measurements first, the vocabulary before the realizers, a realizer's C# with its
TypeScript twin in the same group. Groups 7 and 8 depend on group 2 alone. Every build and suite runs
through the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`, and every group ends with
the check that proves it against the real thing.

## 1. What the design did not measure, measured before anything is written

- [x] 1.1 In WebKit (Safari on a Mac, or Playwright's WebKit): the cases of design.md's "Measured" table,
      and above all `height: fit-content` and `width: fit-content` on an `<img>` with an `aspect-ratio` in a
      stretching row and column, and `contain: size` on an `<img>` whose two sizes are `100%`. Record the
      numbers in design.md. If one fails there, take the fallback design.md's Risks names (the line's
      lowering writes `align-self: flex-start` on an item whose cross size its aspect decides) and say so
      in the pull request. Measured with Playwright's WebKit 26.0 on a Linux runner: the `fit-content` and
      `contain: size` cases, which hold as in Chromium and Firefox, so no fallback; the other rows of the table
      were not run there
- [x] 1.2 That `object-fit: cover` and `contain` still fit the picture under `contain: size`: a 1200 by 900
      picture with a marked centre and corners in a 600 by 400 box, read back by pixel in Chromium, Firefox
      and WebKit (measured in all three: design.md)
- [x] 1.3 The same cases with `min-height: 0` beside `height: 100%` and an `aspect-ratio` in a column that
      takes its height from its content (design.md measured it in a block: 600 by 750)
- [x] 1.4 On Photon, read then driven: whether `CoreGraphicsImageLoader` and `WicImageLoader` apply a
      JPEG's orientation (a fixture with orientation 6), and the filter an image's texture is sampled with.
      A loader that draws the photograph turned, or a picture sampled by its nearest pixel, is filed as a
      bug under #2451 with the fixture, never fixed here in silence
- [x] 1.5 Verify: design.md's "Measured" and "Not measured" say what these found, each with its browser or
      shell and its version

## 2. The vocabulary (`eQuantic.UI.Primitives`, `eQuantic.UI.Components`)

- [x] 2.1 `ImageSource` (`Nodes/ImageSource.cs`), a sealed record: `Location`, `Width`, `Height`, `Aspect`;
      a constructor that refuses a null location, a negative or non-finite size and one size without the
      other; the conversion from `string?`, marked `[ConversionPassesThrough]` and
      `[return: NotNullIfNotNull]`
- [x] 2.2 `Image`: the constructor of design.md's decision 1 (one constructor, `aspectRatio` last),
      `Width` and `Height` as `SizeValue`, `Source` and `DarkSource` as `ImageSource`, `AspectRatio`,
      `Aspect`, `HeightAt(float)` and `WidthAt(float)`, and the refusals of decisions 1, 4 and 5 with the
      words the twin will repeat. `ImageFit` moves to a file of its own, and `Image.cs` leaves the
      one-type-per-file list (a removal, `EQ_UPDATE_ONE_TYPE_BASELINE=1`)
- [x] 2.3 The `Image` factory (`UI.cs`) mirrors the constructor parameter for parameter; `Avatar`'s
      `imageSource` takes an `ImageSource?`; `MarkdownParser`'s comment says why an image stays a link
- [x] 2.4 `./scripts/public-api.sh update`, read line by line: the `*REMOVED*` lines are the constructor,
      `Width`, `Height`, `Source`, `DarkSource`, the factory and `Avatar`'s, and nothing else
- [x] 2.5 Verify: a theory over the four rows of the box table and the two rules under it; every refusal by
      its exception, its parameter and its words; `Image("/a.png", 320, 200, ImageFit.Contain, "label")`
      compiles and answers 320 by 200; `VocabularyConfigShapeTests`, `TextMediaAndStatusTakeEveryKnobTests`
      and `StyleCoverageTests`' enumeration name the new members. Each test fails with the height derived
      by multiplying, and with the refusal removed

## 3. The twin of the vocabulary (`eQuantic.UI.Runtime`)

- [x] 3.1 `ImageSource` in `shared/value-types.ts` (`location`, `width`, `height`, `aspect`,
      `static from(string | ImageSource | null)` for a twin's construction and `fromString` for the
      conversion written anywhere else, #2425), and `Image` in `shared/vocabulary.ts` with the C#
      constructor's order, its box helpers and its refusals word for word (`utils/guards.ts`; a new guard
      there for `ArgumentException` with a parameter if none is exported). `shared/nodes.ts`'s `ImageNode`
      follows
- [x] 3.2 The transpiled twins regenerate (`UI$image`, `Avatar`), their diff read: the factory gains
      `aspectRatio` before `key` and nothing else moves
- [x] 3.3 Verify: `VocabularyRefusalConformanceTests` and `VocabularyTwinMembersConformanceTests` execute
      the box table and every refusal on both sides; a page built in the browser with
      `Image(url, SizeValue.Fill)` throws what the server throws; `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`

## 4. The web realizer and its twin

- [x] 4.1 `WebLoweringVisitor.Graphics.cs`: one function answers an image's box declarations (design.md,
      decision 6's table), used by `LowerImage` and by `Framed`; every image a block; `min-width: 0` and
      `min-height: 0` on an axis that fills; `Rigid`; `fit-content` on the derived axis; `contain: size`
      where both sizes are given, one is not a number and no aspect is known; the frame a block; `Fills`
      answers an image's fill on each axis; `HtmlStyle` gains what it lacks to say it
- [x] 4.2 `shared/lowering/graphics.ts` (`lowerImage`) writes the same declarations in the same order, and
      the browser's `fills` answers an image as the C# does
      (`TheBrowsersFills_WalksEveryTransparentWrapper`)
- [x] 4.3 `ImageRealizerTests` and the component parity fixture: each row of the table, a dark pair, a
      zoomed filling image, an image of two numbers. The fixture and the transpiled pins regenerate
      (`EQ_UPDATE_TRANSPILED=1`), their diff read: `display: block` and `flex-shrink: 0` on images already
      there, and nothing else
- [x] 4.4 Verify, in real browsers: an e2e spec (`tests/e2e`, Chromium and Firefox) over the sample screen
      of group 9 lays each case out with the picture's response held, reads the rectangles, releases the
      response and reads them again: nothing moved. It fails with `aspect-ratio: auto …`, with `height:
      auto` on the derived axis in a stretching row, and without `min-width: 0` in Chromium

## 5. Photon (`eQuantic.UI.Native.Framework`, `eQuantic.UI.Native.Components`)

- [x] 5.1 `MeasureVisitor.Visit(Image)`, `MinContentWidth` and `DeclaredSizeKind` as design.md's decision 7
      says; `EmitImage` reads `Source.Location` and `DarkSource?.Location`, and nothing else of the emit changes
- [x] 5.2 `ImageRenderTests`: the four rows of the box table, a fill in a column, in a row beside a fixed
      sibling, in a scroll view on each axis, in a line that stretches, a filling image with no loader (the
      placeholder in the aspect's box), and that the measure asks no loader
- [x] 5.3 Verify: the boxes Photon lays out for the sample screen's tree are the rectangles the browsers
      measured in 4.4, case by case, within half a dp; the desktop sample's frame of group 9 on the
      Reference backend, its pixels asserted beside the golden

## 6. The email realizer

- [x] 6.1 `EmailVisitor.Visit(Image)`: a size left out is derived and written in px; a fill or the window
      is refused with `NotSupportedException` naming the source; two numbers write what they wrote
- [x] 6.2 Verify: `EmailRealizerTests` holds the three scenarios of the `email-realizer` delta, and the
      message of a logo at a width, opened as a file in a browser, lays the logo out at 132 by 35 before
      its picture arrives

## 7. The analyzer: EQ3109

- [x] 7.1 The rule in the analyzer both generators carry, beside EQ3106's: a `string` constant handed to
      `source` of `Image`'s constructor or of a factory that mirrors it, a size left out (or
      `SizeValue.Hug`), and no `aspectRatio` (or a constant 0). Read from the bound call, so named arguments
      and a constant declared elsewhere are seen
- [x] 7.2 Its row in `docs/DIAGNOSTICS.md` (the family becomes EQ3101 to EQ3109) and in the wiki's
      Diagnostics page, in the five languages
- [ ] 7.3 Verify: the analyzers' suite holds the four scenarios of the `build-analyzers` delta, both SDKs;
      `DiagnosticsDocumentedTests`; a sample that writes `Image("/x.png", SizeValue.Fill)` fails its build
      with EQ3109 naming the line, and the editor underlines it. The analyzers' suites and
      `DiagnosticsDocumentedTests` pass; a sample's failing build and the editor were not driven

## 8. The catalog: the build reads each picture's header

- [x] 8.1 The header reader in eqicon (`eQuantic.UI.Native.Build`), plain C#, one type per format behind
      one question ("what size does this file state, as displayed?"): PNG, GIF, JPEG with its EXIF
      orientation, WebP (`VP8`, `VP8L`, `VP8X`), AVIF (`pitm`, `ipma`, `ispe`, `irot`; a `clap` is not
      read) and SVG (absolute `width` and `height`, else the `viewBox`); 16 MB at most per header
- [x] 8.2 `ImageCatalog`, written with `CodeWriter` as `VectorCatalog` is, and the member-name rule
      extracted so that both catalogs call one (`NoRepeatedCodeTests`), a first folder that says the catalog's own
      name left out, with the requirement of `openspec/specs/vector-catalog` restated in a delta of this change; the `images` command; EQ4016, a
      warning in MSBuild's canonical form, for a file with no size it can read, with its row in
      `docs/DIAGNOSTICS.md` and the wiki
- [x] 8.3 `Sdk.targets`: `EqImagesNamespace`, `_EqImageInputs` and `EqImages`, beside and
      shaped as `_EqVectorInputs` and `EqVectors` (the set's record, `Inputs`/`Outputs`, the `Compile` and
      `FileWrites` items added when the target is skipped too, `EqRequireIconTool`). The web root's
      `_equantic/` is left out. `developer-surface.baseline.txt` regenerates
      (`EQ_UPDATE_DEVELOPER_SURFACE=1`), its new line read
- [x] 8.4 Fixtures per format under the tool's tests, each with the size the browsers report for it: a
      test in `tests/e2e` (or a script the suite runs) loads every fixture in Chromium and Firefox and
      compares `naturalWidth` and `naturalHeight` with the reader's answer, so the list of fixtures and the
      browser cannot disagree
- [x] 8.5 Verify, through the real consumer path: a packed local feed and an app outside the tree (the
      wiki's BuildFlow recipe) with three pictures under `wwwroot`; `Images.g.cs` is written; a second
      build starts no eqicon; a picture replaced is read again; the last one deleted removes the catalog;
      a page that names a member serves an `aspect-ratio` of the file's and hydrates to the same classes

## 9. The screens that prove it, and the documentation

- [x] 9.1 The dashboard sample gains a screen with the three frames Cura's stylesheet sized (a 1080 by 1447
      photograph at 4:5 in a column capped at 540, the same at 4:3, a 960 by 717 one at 4:3 inside a card
      of a wrapping row), a logo at a height in a default column, a dark pair, a zoomed filling
      photograph and a filling image in a row that stretches, each from `Images`; the desktop sample's
      Studio gains the same frames with their sizes stated in C#. `assets/readme/captures.json` is followed
      if a captured screen changed
- [x] 9.2 The wiki, on a branch named as the pull request's: the Image page gains "Sized by layout" under
      the next release's version mark, in the five languages, the older sections left as they are; Upgrading
      gains its entry (reading `image.Width.Value` and `image.Source.Location`; an image is a block and a
      fixed one is rigid); Diagnostics gains EQ3109 and EQ4016
- [x] 9.3 One ledger entry under `docs/ledger/`, citing #682; the served runtime's delta under
      `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`, with what it bought
- [x] 9.4 `docs/PRIOR-ART.md` gains an "Images" area with the files design.md read, and
      `docs/FLUTTER-PARITY.md` rows for `Image` (DIFFERENT: the box is known before the decode),
      `AspectRatio` (SAME for an image and a box) and `ResizeImage` (GAP, naming the issue of design.md's
      Open 4), held by `FlutterParityPinTests`; the plan
      (`docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`) says in slice 10's rows
      what was delivered, `ImageSource` and the catalog included, and `docs/design-systems/README.md` its
      state
- [x] 9.5 The company site (`../equantic-web`, `origin/main`, `src/`) is searched for `Image(`, "fixed
      width and height" and the Image page's claims, and the pull request's body says what was found. Its
      calls give two numbers and keep compiling
- [x] 9.6 The follow-ups are issues, never started here: a picture under `Assets/` on both SDKs (#3069),
      `Markdown`'s `imageBuilder` (#3070), a decode at the box's size (#3071), a filling width in a parent
      sized by its content (#3074) and a module per member for a catalog (#3075) under #2451, and two defects of Photon met on the way, the orientation a
      photograph states (#3072) and the filter (#3073). The optimizer's `srcset` is #683's
- [ ] 9.7 Verify: `./scripts/check-openspec.sh`; `WikiVersionMarkTests`, `DocsSnippetTests` and
      `WikiClaimsCompile` against the wiki branch (`EQ_WIKI_DIR`); the sample's screen opened in Chromium
      and Firefox at three widths, and the desktop sample's on macOS, each looked at; then
      `openspec archive an-image-takes-the-width-it-is-given --yes` before the merge. Cura's three rules go
      in Cura's own pull request once the release is on nuget.org: the issue's last line is checked there
