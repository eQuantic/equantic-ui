# Tasks

The order is the dependency: what each target does today is pinned first (1), then the vocabulary (2) and the
themes (3), then each realizer with its twin (4 to 6), then the part look (7), the authors' scenes (8) and the
documentation (9). Each group ends with the check that proves it against the real thing. Read `design.md` first:
D1 is the definition every later group is held to.

Before group 5: the engine draws a command only where it can paint (design D8, the issue the report proposes). If
it is not on `main` when group 5 starts, it lands first, as its own commit of this branch, with its own two
numbers.

## 1. What each target draws today (tests only, each failing where the design says the targets differ)

- [x] 1.1 The order of a list, on both targets, in one scene: a box with `Shadows = [ring of 10 in red, ring of 20
      in blue]` (two zero-blur spreads). The pixel 5 out of the edge is asked on the web's lowering, in the
      browser suite (`tests/e2e`), and on Photon's Reference backend. Record what each answers today in the pull
      request: the design reads red on the web and blue on Photon (H20).
- [x] 1.2 The cut under the box: a box with no fill and an outer shadow of spread 10, the pixel at its centre, on
      both. Today the browser answers the page and Photon the shadow.
- [x] 1.3 The corner of a spread: a square box, a spread of 10, the pixel 9 along the diagonal out of its corner.
      Today the browser answers the shadow and Photon the page.
- [x] 1.4 The falloff: `tests/eQuantic.UI.Native.Engine.Tests`, a test that blurs the rounded rectangle's coverage
      numerically (a separable Gaussian of σ = blur/2 at four samples a pixel) and compares `Sdf.ShadowCoverage`
      at every pixel, for radii 0, 4, 12 and 24 and blurs 2, 4, 8, 16 and 32, with a bound of 0.02. Today it fails
      at every one (design, "Measured").
- [x] 1.5 Check: the four tests fail for the reason each names. Shown on the finished code instead of on this commit, one
      wrong version at a time on a runner: the horizontal offset dropped, an outer shadow not cut under its box, a corner
      grown by the spread alone, and four rows of the blurred shape in place of eight. Each fails its own test.

## 2. The vocabulary (`src/eQuantic.UI.Primitives`)

- [x] 2.1 `ShadowSpec(OffsetX, OffsetY, Blur, Spread, Color)` with `Inner`, its documentation the definition of
      design D1, in the vocabulary's words. `IsNone` reads both offsets.
- [x] 2.2 `IAppTheme.Elevation` and `OverriddenTheme.Elevation` answer `IReadOnlyList<ShadowSpec>`.
- [x] 2.3 `BoxStyle.Shadow` and `BoxStyle.InsetHighlight` go. `BoxStyle.Shadows` and `StyleDiff.Shadows` refuse a
      shadow of negative blur, or a blur that is not a number, where they are written (a list of structs holds no null
      entry to refuse).
- [x] 2.4 Every call site: `rg "Shadow = |InsetHighlight = |new ShadowSpec\(|\.Elevation\("` under `src`, `samples`
      and `tests`, by the migration lines of the proposal. `CodeEditor.cs` and `CodeGoToView.cs` set
      `Shadow = theme.Elevation(2)`: each sets `Elevation = 2` where the box states no elevation of its own, and
      `Shadows = theme.Elevation(2)` where it does.
- [x] 2.5 The runtime's twins of the value (`shared/vocabulary.ts`, `shared/nodes.ts`) and the TypeScript the
      generators write. `EQ_UPDATE_TRANSPILED=1` and the component parity fixture regenerated, each diff read: it
      holds the members that moved and nothing else.
- [x] 2.6 `PublicAPI.Unshipped.txt` of the projects that moved, by `./scripts/public-api.sh update`, the diff read.
- [x] 2.7 Check: `dotnet build` of the solution, and `dotnet test tests/eQuantic.UI.Compiler.Tests` whole, through
      the host's lock.

## 3. The themes

- [x] 3.1 `PhotonTheme.Elevation`: its five values, each a list of one, allocated once. `docs/design/tokens.json`
      keeps its values and `HandoffTokenPinTests` reads a level as its list.
- [x] 3.2 `MaterialTheme.Elevation`: read Material Web's `_elevation.scss` to its end first, then state its two
      layers a level, the ambient one first, in Material's `shadow` role at the file's two opacities. A test holds
      each level's numbers to the file's, quoted beside it.
- [x] 3.3 `ThemeBridge`'s `elevations`, `DesignSystemTsGenerator` and the theme's twin carry a list a level. The
      bridge's pinned JSON is regenerated and read.
- [x] 3.4 Check: a page under each shipped theme, served and opened in a browser, shows the level's list in the
      computed `box-shadow` of a card. (Measured once, 2026-12-26, Chrome 159 on macOS: the sample's `/shadows` under
      `PhotonTheme` and, with its theme swapped for the run, `MaterialTheme`, light and dark: cards at levels 1 to 5
      mounted by the runtime and the server's card at level 3 compute each theme's list.)

## 4. The web and its twin (`src/eQuantic.UI.Web`, `src/eQuantic.UI.Runtime`)

- [x] 4.1 `TokenCss.Shadow` writes `x y blur spread colour` and `inset`. `ShadowLayer` holds both offsets.
- [x] 4.2 `ShadowList` and `StateShadowList` by design D4: the ring's slot, the outer layers (own, then the
      level's), the inner ones, and the blank outer layers a box's states need.
- [x] 4.3 The collapsed look's layers (`CollapsedLook.cs`) pair by kind, then position.
- [x] 4.4 The twin (`shadowList`, `layersOf`) writes the same strings. `ThemeStylesheet`'s elevation classes write
      a level's list.
- [x] 4.5 Check: 1.1 to 1.3 on the web; `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`; and a browser test
      that reads the computed `box-shadow` halfway through a hover that adds an outer layer ahead of an inner one,
      and finds the layer at half its size. Remove the padding and see it read the end list; put it back.

## 5. The engine (`src/eQuantic.UI.Native.Engine`, its backends)

- [x] 5.1 `Sdf.cs`: the error function, the span of a rounded rectangle on a row, and `ShadowCoverage` by design
      D5, the rectangle's closed form included. The documentation says what is normative, as the file's does now.
- [x] 5.2 The spread's corner rule in `DisplayListBuilder.ShadowRRect`, which takes both offsets, whether the
      shadow is inner, and the box's rounded rectangle (design D6). `Unsafe.SizeOf<DrawCommand>()` asserted.
- [x] 5.3 The Reference backend draws both kinds from `Sdf.cs`.
- [x] 5.4 `Sdf.slang` transliterated, `./scripts/generate-shaders.sh`, the generated files committed as written.
- [x] 5.5 `GoldenScenes` gains an outer and an inner shadow at a square and a rounded corner, a negative spread and
      a half pixel, so `MetalParityTests` and `VulkanParityTests` hold both backends to the Reference.
- [x] 5.6 Check: 1.4 passes; the Metal and Vulkan parity suites pass on this machine (MoltenVK is installed); and
      the frame times of the design's scenes are measured again on the three backends and written in the pull
      request beside the design's.

## 6. Photon (`src/eQuantic.UI.Native.Components`, `src/eQuantic.UI.Native.Framework`)

- [x] 6.1 `EmitStyledChrome` and `EmitChrome`: one list by design D2, the outer layers under the fill and the
      inner ones over every fill layer and under the border, each kind from its last to its first.
      `EmitInsetHighlight` goes.
- [x] 6.2 One glide by kind and position (design D7): `GlideChannel`, `TransitionClock`'s count of drawn shadows,
      the native collapsed look, the sortable lift's copy shadow (`PhotonHost.Sorting.cs`).
- [x] 6.3 Check: 1.1 to 1.3 on Photon; `InsetHighlightParityTests` rewritten over an inner shadow of `0 1 0 0`,
      the same pixels; the interaction suites whole; and a frame halfway through a hover from level 1 to level 3
      under `MaterialTheme`, each layer between its two values.

## 7. The part look (after #2568 is on `main`)

- [x] 7.1 `ThemeShadow`, `PartStyle.Shadows`, `PartDiff.Shadows`, `ApplyTo` and `Merge` (design D3).
- [x] 7.2 `PartStyleMirrorTests` mirrors a `ShadowSpec` as a `ThemeShadow`; the `later #2482` lines leave
      `part-style-mirror.baseline.txt`.
- [x] 7.3 The bridge's form of a `ThemeShadow` and its twin in `shared/theme-slots.ts`; `ThemeSlotsTests` walks it.
- [x] 7.4 Check: a recipe whose `Shadows` name a role, under a theme that recolours the role, draws the new colour
      on the web and on Photon.

## 8. The authors' scenes

- [x] 8.1 Polaris's button at rest and hovered, Ant Design's right drawer, Fluent's `shadow16`, Material's level 3
      and Cura's stamp, each written from the values quoted in the design, on a screen of the samples.
- [x] 8.2 One golden a scene, which both targets are compared with, as the azulejo's is, and a pixel assertion
      beside each: the rim of the button, the side the drawer casts to, the stamp's two rings. (`ShadowSceneGoldenTests`
      on Photon; `scripts/check-cross-target-goldens.cs` on macOS passes all six scenes, and refuses Photon with its
      paint order, corner rule or horizontal offset broken.)
- [x] 8.3 Check: the scenes in a browser and in a Photon window, side by side. Four of the six differ from Chrome by at
      most 4 of 255, and the other two only on the edge of a rounded corner. The pull request holds the numbers.

## 9. Coverage, documentation and the archive

- [ ] 9.1 `StyleCoverageTests` on the three realizers: `OffsetX` and `Inner` drawn on the web and on Photon, the
      removed members' lines gone from the three baselines, and no new line but the email's fence.
- [x] 9.2 `docs/FLUTTER-PARITY.md` gains the row of a box's shadow list; `docs/design-systems/README.md` records
      the slice; the plan's H2 and H20 are marked closed.
- [x] 9.3 The wiki, on a branch named like this one: every page that names `ShadowSpec`, `Shadow`, `InsetHighlight`
      or `Elevation`, in each of the five languages it is written in, and the Upgrading page's four lines.
- [x] 9.4 One ledger entry under `docs/ledger/`, citing #2482.
- [x] 9.5 `equantic.tech` (`../equantic-web`) searched for what this alters; its own pull request if a sentence
      there no longer holds.
- [x] 9.6 `openspec archive a-shadow-is-stated-as-its-author-states-it --yes`, then `./scripts/check-openspec.sh`.
