# Tasks

The order is the dependency: what is measured (1) before what is written, the vocabulary (2) and the wire (3)
before the realizers (4, 5, 7), each realizer's C# with its TypeScript twin, the engine before the emitter. Group 6
was the cut line of the design's open question 1 and is #2611's own change. Group 8 needs #2568 on `main`. Each group ends with
the check that proves it against the real thing, and every fix is proved both ways (`docs/PROVING.md`): the test
fails without it, and with the most plausible wrong one.

## 1. Measure the start, before anything is written

- [x] 1.1 In the browsers the e2e drives: the image form of a gradient between two corners (the design's D13) on a
      400 by 240 and a 240 by 400 box. Write the readings beside Chrome 159's (188 and 68; 68 and 187). A browser
      that draws another picture is a ladder line with its reading, never a silent difference.
      Chromium 145 reads 188 and 68, 68 and 188; Firefox 146 reads 187 and 68, 68 and 187. Safari is not measured: no
      WebKit is installed here.
- [x] 1.2 On `main`: `Unsafe.SizeOf<BoxStyle>()`, and the bytes allocated by building 10,000 filled boxes
      (`GC.GetAllocatedBytesForCurrentThread`). The same again after group 2. If a filled box costs more than it
      did, the conversion from a `ColorToken` is where it is paid, and the design's D1 is revisited before group 4.
      576 bytes and 6,480,000 on `main` (826f8111d); 376 and 4,960,000 here.
- [ ] 1.3 Compile the tree with `Background` as a `Brush?` and nothing else changed, and list what does not compile:
      the sites that hand a `ColorToken?`, and the code that reads a `Background` as a token (`EmitVisitor.Chrome.cs`,
      `EmitVisitor.Media.cs`, `WebLoweringVisitor.Graphics.cs` are known). That list is groups 2, 4 and 5's work.
      **Superseded.** It lists what does not compile in a tree where `Background` is a `Brush?` and nothing else
      has moved, to size groups 2, 4 and 5. Those groups landed together, so that tree no longer exists and cannot be
      built from this branch; the compiler listed every such site as each was changed.
- [ ] 1.5 Check: the three measurements replace the design's "Not measured" lines they answer.
      **Superseded.** One of its three measurements is 1.3's list, which was never taken and can no longer be. The other
      two are written in the design where its "Not measured" lines stood (1.1 and 1.2).

## 2. The vocabulary (`eQuantic.UI.Primitives`), each type with its twin in `shared/vocabulary.ts`

- [x] 2.1 `Brush`, closed as `Pattern` is; `BrushKind`; `IBrushVisitor<TState, TResult>`; `SolidBrush`; `Area` and
      `ClipTo` on `Brush`; `Colors`, `WithColors`, `WithOpacity`; the two conversions from a token, passing through
      on the twin (`[ConversionPassesThrough]`).
- [x] 2.2 `GradientStop`, the abstract `Gradient` (`Stops`, `Resolved`), `GradientLine` and its three forms,
      `GradientDirection`'s four appended values, `LinearGradient`, `RadialGradient`. No `Via`, no constructor kept
      for the old shape. `RadialExtent`'s four circles and its radii on a box, with `RadialOpacityGradient` reading
      them there.
- [x] 2.3 `Pattern` under `Brush`. `IPatternVisitor`, `PatternKind` and `Pattern.PatternKind` go.
- [x] 2.4 `LayeredBrush` and `Brush.Layered`: flattened, an empty list refused.
- [x] 2.5 `BoxStyle.Background`, `StyleDiff.Background` and `FlexNode.Background` take a `Brush?`; `BoxStyle.Gradient`,
      `.Glow`, `.Patterns` and `StyleDiff.Gradient` go; `StyleDiff.IsEmpty` follows. `BoxStyle.Collapsed` refuses a
      `Background` that is not solid. A `Vector`'s hover refuses one too. `Text` takes `Gradient? gradient`.
- [x] 2.6 `Gradient.ColorAt` and `Gradient.Sampled`, `[ServerOnly]`, for sRGB and a straight mix between stops.
- [x] 2.7 Tests: CSS Images 4's fix-up example; equality by content; every refusal by its parameter; no type
      outside the assembly derives from the set; and, by reflection over every kind, `WithColors(Colors)` is the
      brush itself and a kind that leaves a colour out of `Colors` fails.
- [x] 2.8 `PublicAPI.Unshipped.txt`, `EnumValueAbiTests`, the generated enums (`enums.generated.ts`), one type a
      file.
- [ ] 2.9 Check: the vocabulary's tests are green; a component that writes `Background = theme.Surface` transpiles
      to the module it transpiled to (`EQ_UPDATE_TRANSPILED=1` moves no pin of a colour fill); and the tree's
      remaining build errors are all a realizer's missing `Visit`, which is the list of work that follows.
      **Superseded.** It asks the state of the tree between groups 2 and 4, where the only errors left were a
      realizer's missing `Visit`. That tree no longer exists. What it guarded still holds by the suites: a component
      that writes `Background = theme.Surface` is pinned by `SharedComponentTranspilationTests`.

## 3. The wire (`src/eQuantic.UI.Server/Json/EqJson.cs`, `HydrationSpec.cs`, `utils/hydrate.ts`)

- [x] 3.1 `EqJson` writes a value declared as a closed hierarchy of the vocabulary as the kind it holds, and a list
      of them element by element: one resolver modifier, the hierarchies discovered from the assembly. A solid
      crosses as its token.
- [x] 3.2 The twin revives a brush by `brushKind` (`$kindOf`), a bare token as a solid.
- [x] 3.3 A crossing test: each kind, and a layered brush of every other kind, written and read back in the browser's
      twin, lowered there to the server's bytes. `TwinForm.Losses` finds none under `Background`.
- [x] 3.4 The web's baseline loses `BoxStyle.Patterns.*`. #2558 closes with the pull request.
- [x] 3.5 Check: a served page whose state holds one brush of each kind hydrates with every member. It fails
      without 3.1, and with the wrong fix that writes the kind for a list's elements alone (a single `Background`
      then still crosses as the base).
      `tests/e2e/tests/brushes.spec.ts`, Chromium and Firefox. It fails with the kind taken from the state. A drawing's
      artwork arrives with every value and its shapes as plain data, not the vocabulary's twins (`VectorDrawing` names no
      hydration spec, on `main` too), so the page compares it shape by shape.

## 4. The web (`eQuantic.UI.Web`) and its twin (`shared/lowering/styles.ts`), byte for byte

- [x] 4.1 `BrushLayers`, an `IBrushVisitor`, in place of `PatternLayers`; `BackgroundLayers` built from a brush, its
      lists reversed. `TokenCss.Gradient` and `.Glow` go.
- [x] 4.2 A solid: `background-color` at the bottom, an image of one colour elsewhere.
- [x] 4.3 A linear gradient by angle and by direction, a radial one with its circle and its extents, any number of
      stops as written. Two points on one axis as a side with rescaled offsets; on a diagonal, the image form, its
      stops `Sampled`, varying by mode and contrast through the custom properties a tile uses (as many legs as
      #2480 has landed).
- [x] 4.4 Each layer's origin and clip from `Area` and `ClipTo`; a gradient's origin as the border box when the box
      draws a border; the bottom colour's clip.
- [x] 4.5 A state's rule writes the whole fill, and `background-image: none` when it has no image layer. A solid to
      a solid still glides. `PaintsNothing` reads `Background` alone.
- [x] 4.6 A `FlexNode`'s fill and a text's gradient through the same code.
- [x] 4.7 `component-parity.fixture.json` and the style coverage fixture regenerated and their diffs read: the class
      of a colour fill does not move, and only the fills that were a gradient, a glow or patterns do.
- [x] 4.8 A test that names the class a state's image tile lowers to, for #1947: a comment on #1947 says a
      source can now reach a state's rule, and whichever lands second keeps the guard over it.
- [x] 4.9 Check, in a browser from a served sample: the spec's readings for five stops on an angle, the two
      corners, the circle, a colour over a gradient and a gradient under a translucent border, each asserted. Each
      fails with its lowering removed, and the border one with the plausible wrong fix (`no-repeat` in place of the
      origin, which leaves the border's band empty).
      `tests/e2e/tests/brushes.spec.ts`, read from the server's markup with no script and again once hydrated.

## 5. Photon: the engine first, then the emitter

- [x] 5.1 The stop table (`ColorStops`, laid out as `MaskStops` is), `Paint`'s table, the uniforms and the binding
      in `Rhi.cs`. The Reference backend's C# first, then `Sdf.slang` as its transliteration, then
      `./scripts/generate-shaders.sh`. Nothing generated is edited by hand.
- [x] 5.2 Two stops in sRGB stay in the uniforms. Check here, before the emitter moves: every golden scene matches
      on the Reference backend, Metal and Vulkan as it did (`MetalParityTests`, `VulkanParityTests`, 29 scenes each).
- [x] 5.3 `BrushPainter`, an `IBrushVisitor`, in place of `PatternPainter` and of `EmitChrome`'s four blocks: the
      layers in order, each in its areas from `PatternPlacement`, a solid and a gradient clipped to `ClipTo`.
- [x] 5.4 The three lines (the internal `GradientLine` helper renamed), the radial radii from `RadialExtent`, a
      `FlexNode`'s fill, a glyph run's gradient from the table.
- [x] 5.5 A cache of a gradient's table by gradient, mode and contrast, as `OpacityStopCache` is.
- [x] 5.6 States: a diff's fill in place of the box's; a solid glides on the colour clock and any other change
      swaps at once.
- [x] 5.7 `AGradientRunsAsTheBrowserDrawsItTests` gains, each on the Reference backend, Metal and Vulkan with
      Chromium 159's readings: five stops on 30 degrees, a hard step, three stops through transparent, the circle
      of the closest side, between two corners on a wide and a tall box, and a thousand hard steps in one fill.
      Photon's baseline loses its twelve `Via` lines.
- [ ] 5.8 Measure 480 boxes with a fill of four layers on Metal, and again once #2608 (the engine's scissor) is on
      `main`; the ledger entry holds both numbers.
      First number, on an M4 Pro (480 boxes of four layers, 6,241 commands): 1.02 ms to build the display list, 95 ms to
      render and read back. Unticked for the second, which waits for #2608.
- [ ] 5.9 Check: the suites of 5.2 and 5.7 green on the three backends (Vulkan through MoltenVK here). The five-stop
      test fails on all three with the table read as its first and last stop, and the hard step fails with the
      plausible wrong fix that reads the table through a sampler.

## 6. A turn, a spread, a space, a midpoint

Not this change: #2611's, with its own tasks.

## 7. Email (`eQuantic.UI.Email`)

- [x] 7.1 The cell draws its brush through `IBrushVisitor`: a solid as today; a gradient as its mean colour and,
      over it, the function with its `Sampled` stops; a layered brush as its lowest colour and its topmost
      gradient; a pattern as nothing.
- [x] 7.2 The email's baseline loses its three `fence #2528` lines. The tile kinds, and `Area` and `ClipTo`, stand
      as `fence #2556`; a gradient's client support is the ladder of the design's D15.
- [x] 7.3 Check: the email's `StyleCoverageTests`; it names a gradient's stop when the `background-image` is not
      written, and a message with a grid renders without throwing.
      The suite leaves a gradient's mean colour out of what it compares, so a message with no image names
      `LinearGradient.Stops[].Color` and `.Offset`.

## 8. The part look (after #2568 is on `main`)

- [x] 8.1 `ThemeBrush`: the four conversions, `Of`, `Resolve`, `WithOpacity`, equality by content; its twin in
      `shared/theme-slots.ts`.
- [x] 8.2 `PartStyle.Background` and `PartDiff.Background` take it; `ApplyTo` resolves it and dims it.
- [x] 8.3 `PartStyleMirrorTests` holds a `Brush` to a `ThemeBrush` and its baseline loses the `later` lines of
      `Gradient`, `Glow` and `Patterns`. `ThemeBridge.SlotValue` gains the form.
      `NoShippedThemesSlot_CopiesOneOfItsRoles` reads a slot brush's colours. The census (#2567) reads a fill a
      component writes as one look.
- [x] 8.4 Check: the theme's JSON for every slot written before is byte for byte what it was; a gradient of two
      roles under a theme that wraps another follows the wrapping theme, on the web and on Photon.
      `theme-bridge.photon.json` is unchanged; `ThemeBrushTests` on the web and
      `AThemesGradientFollowsTheThemeAroundItTests` on Photon.

## 9. The suite, and the migration

- [x] 9.1 `StyleSurface`: a kind that holds its own set is asked about once and not descended; a stage for a
      `FlexNode`'s own members; a sample for every new type (`StyleSample` fails by name without one).
- [ ] 9.2 Migrate `src` and `samples` by the proposal's table: 16 `Gradient =`, 15 `Patterns =`, and the gradient
      texts. A sample whose screen is a README picture is captured again (`./scripts/capture-readme.sh`), looked
      at, and only then recorded.
- [ ] 9.3 Check, through the build lock, one suite at a time: `eQuantic.UI.Web.Tests`, the compiler's conformance
      suite, `eQuantic.UI.Native.Engine.Tests`, `eQuantic.UI.Email.Tests`, and `dotnet build
      src/eQuantic.UI.Runtime -t:TestRuntime`.

## 10. Documentation, and the archive

- [x] 10.1 The wiki's `Styling` and `Upgrading` pages, and `Icons` where it shows a pattern, in the five
      languages, on a branch of the wiki named as this one is, under the version mark of the release this ships in.
- [x] 10.2 `docs/FLUTTER-PARITY.md` (the row for `DecorationImage`, and one for `Gradient` and `BoxDecoration`),
      `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md` (slice 3 as built, and each gap of
      the design as the slice it proposes), `.github/instructions/vocabulary.instructions.md` (a kind arrives with
      every realizer's `Visit` and its `Colors`), and one ledger entry as a file under `docs/ledger/`. The served
      runtime's budget is recorded again.
- [x] 10.3 The company site (`../equantic-web`): search it for what this alters. It writes `Gradient =` 93 times,
      `Glow =` 31 and `Patterns =` 13, which its own pull request migrates when it takes this version.
- [x] 10.4 Before the archive: if #712's or #2482's change has been archived, restate `interaction-states`' "A hover
      applies every member of its diff on every target" and "A collapsed look interpolates or is refused" from the
      spec as it then is. Then `./scripts/check-openspec.sh`, and `openspec archive a-fill-is-a-brush --yes`.
- [x] 10.5 Check: `./scripts/check-openspec.sh` is green after the archive, and the docs guards read the wiki
      branch (`EQ_WIKI_DIR` at a worktree of it).

## What this change closed without

Left unticked above, each for what it lacks: 1.3, 1.5 and 2.9 are superseded; Photon's second measurement waits for
#2608 (5.8); the hard step against a table read through a sampler (5.9); the README's Wallet pictures (9.2), whose
source moved with the sample's one line; and the whole suites (9.3), where the classes the change reaches ran and CI
runs the rest.
