# Design

## Prior art

Read on 2026-12-20, each on its own page (the feature's plan, section 9, has the addresses).

**Flutter.** A component's look is a `…ThemeData` on `ThemeData`, every member nullable: `DataTableThemeData.headingTextStyle`, `InputDecorationThemeData.fillColor` and `.labelStyle`, and `ButtonStyle`, of which "all of the ButtonStyle properties are null by default" and "the default values are defined by the individual button widgets". A member that varies with the pointer and the keyboard is a `WidgetStateProperty` (`docs/FLUTTER-PARITY.md`, the `WidgetStateProperty` row: here it is a `StyleDiff` per state). That is the model the slots already follow (`docs/ELEMENT-TREE-PLAN.md` 3.10 cites it per record). What Flutter's pages do not describe is a check: nothing in them fails when a widget paints a colour its theme data cannot reach, and a widget's defaults live in the widget. It costs the people who use it exactly what #813 and #815 report here: a look is themeable when someone remembered to add its member, and the way to find out is to try. Flutter also needs none of this for a second design language, because it has a second widget library (`docs/FLUTTER-PARITY.md`, the `ThemeData` vs `CupertinoThemeData` row).

**Jetpack Compose.** Material's components read token objects generated from Material's specification, one file per component ("GENERATED CODE - DO NOT MODIFY BY HAND", version 41.1.19), so a Material component writes no value of its own. The files are internal: a design system that is not Material wraps each component, "directly setting the values you want to alter", or implements it "from scratch". The generation holds Material's values to Material's specification. It holds nothing for anyone else's.

**.NET MAUI.** A style is setters, and a state is a named visual state of setters, so a control's look is reachable where a bindable property exists for it ("Any property referenced by a Setter object must be backed by a bindable property"). The page read describes no check that one exists for each look a control draws. **Blazor** styles with CSS and has no model of its own to read here.

**What this design does differently.** None of the three has an instrument that asks the question from the component's side. The tree has one already for the level below: `StyleCoverageSuite` (#2527) sets each style member to a second value and fails when a realizer draws the same. This is the same differential one level up: set every SLOT member to a second value, and whatever a component builds the same is a look the slot does not reach. It measures the built tree, so it cannot be fooled by how the source is written, and it asks the reverse too, which a reading of the source cannot: a slot member that moves nothing.

## The start, measured

On the tree at `cc8d74b9e`, and on `main` at `b760e2941` for what merged since.

- **The catalog is derived already.** `tests/eQuantic.UI.Native.Engine.Tests/ComponentCatalog.cs` reads every public, concrete component of every assembly beside the test that references the vocabulary, and holds how the few that plausible arguments cannot build are built (`Overrides`). `VariantMatrixTests` derives each control's axes from it (a `Variant` or a `SizeVariant` its widest constructor takes or a property sets) and draws every cell at both densities; `Coverage/variant-matrix.baseline.txt` (121 lines) lists the cells that cannot exist.
- **The families are written down already.** `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/` has one file per family, each with an `# owns:` line naming its components, and `CatalogCustomizationTests` fails on a component no family owns.
- **The slot records are derived already.** `ThemeBridge.SlotProperties()` answers every slot member of `IAppTheme`, and `ThemeSlotsTests` populates each record by reflection (`Populated`) and holds that every member crosses and is laid over by `Merge`. Twenty records, 368 members.
- **What a look is has a definition already.** `tests/Shared/StyleSurface.cs` (#2527, on `main`) enumerates every settable member of `BoxStyle` and of every vocabulary value it reaches, and the style members of every node with no child. `StyleSample` holds, for each type a member is set to whole, values that differ from a given one, tried in turn.
- **A component's own style leads its slot.** Every component resolves `XTheme.Merge(theme.X, Style)`, so what the theme's slot moves an instance's `style` moves too, and the census needs one of the two.
- **`PhotonTheme` states the slots with today's constants**, and each component carries the same value as its fallback (128 `slot?.X ?? <number>` and 103 `slot?.X ?? theme.Y` in `src/eQuantic.UI.Components`). So a second value must differ from the one `PhotonTheme` states, or a slot that IS read would look unread.

## Measured while building it

Each answer is beside the task that asked, on the tree at `57afddcb8` (today's `main` merged) on the laptop, 2026-12-20.

**1.1 The seam.** `ComponentTester` and `PhotonTester` keep their `BuildOwner` private (`MarkupHost`, `PhotonHost`), so a test cannot take the tree from them. It does not need to: `BuildOwner.Structural((component, context, _) => component.Build(context))`, then `Build(root, new ComponentContext(theme, 1f, density), width, rebuildAll: true)`, are the vocabulary's own public API, and the `Element` tree it answers says, for every position, which component's build it stands in (`ComponentElement.Component`, up the `Parent` chain) and what it holds (`Configuration`). No `IVisualNodeVisitor` of the test project was written. What the tree lacks after that build are the layers a realizer shows (`NodeElement.ShowDeferred`): the census shows an overlay's child and an anchored node's panel the way both realizers do (`BuiltTree`), and not a layout builder's or an animated builder's child, which need a room and a clock. The decision overturned here is the contained boundary: `ComponentBoundary` draws a failure surface where a component throws, and that tree compared as every look moved (see decision 1).

**1.2 The time.** One pass over every form's cells, with no realizer and no pin, was 1,449 builds in 52 ms (510 plain cells in 21 ms) before the review round widened the forms. Eleven ranks and the reverse direction's single-member themes bring the whole of `CatalogLookTests` to 16 to 18 s, the forward direction 3.5 to 5.5 s of it and the reverse 3 to 11 s. It is under the 60 s the task allowed, so the reverse direction draws both densities. Not measured on CI's runner.

**1.3 The switches.** The catalog's components hold 74 public settable `bool` members (a constructor parameter, a property, or both), and their constructors take 13 enum types besides `Variant` and `SizeVariant` (`IconButtonKind`, `DrawerEdge`, `TextEntryKind`…). The first run showed why bools alone are not enough: `IconButtonTheme.OutlineWidth` was read only when `Kind == IconButtonKind.Outline`, an enum no cell of the matrix varies, and was called dead. The forms are in decision 8: 69 plain, 40 filled, 118 flags, 433 enum values, 60 states and 73 builders and handlers given, 793 forms. Nine switch forms draw in no cell (`TitleHidden` and its field `_titleHidden` on `DatePicker`, `DateTimePicker`, `Select` and `TextInput` from the plain form, where there is no title to hide, and `Dialog.Dismissible`, whose override wraps the dialog in a page where a property of it cannot be set); each is drawn from the filled form but `Dialog`'s. None needed a line of the variant matrix's baseline: a switch that cannot be thrown draws in no cell and says nothing, and the cells the probe theme cannot draw (`MoneyInput`, `NumberInput` and `TextInput` at `Small`) are the matrix's own lines, which the census's test requires to exist.

**1.4 The handed nodes.** Of the 109 plain and filled forms, 88 nodes are handed in all; 72 are found by reference in the built tree, `Button` (1 of 1, 2 of 2 filled), `ListItem` (1 and 2) and `Dialog` (4 of 4) among them. The 16 not found are not placed: a closed layer's content (`Drawer`, `Popover`, `Tooltip`), a component that draws nothing (`CookieConsent`, `FormInput`) and a part another part replaces (a helper beside an error: `TextInput`, `MoneyInput`, `NumberInput`, `Select`, `CultureSwitcher`). No component was found to copy a handed node; two forms (`CultureSwitcher`, `MoneyInput`, filled) show a `Text` of the same words outside the handed set, and the filler gives every string `x`, so the words cannot tell a copy from a coincidence there. A copied node would be read as the component's look.

**2.5 The rule that a value differs from the probe theme's.** With it removed (the candidates asked with no stage, and the last filter gone) the test of 2.4 fails on 75 leaves, 94 (leaf, rank) pairs, 12 of them at rank 0: the first number `StyleSample` offers for a member the probe theme does not state is 4, and Photon states 4 for `ModalTheme.BottomSheetElevation`, `ModalTheme.HandleHeight`, `NoticeTheme.BannerGap`, `ProgressTheme.BarHeight`, `NavigationTheme.AppBarPaddingX`, `.CrumbGap`, `.DotGap`, `TableTheme.HeaderIconGap`, `BadgeTheme.CountPaddingX`, `CalendarTheme.HeaderGap`, `SelectionControlsTheme.CheckboxRadius` and `.SliderTrackHeight`. Such a member would have looked unread under a component that falls back to the same 4.

**3.5 The wrong walks.** Each is written in its test's comment and was tried once: attributing a node to the outermost component of the catalog fails `ALook_IsNamedForTheInnermostComponentThatWroteIt`; reading what the developer handed fails `TheDevelopersNode_IsNotTheComponentsLook`; asking with one candidate (one rank) fails `AValueTheComponentClampsAway_DoesNotHideThatTheSlotIsRead`; charging a refused value to the first leaves, and dropping a refused rank whole, fail `AValueAComponentRefuses_IsFoundAndDropped_ForThatMemberAlone`. Each fails exactly that one test of 22. The census over the real catalog also fails with a refused rank dropped whole.

**4.4 The baselines**, first written from a run that printed what it found, each entry given its family's slice, and written again after the review round (below). 751 entries: 567 looks no slot moves, 178 slot members that move nothing (of 591 leaves of 20 records) and 6 components that draw no look. The first run held 759 (555, 197 and 7).

| Family | Entries | Looks | Moves nothing | Draws no look | Slice |
|---|---|---|---|---|---|
| buttons-selection-and-progress | 185 | 121 | 64 | 0 | #2568 for `Button`, #2570 for `ControlsTheme`, #2572 |
| charts | 27 | 27 | 0 | 0 | #2577 |
| code-and-documents | 117 | 91 | 26 | 0 | #2576 |
| dialogs-menus-and-notices | 135 | 119 | 15 | 1 | #2575 |
| inputs-and-pickers | 143 | 95 | 47 | 1 | #815 (fields and `InputTheme`), #814 for the segmented controls, #2573 for the pickers and `CalendarTheme` |
| layout | 1 | 0 | 0 | 1 | `kept:` |
| lists-and-tables | 67 | 51 | 13 | 3 | #813 |
| navigation | 40 | 37 | 3 | 0 | #2574 |
| spreadsheet | 30 | 20 | 10 | 0 | #2577 |
| tree | 6 | 6 | 0 | 0 | #813 |

The slices are the table of section 6 of the plan: #2568 (slice 2, a part's look and a button's kinds), #2570 (slice 4, a control's size), #2572 (6, icon buttons, selection controls, chips and progress), #815 (7, fields), #814 (8, segmented control), #2573 (9, pickers, the calendar, the file upload), #2574 (10, navigation), #2575 (11, dialogs, sheets, menus, notices, badges), #813 (12, tables, lists, cards, trees), #2576 (14, code surfaces and documents) and #2577 (15, charts, and the spreadsheet's slot). Slices 3 (#2569, a state's shape), 5 (#2571, icon sizes) and 13 (#1383, a subtree's mode) are no family's: no entry cites them, though slice 5 will move the icon whitelist's refusals and slice 13 the code slab's literal colours. `kept:` is slice by slice's work, not this one's: this change keeps three lines, the ones no slice moves: `ConstrainedBox`, which writes no look, `ListDetail`, which places the developer's items, and `TableView`, which places the developer's cells.

**4.5 Against the plan's section 1.** Every expected entry is there, and none the plan calls delivered:

- `DataTable  Text.Role  Caption` and the content look's role, `DataTable  Box.Content.Role  Caption` (the developer's header builder: it needs the builder-given form), both #813.
- `TextInput`: the label's colour (`Box.Foreground  TextSecondary`), the focused border (`Box.BorderColor  Colors(Primary).Base`, from the `_focused` state), the error's border and caption (`Colors(Destructive).Base`), the leading glyph and placeholder (`TextMuted`, `Text.Role  BodyL`, `TextEntry.Role  BodyL`). The field's fill is NOT an entry: it is `slot?.Fill ?? theme.Surface`, which a slot moves. #815.
- `Button`: the label's role (`Box.Content.Role  Label`) and the fill and ink of every variant (`Box.Background  Colors(Primary).Base`, one per variant: the switch in `Build`), and the disabled copy of each at `@0.38` (one opacity for the whole control). The outline's width is NOT an entry: `slot?.OutlineWidth ?? 1f` moved it. #2568.
- The plan's `SegmentedControl` and the CodeBlock slab's four literal colours (`CodeBlock  Box.Background  #101418`, `#1B222B`, `Text.Color  #7C8A99`, `#C9D4DE`) are there too.

The walk had to be wrong before the baselines could be right four times, and each is in decision 1, 3 or 8: the boundary's failure surface, a refused icon size, the plain arguments' empty collections, and the focus state a component holds privately.

**4.6 Stale and unlisted.** On the tree as it is the census passes. With `DataTable`'s header role read from another slot's member (`theme.Markdown?.Body ?? TypeRole.Caption`, in both places) it fails naming `lists-and-tables.baseline.txt:10  DataTable  Box.Content.Role  Caption` and `:15  DataTable  Text.Role  Caption` as lines it no longer finds. With `TextInput`'s placeholder in a literal colour it fails naming `inputs-and-pickers.baseline.txt: TextInput  Text.Color  #123456  <reason>`. Neither change was kept.

**5.4 The reverse direction.** 178 of the 591 leaves move nothing in any form and cell at any of their second values (197 before the review round). A member is asked of every component when no component names its record as its `style` (the spreadsheet's and the sortable's slots), and a member every second value of which is refused is unmeasured, never dead. Each line's reason now says whether any component reads the member (`read by Avatar.cs, in no cell the census draws`, found by a one-off search of the sources when the lines were written) or none does (`no component reads it`: 56 ladder rungs of `IconButtonTheme`, 28 of `InputTheme`, 8 of `SegmentedTheme`). The members read and not drawn are read under a condition no form builds: the Markdown source's blocks (26), an empty state's body and action, an avatar's glyph, a consent notice, a sorted header. The A/B of the task is in 3.5's list: reading `Clamped` where a component read `OutlineWidth` names `LookProbeSlot.OutlineWidth` dead and fails `AMemberNoComponentReads_IsNamed_AndOneReadInOneVariantAloneIsNot`.

## The review round (2026-12-21)

The pre-ship review and the prover found eleven things; each has a test that fails without its fix (the A/B is in the test's comment).

1. `Dropped` was never asserted: `LookCensus.Blind` now lists it, with the cells no theme could draw, the members every value of which was refused, and the cells the matrix does not list, and the regenerator refuses while it is non-empty (decision 10). A/B: `Blind` without the dropped forms fails `AFormAControlRefuses_MakesTheCensusBlind`.
2. A regenerator run on a clean tree went red with 802 "a line sits in a family that does not own what it names": the families were read again after the removal and the owners were the old objects. The check is now `LookBaselines.Check`, by family name. A/B: judging against the families read before the removal fails `TheRegenerator_RemovesWhatIsStale_AndItsOwnRunPasses`.
3. False "moves nothing": `NavigationTheme.CrumbColor`, `SeparatorColor` and `SeparatorSize` are read between two crumbs, and the filled form held one. A filled collection holds three elements; a record no component names as its `style` is asked of every component. `NavigationTheme` went from 8 to 3 and `SheetTheme` from 18 to 10. A/B: one element fails `AMemberReadOnlyBetweenTwoItems_IsNotDead`.
4. A change of shape hid looks: see decision 1. A/B: a node in one tree alone read as moved, and children matched by index, each fail `ASlotValueThatChangesTheShape_HidesNoLook`.
5. Artefacts: decision 9. A/B: without the twin `PlacesByItsData  Box.Height  10` is an entry (`WhatTheDataDecides_IsNoLook`).
6. `EveryLeafOfEverySlot_IsMovedToAValueThatDiffersFromTheProbeThemes` walks every public property of the record types itself, compares the theme's JSON (`ThemeBridge.SerializeJson`) leaf by leaf, and compares lists by their elements. A/B: a member the census's reflection skips, and lists by reference, each fail it.
7. The 36 `InputTheme.Controls.*` lines cited #2573 and now cite #815; every `moves nothing` line takes its record's slice by a map of record to slice, and no longer the first component that styles it.
8. A component owned by two families, and a baseline file no family reads, fail by name (`AComponentOwnedTwice_AndAFileNobodyReads_Fail`).
9. A member every value of which a component refuses is unmeasured, and no longer dead (`AMemberEveryValueOfWhichIsRefused_IsUnmeasured_AndNeverDead`), and the reverse direction no longer writes the refusals it finds into the forward direction's.
10. A zero, a `false` and the first value of an enum on a member that can be unset are looks (an opacity of 0 is written by something), and every enum on a node is read but those `Anatomy` lists, each with its reason. A zero on a member that cannot be unset (a border width, a corner) says nothing: it is zero whether or not anything wrote it, a limit the reader's comment names. A/B: skipping every zero fails `AZeroWrittenOnAMemberThatCanBeUnset_IsALook`.
11. `ProbeTheme` lists the twenty slots by hand: the sentence says so, and a slot the theme gains fails `TheCensus_ReachesEveryComponentAndEverySlot` by name.

Also from this round: closed layers are shown (a tooltip's panel), optional handlers are given in a form (a chip's remove glyph), and a positioned node's offsets are anatomy.

## Decisions

### 1. The census is a differential over the built tree

For each component, each cell and each switch, the suite builds the component twice and compares the two trees node by node. It reads the tree a host holds after a frame, every component built and no realizer run, so one run holds the web, Photon and an email alike: the three realize the same tree.

A look is MOVED when its node is in both builds and its value differs (a border a width of zero removes has been reached: its width is not there any more). It is UNMOVED when both builds draw it the same. It says NOTHING when its node is in one build alone: a slot value that adds or removes a node (a divider with no inset draws no wrapper) moved the node's EXISTENCE, and the looks the node carries are no more reached for it. The children of a node are aligned by the longest common subsequence of their kinds (a node's type, and whether it holds a child, which tells a wrapper from what it wraps), not by index, so one node that exists in one tree alone does not shift every later sibling against another (review round, below).

Measured while building it (task 1.1, below): the tree is reachable through the vocabulary's own public `BuildOwner`, so no `IVisualNodeVisitor` of the test project was needed. A component that throws is built WITHOUT the contained boundary every host builds through, because the failure surface the boundary puts in its place is a tree of its own that a comparison reads as every look moved: the first run of the census said `Button` moved every look at once, and the tree it compared was the boundary's error banner.

Rejected: reading the source (a Roslyn pass that counts `TypeRole.X` and `theme.Y` outside a `slot?.… ??`). It is what section "Why" of the proposal counts with, and it is an estimate: it cannot follow a value through a helper (`ControlMetrics.Height`), it reads a derived value (`height / 2`) as a literal, and it cannot ask the reverse question at all. `docs/PRINCIPLES.md` 9 prefers the instrument that measures the thing.

### 2. The two themes differ in slot values alone

- **The probe theme** forwards to `PhotonTheme` and replaces its foundation with values that name themselves: every colour role and every colour of every variant a distinct colour, so a colour found in a tree is named by the role it was read from (`TextMuted`, `Colors(Primary).Base`, with its opacity when one was laid over it), or as a literal when it is none of them. Its slots are `PhotonTheme`'s, so every component takes the path it takes in an app.
- **The moved themes** are the probe theme with every leaf member of every slot record set to another value, a ladder's every rung and a nested slot's every member included: `StyleSample`'s candidates for the types it holds, the next value of an enum, the other value of a `bool`. A value must differ from the one the probe theme states. There is one moved theme per candidate (the suite asks until one moves the look, as `StyleCoverageSuite` does), so a candidate that a component clamps away cannot report a look as unmoved.
- A slot member whose type has no second value fails naming the record and the member. That is the question to answer when a slot gains a kind of member, and it is asked here once.
- **As built: one moved theme per RANK, and a refused value is dropped for the one member that was refused.** A moved theme moves every leaf to the rank-th of its second values (the last when it has fewer; eleven ranks, the most any leaf has), and a look is unmoved only when no rank moved it. Moving every leaf at once is what makes one build answer for the whole record, and what makes one refused value spoil it: an `Icon` is on a whitelist of four sizes, so a rank that moves any icon size to 4 or 48 makes every component that draws an icon throw, and a throw is no verdict on any look. The census finds the one leaf whose value was refused by halving the set of leaves moved at that rank until one is left (a handful of builds), refuses that value for that leaf alone, and draws the rank again. A cell no rank could draw is reported as unmeasured, and the census's test fails on it. Without the halving, the census over the real catalog fails (measured, 5.4's table).

The foundation is the same under every theme. That is the point: a look read from `theme.TextMuted` directly is reachable only by changing every muted text in the app, which is #815's complaint, so it must count as unmoved.

### 3. What is read, and what is not

Read, for every node the component built:

- every member `StyleSurface` enumerates for that node or its `BoxStyle`: colours, the type role and the type style, the corner radii, the border, the elevation and the shadows, the opacity, the transition, an icon's size, and the same inside each state's diff;
- the distances and fixed sizes of a node that holds children, which that surface leaves out because a realizer cannot fail to draw them: a flex's gap, a box's padding, a width or a height that is a number, a minimum and a maximum.

Not read, because it is anatomy or behaviour, which `docs/ELEMENT-TREE-PLAN.md` 3.10 leaves to the component: a size that is `Fill` or `Hug`, an alignment, a line limit, a clip, a cursor, a role, a label, a handler.

Not read, because it is the developer's: a node handed to the component. Before the build, the suite collects every node reachable from the instance's constructor arguments and properties, by reference, and the walk skips each and what it holds. A `Text` the developer built keeps the role they gave it under both themes, and it is not the component's look.

A member at its type's default under every theme says nothing and is not an entry.

As built: a node that holds children is read for the colours, corners and insets it carries as well as the distances and fixed sizes, because a `Row` with a `Background` is a surface the theme can no more reach than a `Box`'s. What is anatomy is one table, `Anatomy`: the alignments, the cursor and the hit behaviour by type, and by name the clip, the line limit, the heading level, the flex factor, the grid cell, an index, the bounds a drag moves between, a breakpoint and the flags a field behaves by. A member the vocabulary gains is a look until it is listed there, which is the safe side: it appears as an entry.

### 4. An entry names who wrote the look

`<Component>  <Node>.<Member path>  <value>`, two spaces apart: `DataTable  Text.Role  Caption`, `TextInput  Box.Foreground  TextSecondary`, `Button  Box.BorderWidth  1`.

- The component is the innermost component of the catalog whose build made the node: a dialog's button is the button's entry, listed once, however many components draw one.
- The value is written as the probe theme names it: a role's name for a colour, the role for a type, the number for a distance.
- An entry is the set of cells it occurs in collapsed to one line. A count would move with every cell added to the matrix.

### 5. The other direction: a slot member that moves nothing

For every leaf member of every slot record, a theme that moves that member alone is drawn against the probe theme, over the components the record styles: those whose `style` parameter is that record's type, which `CatalogCustomizationTests` already reads, and every sized control for `Controls`. A member that changes no tree in any cell is an entry of the family's file: `<Record>.<Member>  moves nothing`. It is either dead, or read only in a condition no cell draws, and both are worth a line.

### 6. Baselines per family, written by hand, that only shrink

`Coverage/catalog-look/<family>.baseline.txt`, one per family, the families read from the `# owns:` lines of `catalog-customization/`, so ownership is stated once. Each entry carries its reason: the issue of the slice that moves it (`#N`), or `kept:` and why the look is the component's own. The rules are `CatalogCustomizationTests`' own, and the suite reuses its reader where it can: an undecided reason fails, a stale entry fails until the file is regenerated, the regenerator (`EQ_UPDATE_CATALOG_LOOK=1`) removes and never writes.

The first baselines are written once, from a run that prints what it finds, each entry given the issue of its family's slice of the feature's plan. Deciding `kept:` is that slice's work, not this one's: this change measures.

### 7. The suite proves itself on components of its own

A probe assembly holds four components and one slot record, as `CatalogCustomizationTests` has its `Probe`: one that writes `TypeRole.Caption` beside its slot, one that reads its slot for the same text, one that is handed a `Text` with a role of its own, and one whose slot has a member it never reads. The suite must list exactly the first and the fourth's member, and nothing for the other two.

### 8. A control is drawn in FORMS, because plausible arguments draw almost nothing

Measured at the first run: with the arguments the variant matrix builds with (an empty collection, a zero count, a flag at rest, a builder that answers nothing), 11 of the 69 controls draw no look at all and many draw a fraction of theirs. A `DataTable` with no column draws no header, so `DataTable  Text.Role  Caption`, the first entry the plan expects, was not there: "an expected entry that is missing is a defect of the walk before it is a finding". So `ControlForm` draws each control in forms, all derived:

- **plain**, every cell: the matrix's own arguments;
- **filled**, every cell: each collection parameter holds three distinct elements (so the first, the middle and the last differ: a separator between two items is read), each of them holding three numbers where it holds a list of them, each integer is one more, each builder the control requires answers a word, and each word or node the control may go without (a title, a helper, an error) holds one. The machinery is `FactoryArguments.TryVary`, which the factories' conformance suite varies arguments with. A builder the control may go without is left alone: filling `DataTable.headerBuilder` would replace the very header the census exists to read;
- **a switch thrown**, in the first cell that draws, from the plain form and from the filled one (a filled control that shows an error draws no focus border, and a plain one draws no error): each `bool` flipped, each enum (but `Variant` and `SizeVariant`, which the cells are) set to each other value, and each optional builder given;
- **a state flipped**, the same way: each `bool` field a component declares (`_focused`, `_titleHidden`), turned on before the first build. A stateful component's state is its fields, and a focus border is drawn only then.

The overlays a tree holds are shown as a realizer shows them, and closed ones too (an overlay's child, an anchored node's panel): a look a component writes for a panel nobody has opened is as much a look. A layout builder's and an animated builder's child need a room and a clock and are not shown: none of the 109 plain and filled forms measured holds one.

### 9. What the data decides is layout, and a placement is anatomy

Found by the pre-ship review: `BarChart  Positioned.Top  -8` and the plot's data-driven sizes were entries, and slice 15 would have read them as work. A value that changes when only the data changes is not a look. Each form that holds data (a collection's elements, a required `float` or `double`) has a TWIN, the same form with the same shape and other numbers (`ControlForm.Twin`: 34 of the 793 forms), and a look that differs between a form and its twin is read as moved. A count and an index are no data (they decide which part is drawn). A positioned node's offsets are placement and anatomy (`Anatomy`: where a node sits in its stack, as an alignment says where a text sits in its line). What is left of `BarChart`'s 27 entries are constants the component writes: the axes' widths (`MinValueAxisWidth`, `CategoryAxisWidth`), its gaps, the legend swatch, the bars' end radius and its colours and type.

### 10. The census says when it is blind

`LookCensus.Blind` lists what it could not see: a form a control refused whole (its looks are not read, and their baseline lines would read as no longer found), a cell no theme could draw, a slot member every second value of which was refused (no verdict: never "dead"), and a cell the probe theme cannot draw that the variant matrix does not list. While anything is listed the census's test fails and the regenerator (`EQ_UPDATE_CATALOG_LOOK=1`) removes nothing. The regenerator removes first and judges the files as they are afterwards, by the NAME of the owning family, so its own run passes. A component two families own, and a baseline file no family of the same name reads, fail by name.

## Risks

- **Time.** Measured (task 1.2): one pass over every form's cells is 1,449 builds in 52 ms, and the whole of `CatalogLookTests` is 16 to 18 s on the laptop, both directions included. The reverse direction does not need to draw one density.
- **A look moved for another reason.** Only slot values differ between the themes, so a difference has no other cause.
- **A slot that is read and looks unread.** Guarded by decision 2 (a value differs from `PhotonTheme`'s, and several candidates are tried), and proved by decision 7's second component.
- **The first baselines are long.** The source count suggests hundreds of entries. They are the measured start the feature's plan asks for, and each family's slice shrinks its own file.

## Not in this change

Any change to a component, a slot record or a theme. `PartStyle` and what follows are slices 2 to 15 of the plan.
