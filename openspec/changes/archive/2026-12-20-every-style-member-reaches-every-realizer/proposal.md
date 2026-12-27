# Proposal

Closes #2527 (the task filed as slice 1 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`;
its number goes here when the board has it), a sub-issue of #1041, itself a child of feature #2451 of epic #1035.

## Why

A node no realizer has heard of does not compile: `IVisualNodeVisitor` has a method per node, and every pass that
walks the tree implements it. A style MEMBER has nothing like it. `BoxStyle.InsetHighlight` was drawn by the web and
never by Photon until someone noticed (#1036). Read in the tree on 2026-12-19, Photon draws no `BoxStyle.Blur`, and
of a gradient's three stops it draws two (`EmitVisitor.Chrome.cs`: "native paints From→To until the 3-stop paint
lands"). Each is a comment where a failing test should be.

Feature #2451 widens what a box and a text can say: shadows as their authors state them, brushes, text decoration,
borders by side, corner profiles. Every one of them is a member some realizer could skip without a word. So the
feature's first slice is the instrument that says so, and what it lists on the day it lands is the measured start of
every slice after it.

## What Changes

- **A suite enumerates the style vocabulary by reflection** and asks every realizer about every member: the settable
  members of `BoxStyle`, `StyleDiff`, `ContentStyle`, `TypeStyle` and `TextRun`, each value type they hold (a
  gradient's stop, a shadow's blur, a pattern's repeat), each value of an enum a member takes, each kind of a closed
  set, and the optional parameters and init members of the nodes that draw themselves.
- **Each member is drawn twice, on one stage**: as the stage has it, and at a sample. The web's server lowering, the
  runtime's twin, Photon's Reference backend and the email realizer must each hand their target something different
  for the two. One that hands the same fails, naming the member and the realizer.
- **The twin is held to the server for every member**, through one fixture the .NET suite writes and a vitest spec
  replays, as `component-parity.fixture.json` holds the components.
- **An exception is a line of a baseline that only shrinks**, one baseline per realizer. A line is a `fence` (ours to
  close, and it names the issue that closes it), a `ladder` (the target's platform cannot, and it names the evidence)
  or `unprobed` (a node type the suite has no stage for yet). A line whose member is drawn after all fails until it is
  removed.
- **Nothing an app writes changes.** No public member arrives or goes, and the developer surface does not move. A
  developer of the SDK who adds a style member now meets a failing test on every realizer that does not draw it.

## Capabilities

### New Capabilities

- `style-coverage`: every member of the style vocabulary is drawn by every realizer, or stands in a baseline that
  names why not.

### Modified Capabilities

None.

## Impact

- **Tests**: `tests/Shared` (the enumeration, the samples and the stage, linked by each test project),
  `tests/eQuantic.UI.Web.Tests`, `tests/eQuantic.UI.Native.Engine.Tests`, `tests/eQuantic.UI.Email.Tests`, and a spec
  beside the runtime's lowering under `src/eQuantic.UI.Runtime/src/shared/`.
- **The runtime**: one fixture file, `style-coverage.fixture.json`. It ships in no bundle.
- **eqc, the web realizer, the Photon shells, the SDKs and the templates**: untouched. If the suite finds a member
  only one side of the web draws, that is a line of the baseline with its issue, never a fix inside this change.
- **Public surface**: none. **Developer surface**: none.
- **Principles**: 4 (written once, realized per target: this is the test that holds it for style), 9 (an instrument
  that fails, a baseline that only shrinks, enumeration by reflection, the transpiler's own bar), 10 (discover,
  never hardcode: the members come from the assembly, and a type with no sample fails by name). It bends none.
- **Documentation**: `docs/PRINCIPLES.md` names the suite under rule 4, `docs/PROVING.md` says how a style member is
  proved on every realizer, `docs/design-systems/README.md` records the slice, and one ledger entry under
  `docs/ledger/`. No wiki page: nothing here reaches an app.
