# Design

## Prior art

Read on 2026-12-19, in the pages named.

**Flutter** has one renderer per build, so a style member has one reader and the question "does every realizer draw
it" does not arise inside the framework. What it holds with a test is the picture: `matchesGoldenFile` asserts that a
finder or an image "matches the golden image file identified by `key`", and its page says what that costs across
targets: "a golden file generated on Windows with fonts will likely differ from the one produced by another operating
system" (<https://api.flutter.dev/flutter/flutter_test/matchesGoldenFile.html>). A golden says a picture did not
change. It does not say a member was read: a member nobody set in any golden scene is held by nothing. That is the
state this repository is in today, with goldens per scene and no enumeration.

**.NET MAUI** is the closest problem: one cross-platform control, a handler per platform. A handler's property mapper
"is a `Dictionary` that maps the cross-platform control's properties to their associated Actions. Each platform
handler then provides implementations of the Actions" (<https://learn.microsoft.com/en-us/dotnet/maui/user-interface/handlers/>).
The page states no rule for a property a platform's handler maps to nothing, and the dictionary has none: a key that
is absent, or an action that does nothing, is not an error. It costs MAUI's users the class of defect this change
exists to stop, a property that works on one platform and is silently ignored on another.

**Blazor** renders to one target, the browser, and styles with CSS. It has no second realizer to hold.

**This repository** already has the shape for nodes and for one closed set: `IVisualNodeVisitor` and
`IPatternVisitor` make a missing kind a build error. `DeclaredSizeKindCoverageTests` takes its node types from the
assembly, checks its own enumeration first, and was shown to fail against the classifier as it stood before.
`SimulatedStateTests.EveryMemberOfADiff_HasAPlaceInTheSimulatedStyle` samples every member of a `StyleDiff` by type,
and a type with no sample fails by name. `ComponentParityFixtureTests` writes a fixture the vitest twin replays.
`ShrinkingBaseline` keeps a list that only shrinks, each entry with its reason.

What this design does differently from all three frameworks: the members are enumerated, never listed; the check is
that the member changes what the realizer hands its target, never that some code mentions it; and a difference
between targets is a written line with a reason, so it is a decision somebody made and can end.

## Decisions

### 1. What is enumerated

Three rules, each read from the assembly of `eQuantic.UI.Primitives`:

1. **The style values.** `BoxStyle`, `StyleDiff`, `ContentStyle`, `TypeStyle` and `TextRun`, and every vocabulary
   value type reached from a settable member of one of them, to any depth: every public settable member (init-only
   and positional). A member is named by its path: `BoxStyle.Gradient.Via`, `BoxStyle.Shadows[].Spread`,
   `BoxStyle.Hover.Foreground`.
2. **The values of an enum, and the kinds of a closed set.** A member whose type is an enum is asked once per value
   (`BoxStyle.BorderSides=Top`). A member whose type is an abstract record of the vocabulary is asked once per
   concrete kind in the assembly (`BoxStyle.Patterns[]:ImagePattern`), and that kind's own members follow by rule 1.
   An appended enum value or a new kind is therefore asked about on the day it exists.
3. **The nodes that draw themselves.** Every concrete `VisualNode` with no child: its optional constructor
   parameters and its init-only members, each by name (`Text.tabular`, `Image.focalPoint`). A required parameter is
   what the node IS (its content, its source), and is not asked about.

The five roots of rule 1 are named in the suite, and they are the only names it holds. The suite's first test
asserts the enumeration itself: that it finds at least the members this tree is known to have (among them
`BoxStyle.InsetHighlight`, `BoxStyle.Blur`, `BoxStyle.Gradient.Via`, `StyleDiff.Foreground`, `TypeStyle.Italic`,
`TextRun.Destination`, each `GradientDirection`, each kind of `Pattern`), so a rule that enumerated nothing could not
pass by asking about nothing.

A member whose type is a delegate or a node is not a style member and is skipped by type, the only skip there is.

### 2. The stage, and the sample

A member drawn from `default` often shows nothing by itself: a border's colour with no width, a glow with no size, a
hover with no pointer. So every probe starts from ONE stage rather than from an empty box, and changes one member:

- a backdrop of stripes, so a blur, an opacity and a translucent fill have something to change;
- a box of a stated size with padding, a border, a radius, a background, an elevation and one of each kind of fill,
  holding a text that overflows it (so a clip shows) and an icon;
- the same box under `Simulated` in each state it can be told it is in, and inside a `Pinned` whose surface is
  scrolled, so each state's diff is drawn.

A probe is the stage with the member at a SAMPLE that differs from the stage's own value. A sample comes from the
member's type (`StyleSample.For(type, stageValue)`): another colour, another number, the next enum value, a list one
longer. A type with no sample fails naming the type and the member, which is the question to answer when the
vocabulary grows. Two members need more than a still frame, and each has a stage of its own: `Transition` (two frames
with a change between them, at a time inside the transition) and the node-level `Text.transition`.

Why not from `default`: the most plausible wrong instrument is exactly that one. It reports `BorderColor` as undrawn
on every realizer, and whoever meets a hundred false failures writes a hundred baseline lines.

### 3. What "draws differently" means, per realizer

The comparison is of what the realizer hands its target, whole:

| Realizer | What is compared | Why this and not less |
|---|---|---|
| The web, on the server | the lowered tree (tags, attributes, the atomic classes) AND the rules those classes name | a class name alone can change with a hash while the rule stays the same, and a rule can be written that no element names |
| The web's twin | its lowering of the same probe, against the server's, through the fixture | hydration adopts by class identity, so the two must agree member by member, not only draw something |
| Photon | the Reference backend's pixels, the semantics tree and the frame's regions (hover, cursor, press, scroll) | a cursor or a label changes no pixel, and comparing display lists would pass a command field no backend reads |
| Email | the message's markup | it is the whole output |

The probe passes when the two outputs differ, and fails when they are equal. It does not judge whether the
difference is the RIGHT drawing: that is each feature's own golden. It is the floor under them.

Photon is probed on the Reference backend because it runs in CI with no GPU and is the backend the goldens already
hold Metal and Vulkan to (`MetalParityTests`, `VulkanParityTests`). A member the Reference backend draws and a GPU
backend does not is those suites' to catch, and this change does not widen them.

### 4. The twin's leg

The .NET suite writes `src/eQuantic.UI.Runtime/src/shared/style-coverage.fixture.json` behind
`EQ_UPDATE_STYLE_COVERAGE=1`, and compares against it otherwise. One entry per probe: the member's path, the sample
in the form the twin holds it (a record as its data, an enum as its number, a token as its legs: the forms
`primitive-values.fixture.json` and `ValueTwinHashTests` already pin), and the server's lowered tree. A vitest spec
builds the stage from the twin's own types, lays each sample over it by the path, lowers it, and compares. A probe
present on one side only fails the guard on the other, as the component parity fixture's names do.

A sample with no twin form (a value the wire cannot carry) fails in the .NET suite when the fixture is written, naming
the type. That is a finding about the vocabulary, since a style value a component cannot hold in the browser is one
target short.

### 5. The baselines

One file per realizer, in the form `ShrinkingBaseline` already reads (an entry, two spaces, its reason), under each
test project's `Coverage` folder:

- `tests/eQuantic.UI.Web.Tests/Coverage/style-coverage.web.baseline.txt` (the server and the twin share it: a member
  only one of them draws is a defect of the web, and is listed with its issue)
- `tests/eQuantic.UI.Native.Engine.Tests/Coverage/style-coverage.photon.baseline.txt`
- `tests/eQuantic.UI.Email.Tests/Coverage/style-coverage.email.baseline.txt`

An entry is a member's path, or a path that ends in `.*` and covers everything under it (`BoxStyle.Hover.*` in an
email). Its reason opens with its kind:

- `fence #N:` the SDK does not draw it yet, and issue N closes it. A fence with no issue number fails the suite's own
  format test. This is the kind every slice of #2451 removes lines of.
- `ladder:` the target's platform cannot, with the evidence in the same line (the page, or the measurement). This is
  the only kind that may stay.
- `unprobed:` a node type of rule 3 the suite has no stage for yet. It is here so that the rule can be the whole
  assembly on the first day without the change having to stage every node: `not looked at yet` is an honest reason,
  as `one-type-per-file.baseline.txt` already takes it.

The file only shrinks. `EQ_UPDATE_STYLE_COVERAGE=1` keeps the reasons of the entries that still occur and drops the
rest, and never writes a line: a new exception is written by hand, with its reason. An entry whose member turns out
to be drawn fails the suite ("remove the line"), so a baseline cannot keep a fence that is already down.

### 6. What the first baselines hold

The suite decides, never this page. Read in the tree, the plan expects on Photon's: `BoxStyle.Blur` and
`BoxStyle.Gradient.Via`, both fences. Each fence line cites the slice of #2451 that closes it (the third stop is
slice 3's, the blur slice 4's), so the issues of those slices exist before this change merges. Anything else the suite
finds that no slice of the plan covers gets an issue of its own under #1041, filed through `scripts/new-issue.py`
before the line is written.

The email's baseline is long by nature and mostly ladders, written with `.*` (a message has no pointer, no script
and no blur). Its lines are read once here, which is the first time anyone will have listed what an email does not
draw.

### 7. What this change does not do

It fixes no member. A fix inside the instrument's own pull request would make the instrument's first run unreadable:
the reviewer could not tell a line that was never needed from one the same diff removed. Each fence falls in its own
slice, and the proof of that slice is this suite's line going.

## Risks

- **A probe that differs for the wrong reason.** A sample that changes the box's size would change every pixel and
  pass a paint member that is never drawn. The stage's box has a stated size on both axes, and a sample for a paint
  member never changes layout. The proof below drives this with a member that is known undrawn.
- **Time.** A few hundred probes on four realizers. The Reference backend draws a stage of this size in well under a
  frame, and the web's lowering is in memory. If the suite's time is felt, the Photon leg draws the stage once and
  each probe redraws only the box's bounds.
- **The fixture's size.** It carries a lowered tree per probe. It is a test file and ships in nothing, and the served
  runtime's budget does not read it.

## Proof

As `docs/PROVING.md` says, and as `DeclaredSizeKindCoverageTests` was proved:

- **It fails without the fix.** Run the Photon leg with `EmitInsetHighlight` reverted to the tree before #1036: the
  suite fails naming `BoxStyle.InsetHighlight` and Photon, and names nothing else new.
- **It fails with the most plausible wrong instrument.** Probing from `default` in place of the stage is shown to
  report `BoxStyle.BorderColor` as undrawn everywhere, which is why the stage exists; comparing display lists in
  place of pixels is shown to pass a command whose changed field the backend never reads.
- **The baseline shrinks and never hides.** Remove the line of a member that is not drawn: the suite fails. Add a line
  for a member that is drawn: the suite fails.
- **The twin's leg fails on a real divergence.** Change one declaration in the runtime's lowering of a box (a padding
  written on the other axis): the vitest spec fails naming the member.
