# Tasks

The order is the dependency: what is asked (1 and 2) before who is asked (3 to 6), and the lists of exceptions (7)
only once every leg has run. Each group ends with the check that proves it against the real thing.

## 1. What is enumerated (vocabulary, `tests/Shared`)

- [x] 1.1 `tests/Shared/StyleSurface.cs`: the member paths, by the three rules of design decision 1, read from the
      assembly of `eQuantic.UI.Primitives`. Linked by the Web, Native.Engine and Email test projects, as
      `SubtreeFacesTheme.cs` is.
- [x] 1.2 `tests/Shared/StyleSample.cs`: a sample per type that differs from the value it is given. A type with no
      sample throws naming the type and the member's path.
- [x] 1.3 The suite's first test, in each project that links it: the enumeration finds at least the members design
      decision 1 names, every value of every enum a member takes, and every kind of `Pattern`.
- [x] 1.4 Check: delete one arm of rule 1 (stop descending into value types) and see 1.3 fail naming
      `BoxStyle.Gradient.Via`; put it back.

## 2. The stage

- [x] 2.1 `tests/Shared/StyleStage.cs`: the stage of design decision 2, and `With(path, sample)`, the stage with one
      member changed. The two stages that need time (`Transition`, `Text.transition`).
- [x] 2.2 A stage for each node of rule 3 this change probes: `Text`, `Icon`, `Image`, `Vector`, `Drawing` and
      `Spinner`. Every other node of rule 3 is an `unprobed` line of task 7.
- [x] 2.3 Check: every paint sample leaves the stage's layout as it was (the box's bounds are equal on Photon's
      measure for the stage and for the probe), so no probe passes by moving the box.

## 3. The web, on the server (`tests/eQuantic.UI.Web.Tests`)

- [x] 3.1 `Coverage/StyleCoverageTests.cs`: for each path, lower the stage and the probe with the realizer the pages
      use (the helper `SimulatedStateTests.Render` shows the call), and compare the lowered tree together with the
      rules its classes name.
- [x] 3.2 A probe whose two outputs are equal fails naming the path and "the web", unless the baseline holds it.
- [x] 3.3 Check: remove the `color` declaration `DiffDeclarations` writes for `StyleDiff.Foreground`
      (`WebLoweringVisitor.Containers.cs`) and see the suite name `BoxStyle.Hover.Foreground`; put it back.

## 4. The web's twin (`src/eQuantic.UI.Runtime`, with its C# writer)

- [x] 4.1 The .NET suite writes `src/eQuantic.UI.Runtime/src/shared/style-coverage.fixture.json` behind
      `EQ_UPDATE_STYLE_COVERAGE=1` and compares against it otherwise: per probe, the path, the sample in the twin's
      form, the server's lowered tree. Read `ComponentParityFixtureTests` and `ValueTwinHashTests` for the forms
      already pinned. A sample with no twin form fails here, naming the type.
- [x] 4.2 `src/eQuantic.UI.Runtime/src/shared/style-coverage.spec.ts`: build the stage from the twin's types, lay
      each sample over it by its path, lower it, compare with the fixture's tree. A path on one side only fails.
- [x] 4.3 Check: `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime` green, then change one declaration of the
      twin's lowering of a box and see the spec name the member; put it back.

## 5. Photon (`tests/eQuantic.UI.Native.Engine.Tests`)

- [x] 5.1 `Coverage/StyleCoverageTests.cs`: draw the stage and the probe on the Reference backend, as
      `InsetHighlightParityTests.Render` does, and compare the pixels, the semantics tree and the frame's regions.
- [x] 5.2 Check: revert `EmitInsetHighlight` to the tree before #1036 and see the suite name
      `BoxStyle.InsetHighlight` and Photon, and nothing else new; put it back.
- [x] 5.3 Check: compare display lists in place of pixels and note the member that then passes undrawn (the wrong
      instrument of the design's Proof); keep the pixels.

## 6. Email (`tests/eQuantic.UI.Email.Tests`)

- [x] 6.1 `Coverage/StyleCoverageTests.cs`: render the stage and the probe to a message. The email's stage is the
      stage without `Simulated` and `Pinned`, which an email refuses (`EmailRefusalParityTests`); the state members
      are ladder lines of its baseline.
- [x] 6.2 Check: the suite names a member the email draws today when its declaration is removed (a text's weight in
      `EmailVisitor`); put it back.

## 7. The baselines

- [x] 7.1 The three files of design decision 5, each line with its kind and its reason. The suite's format test: a
      `fence` cites an issue, a `ladder` states its evidence, and no line is of another kind.
- [x] 7.2 Each fence cites the slice of #2451 that closes it. A fence no slice covers gets its issue first, through
      `scripts/new-issue.py`, under #1041. **Done:** the 40 fences no slice covered were four gaps, filed under #2451
      itself (a run's override, #2555; the email's cell, foreground and mode, #2556; Photon's text transition and
      tabular figures, #2557), and the server's text-scale cap cites #343, which writes the scale in `rem`.
- [x] 7.3 `EQ_UPDATE_STYLE_COVERAGE=1` drops the lines that no longer occur and writes none.
- [x] 7.4 Check: remove a line whose member is not drawn and see the suite fail; add a line for a member that is
      drawn and see it fail ("remove the line").

## 8. Documentation

- [x] 8.1 `docs/PRINCIPLES.md`, rule 4: held for style by `StyleCoverageTests`, with the case (#1036).
- [x] 8.2 `docs/PROVING.md`: how a new style member is proved on every realizer (the probe, then its own golden).
- [x] 8.3 `.github/instructions/vocabulary.instructions.md`: a style member arrives with every realizer drawing it, or
      with its baseline line and issue.
- [x] 8.4 `docs/design-systems/README.md`: slice 1 delivered, and what the first baselines held.
- [x] 8.5 One ledger entry under `docs/ledger/`, citing the issue.
- [x] 8.6 Check: `dotnet test tests/eQuantic.UI.Web.Tests`, `tests/eQuantic.UI.Native.Engine.Tests` and
      `tests/eQuantic.UI.Email.Tests` whole, `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`, and
      `./scripts/check-openspec.sh`, each through `python3 scripts/one-build-at-a-time.py --`.
