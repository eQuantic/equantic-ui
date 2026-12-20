# Tasks

The order is the measurements, then the two themes, then the walk, then the census and its baselines, then the reverse direction, then the documents. No product code changes in any group. Every group ends with the check that proves it against the real thing, and every claim is proved as `docs/PROVING.md` says: the suite fails on the component that writes a look beside its slot, and passes on the one that reads it.

## 0. Before any code

- [x] 0.1 Bring the branch up to `main`: `git fetch origin main && git merge origin/main`. This change was written at `cc8d74b9e`, and #2562 (`tests/Shared/StyleSurface.cs`, `StyleSample.cs`) and #2564 (`IAppTheme.Values`, `With(values:)`) merged since: the suite reads the first and must forward the second.
- [x] 0.2 Write the issue's number into proposal.md, where it says `#TBD`.
- [x] 0.3 Read the numbers of the family slices of the feature's plan (section 6, slices 2 and 6 to 15) from the board: each first entry of a baseline cites one.

## 1. Measure, before the design is built on

Each answer goes into design.md beside the claim it settles.

- [x] 1.1 The seam. Find what holds the tree after a frame with every component built and no realizer run (the element host under `ComponentTester` or `PhotonTester`), and how a walk learns which component built a node. If the tests cannot reach it, write the walk as an `IVisualNodeVisitor` of the test project whose `Visit(UiComponent)` builds the component with the context the host would hand it. Record which, and why.
- [x] 1.2 The time. Draw the variant matrix's cells with no realizer and no pin, once, and time it; multiply by the builds decisions 2 and 5 ask for. If the whole suite would pass 60 seconds on the laptop, the reverse direction draws one density, and design.md says so.
- [x] 1.3 The switches. List, by reflection, the public settable `bool` members of the catalog's components, and count the cells they add. Record any that cannot be flipped alone (one that needs another member set) as a line of the variant matrix's baseline, with its reason.
- [x] 1.4 The handed nodes. Confirm on `Button`, `ListItem` and `Dialog` that every node of an instance's arguments is found by reference in the built tree, so the walk can skip it. Record a component that copies a handed node instead of placing it, if there is one.

## 2. The two themes

- [x] 2.1 `ProbeTheme` in the test project: forwards every member to `PhotonTheme`, `Values` and every slot included (as `OverriddenTheme` does, so a member added to `IAppTheme` later is forwarded or fails `OverriddenThemeTests`' twin for this class), and answers a distinct colour for every role and every colour of every variant. A lookup names a colour found in a tree: the role, the role and an opacity, or a literal.
- [x] 2.2 `MovedTheme(candidate)`: the probe theme with every leaf member of every slot record set to another value, by reflection over `ThemeBridge.SlotProperties()` and each record's members, ladders and nested slots descended into. Numbers, colours, insets, type styles and sizes from `StyleSample`; an enum's next value; a `bool`'s other value. A value equal to the probe theme's is skipped for the next candidate. A type with no second value throws naming the record, the member and the type.
- [x] 2.3 `MovedTheme.Only(record, member, candidate)`: the same, for one member.
- [x] 2.4 Tests: every leaf member of every slot record differs between the probe theme and each moved theme (asserted member by member, so a record the reflection skips fails here); the foundation is equal member by member; a slot record with a member of an unknown type fails with the three names.
- [x] 2.5 Check: `dotnet test tests/eQuantic.UI.Native.Engine.Tests --filter "FullyQualifiedName~CatalogLook"` through `scripts/one-build-at-a-time.py`. The A/B: with the "differs from the probe theme's" rule removed, test 2.4 fails on the members `PhotonTheme` states with `StyleSample`'s first candidate, if any; record which.

## 3. The walk

- [x] 3.1 The looks of a node: `StyleSurface`'s paths for the node and its `BoxStyle`, each state's diff included, and the distances and fixed sizes of a node that holds children (design.md, decision 3). One reader, written once, that answers `(member path, value)` pairs; a node type it has no reader for fails naming the type.
- [x] 3.2 The walk of two trees side by side: the same position, the same node type, the looks compared; a position one tree has alone is moved whole. It carries the innermost component of the catalog on a stack, and skips a handed node and what it holds (1.4).
- [x] 3.3 The probe assembly: four components and one slot record (design.md, decision 7), and a fifth that builds one of the others.
- [x] 3.4 Tests on the probe assembly, one per scenario of the spec's first four requirements: a look beside the slot is named; a look read from the slot is not; an inner component's look is the inner's; a foundation colour read directly is named by its role; a fallback equal to the SDK theme's value does not hide the read; the developer's text is not read; a state's diff is read; a fill, an alignment and a line limit are not.
- [x] 3.5 Check: the tests of 3.4 on .NET. The A/B for each: the wrong walk it guards against is written in the test's own comment and tried once (attributing to the outer component; reading the handed node; comparing with one candidate).

## 4. The census and its baselines

- [x] 4.1 `CatalogLookTests` beside `VariantMatrixTests`: every control of `ComponentCatalog`, every cell, every switch, the probe theme against each moved theme; the entries of design.md's decision 4. The families and their owners are read from `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/*.baseline.txt` (`# owns:`), through `CatalogCustomizationTests`' reader where it can be shared, moved to `tests/Shared` if it must be.
- [x] 4.2 The baseline reader: one file per family under `Coverage/catalog-look/`, an entry and its reason two spaces apart, the rules of the spec's fifth requirement (undecided, stale, misplaced, repeated), and `EQ_UPDATE_CATALOG_LOOK=1`, which removes and never writes. Reuse `ShrinkingBaseline` or the customization test's `Family`, whichever fits with less copied code; `repeated-code.baseline.txt` will say if it was copied.
- [x] 4.3 The enumeration's own test, first in the class: the catalog is not empty and holds `Button`, `DataTable` and `TextInput`; every component is built in a cell or listed; every slot property of `IAppTheme` is moved.
- [x] 4.4 Write the first baselines from a run that prints what it finds. Each entry takes the issue of its family's slice (0.3). Add `Coverage/catalog-look/README.md`, in the words of the customization folder's: what an entry is, how it is named, what a reason is, and that the list only shrinks.
- [x] 4.5 Read the baselines against the plan's section 1 and record the comparison in design.md: `DataTable  Text.Role  Caption` and the content look's role are there (#813); `TextInput`'s label colour, focused border, glyph and placeholder are there and its fill is NOT (#815); `Button`'s outline width is not, and its label role is. An expected entry that is missing, or a present one the plan calls delivered, is a defect of the walk before it is a finding.
- [x] 4.6 Check: the suite passes on the tree as it is; then, on a scratch commit that is not pushed, make `DataTable` read its header's role from a new slot member and see the two entries fail as stale, and make `TextInput` write a second literal colour and see it fail as unlisted, each naming its line.

## 5. The other direction

- [x] 5.1 For each leaf member of each slot record, `MovedTheme.Only` against the probe theme over the components the record styles: those whose `style` parameter is of the record's type (the customization census's `TakesStyle`), and every control with a size axis for `ControlsTheme`. A member that changes no tree is `<Record>.<Member>  moves nothing`.
- [x] 5.2 The entries join the family files, each with a reason: the issue that makes a component read it or removes it, or `kept:` and the condition it is read in that no cell draws.
- [x] 5.3 Tests on the probe assembly: the member its component never reads is named; a member read by one variant alone is not.
- [x] 5.4 Check: the suite's time on the laptop and on CI's runner, recorded in design.md against 1.2 (the laptop's: CI's runner was not measured from here). The A/B: a slot member renamed in its component's read only (so the component reads another) is named.

## 6. The documents

- [x] 6.1 `docs/PRINCIPLES.md`, under "What a ready-made component owes the developer": the rule, the case it came from (#813 and #815, found one component at a time) and the test that holds it. Where another page states principle 15 (`rg "CatalogCustomizationTests" CLAUDE.md AGENTS.md .github`), it gains the same sentence in the same commit.
- [ ] 6.2 `docs/design-systems/README.md`: the plan's row says slice 1 is delivered, with the count of entries the first baselines hold, per family. NOT DONE HERE: the row and the plan it links exist only on the plan's branch (`docs/plan-every-component-takes-its-look-from-the-theme`), where this branch reads `#2452  not written`; it is written there, or after that branch merges, with the counts of design.md's 4.4.
- [x] 6.3 The ledger: one entry, a file of its own under `docs/ledger/`, citing the issue.
- [x] 6.4 No wiki page: nothing a developer writes or sees changes. Say so in the pull request's body.
- [ ] 6.5 Check: `dotnet test tests/eQuantic.UI.Web.Tests --filter "FullyQualifiedName~DocsIndexTests|FullyQualifiedName~LedgerTests|FullyQualifiedName~WorkflowSectionTests"`, and `./scripts/check-openspec.sh`.

## 7. Before the pull request

- [ ] 7.1 The whole of `tests/eQuantic.UI.Native.Engine.Tests` and `tests/eQuantic.UI.Web.Tests`, through the lock: the variant matrix's pins and the customization baselines are unchanged (`git status` shows no pin moved).
- [ ] 7.2 `/code-review high` on the branch, and what it finds fixed.
- [ ] 7.3 `openspec archive every-look-the-catalog-writes-is-moved-by-a-slot --yes`, in the same pull request, so `openspec/specs/catalog-look` is on `main` with the suite.
