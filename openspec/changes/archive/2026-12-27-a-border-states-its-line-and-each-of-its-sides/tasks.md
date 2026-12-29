# Tasks

The order is the dependency: what a browser draws is measured first (1), then the vocabulary and layout (2), the
call sites (3), each realizer with its twin (4 to 6), the part look (7), the scenes (8) and the documentation (9).
Each group ends with the check that proves it against the real thing. Read `design.md` first. This change lands
after #2482's: it uses that change's `Theme…` convention, and its engine that draws a command only where it can
paint.

## 1. What a browser draws (measurements and tests, before any code)

- [x] 1.1 Dashes and dots in Chromium AND in WebKit, at widths 1, 2 and 3, on a square box and on a box with a
      radius of 12: the run lengths along a side and around a corner, read from a screenshot at one device pixel a
      unit. The design measured Chrome 159 on the straight part only. Write the rule beside design D5, and where
      the two browsers differ, say which Photon draws and why.
- [x] 1.2 The join of two colours and the taper of a side that meets none, in WebKit, as the design measured them
      in Chrome.
- [x] 1.3 An outline at offsets of minus the width, minus half and zero, on a radius, in WebKit and in Firefox.
- [x] 1.4 A test on each target of the corner the fence on `BoxStyle.BorderSides` describes: a box with a radius of
      20 and a bottom side of 6, the pixel 10 above its bottom edge and 4 in from its left. The browser answers the
      border and Photon the page, today.
- [x] 1.5 A test that a state's border width moves the content on the web and not on Photon, today.
- [x] 1.6 Check: 1.4 and 1.5 fail on this commit for the reason each names.

## 2. The vocabulary and layout (`src/eQuantic.UI.Primitives`, `src/eQuantic.UI.Native.Framework`)

- [x] 2.1 `Unsafe.SizeOf<BoxStyle>()` measured before anything moves, and written in the pull request.
- [x] 2.2 `BorderLine`, `BorderAlign`, `BorderSide` and `Border` (design D1 and D2): the constructors, `Only`,
      `WithColor`, `IsNone`, `IsUniform`, `Room`, and the two refusals (a negative width; sides that differ under
      an alignment or an overlay), each naming its member. A border on every side allocates nothing; the size is
      measured again and both numbers stand in the pull request.
- [x] 2.3 `BoxStyle.Border` and `StyleDiff.Border`; the five members go. `BoxStyle.Collapsed` and `BoxStyle.Border`
      check each other (design D4). `StyleDiff.IsEmpty` reads the border.
- [x] 2.4 `MeasureVisitor.InsetsOf` adds `Border.Room`, the resting border's.
- [x] 2.5 The runtime's twins of the four types and of the two style records, and the TypeScript the generators
      write.
- [x] 2.6 Check: `BorderInsetTests` whole, and its two cases again for a centred border (half the width of room)
      and an overlay (none), on Photon's measure.

## 3. Every call site

- [x] 3.1 `rg "BorderWidth|BorderColor|BorderSides"` under `src`, `samples` and `tests`, by the migration lines of
      the proposal: 142, 119 and 9 sites under `src` and `samples` when this was written. `Pinned.ScrolledBase` is
      `Border.Only(BorderSides.Bottom, …)`. A state that set `BorderColor` sets `Border = rest.WithColor(…)`.
- [x] 3.2 `EQ_UPDATE_TRANSPILED=1` and the component parity fixture regenerated, each diff read: it holds the
      members that moved and nothing else. `PublicAPI.Unshipped.txt` by `./scripts/public-api.sh update`.
- [x] 3.3 Check: the test projects and samples build and `tests/eQuantic.UI.Compiler.Tests` passes whole (3639, the
      Linux runner). What moved is the same paint or a corner drawn better: the variant matrix pins of Select,
      TimePicker and DateTimePicker, where a hover writes `border:1px solid X` for `border-color:X`; the sheet and
      table goldens, whose square corners are now square and whose spilled row draws the gridline at its end and
      bottom; and Material's outlined button, whose outline takes no room (7.2).

## 4. The web and its twin (`src/eQuantic.UI.Web`, `src/eQuantic.UI.Runtime`)

- [x] 4.1 A box's border by design D7: the shorthand for sides alike, by side otherwise (widths, styles, colours,
      logical where start and end differ), and `outline` with its offset for an aligned or overlaid one.
- [x] 4.2 `DiffDeclarations`: a state's border whole, and the padding that holds the content still. The simulated
      state writes the same.
- [x] 4.3 The collapsed look blends each side's colour. A shape's hover reads its stroke from the state's border.
- [x] 4.4 The twin writes the same declarations.
- [x] 4.5 Check: 1.5 passes on the web (the content's bounds are equal before and under the hover, in a browser);
      `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`; `ComponentParityFixtureTests`.

## 5. The engine (`src/eQuantic.UI.Native.Engine`, its backends)

- [x] 5.1 `Sdf.cs`: the inner shape with a corner's radius on each axis and its distance, the band, the join's
      line, and the dashes and dots of 1.1 along a side's centre line. Each stated as normative.
- [x] 5.2 The border's command in `DisplayList.cs` and its builder method: the four widths, the sides painted, the
      line. `Unsafe.SizeOf<DrawCommand>()` asserted, or its growth measured and said.
- [x] 5.3 The Reference backend, then `Sdf.slang`, `./scripts/generate-shaders.sh`, the generated files committed.
- [x] 5.4 `GoldenScenes` gains: four colours on a square and on a rounded box, two widths meeting, one side alone
      on a rounded box, a dashed and a dotted rounded box at widths 1, 2 and 3.
- [x] 5.5 Check: `MetalParityTests` and `VulkanParityTests` on this machine; the design's frame times measured
      again on the three backends for a border as one command and as four colours, written in the pull request.

## 6. Photon (`src/eQuantic.UI.Native.Components`)

- [x] 6.1 `EmitChrome` draws a border by design D6. `EmitBorderEdge` and its fence go. An overlay is emitted after
      the box's children.
- [x] 6.2 A state's border is drawn in the resting room. The colour glide runs a side at a time. The native
      collapsed look blends each side's colour.
- [x] 6.3 Check: 1.4 passes on Photon; the run lengths of a dashed and of a dotted side are within a device pixel
      of 1.1's; the interaction suites whole.

## 7. The part look (after #2568 and #2482 are on `main`)

- [x] 7.1 `ThemeBorderSide`, `ThemeBorder`, `PartStyle.Border`, `PartDiff.Border`, `ApplyTo`, `Merge` and the
      disabled dimming (design D8). The four members go.
- [x] 7.2 `ButtonTheme.Default`'s and `MaterialButtons`' outlines, Material's as an overlay. Material's page says
      what changes for an app: its outlined button's label sits where Material's does.
- [x] 7.3 `PartStyleMirrorTests` mirrors a `Border` as a `ThemeBorder`; the `later #712` line leaves its baseline.
      The bridge's form and its twin; `ThemeSlotsTests` walks it.
- [x] 7.4 Check: a theme that recolours `BorderStrong` recolours an outline button on both targets
      (`ARecolouredRole_RecoloursTheControlsThatReadIt`), and Material's outlined button measures the same with and
      without its outline.

## 8. The scenes

- [x] 8.1 Fluent's input at rest, hovered and pressed, from its source: read the light theme's values of
      `colorNeutralStroke1`, `colorNeutralStrokeAccessible` and their hover and pressed tokens first.
- [x] 8.2 A dashed rounded box and a dotted one; Material's outlined field at rest and focused, 1dp and 3dp; an
      accent bar; a rule under a header on a rounded card.
- [x] 8.3 One golden a scene, which both targets are compared with, and a pixel assertion beside each: each side's
      colour, the seam, the taper, a dash and a gap.
- [x] 8.4 Check: the scenes in a browser and in a Photon window, side by side, their numbers in the pull request. falei.pt's
      two outlines are named in the issue: the pull request says what its upgrade writes.

## 9. Coverage, documentation and the archive

- [x] 9.1 `StyleCoverageTests` on the three realizers: every member of `Border` and `BorderSide` and every value of
      `BorderLine` and `BorderAlign` drawn on the web and on Photon; the removed members' lines gone; the email's
      baseline gains `Align` and `Overlay` as a fence under #2556 and nothing else.
- [x] 9.2 The comment on `BorderSides` loses its fence. `docs/FLUTTER-PARITY.md`'s border row;
      `docs/STYLE-SEMANTICS-PLAN.md`'s fence "Per-side borders" marked lifted; `docs/design-systems/README.md`.
- [x] 9.3 The wiki, on a branch named like this one: every page that names `BorderWidth`, `BorderColor` or
      `BorderSides`, in each of the five languages it is written in, and the Upgrading page's lines.
- [x] 9.4 One ledger entry under `docs/ledger/`, citing #712.
- [x] 9.5 `equantic.tech` (`../equantic-web`) searched for what this alters; its own pull request if a sentence
      there no longer holds.
- [x] 9.6 `openspec archive a-border-states-its-line-and-each-of-its-sides --yes`, then
      `./scripts/check-openspec.sh`. If #2568's requirement "A part of a component states its whole look in one
      value" is on `main`, its scenarios that name `BorderWidth` are restated in this pull request.
