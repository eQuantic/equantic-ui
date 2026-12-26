# Navigation takes every part's look from the theme

Designs #2574 (slice 10 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue of
feature #2452 of epic #1035. It is the whole family's design, as
`icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme` was for #2572: measured against what fidelity
to the authors needs, the family is 32 points and not the plan's 8, so it is delivered in five slices (`design.md`,
"The slices"), each with a change of its own that takes over its task group and its requirements from this one.

## Why

`NavigationTheme` holds 60 loose members, 43 of them numbers (`src/eQuantic.UI.Primitives/Theme/NavigationTheme.cs`):
a tab's label is five members, a destination's pill four, and no state is a member. The nine components write the
rest themselves: 37 looks and 3 dead members in the census
(`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/navigation.baseline.txt`), the selected tab's colour and
the selected destination's pill among them (`theme.Colors(Variant.Primary)` in `Tabs.cs`, `BottomNavigation.cs`,
`NavigationRail.cs`, `Pagination.cs`).

So a design language cannot say its own navigation. Read in Google's sources on 2026-12-26, Material 3's primary tab
has an indicator as wide as its label that slides to the next tab, a label in one colour at rest and another under the
pointer, and a state layer in a third; its navigation bar's indicator grows from its centre behind an icon that does
not move; its medium and large top app bars cross-fade two titles of two type roles as the page scrolls, one of them on
a curve of its own. `MaterialTheme` states an older Material in numbers: a bar of 80 where the token file states 64,
indicators of 64 by 32 where it states 56 by 32, and none of the colours by state. Three of those looks the SDK cannot
draw at all today, and this change closes each by changing the SDK.

## What Changes

- **The slot is a record per component, and a part is a `PartStyle`.** `NavigationTheme` holds `Tabs`, `Bar`, `Rail`,
  `AppBar`, `Breadcrumb`, `Pagination` and `PageIndicator`; each states its parts at rest and, as sets laid over,
  selected. The 60 loose members go. `NavigationTheme.Default` states what the nine components draw today, in roles,
  and `PhotonTheme` answers it.
- **A box glides from where the box of its tag last stood** (`Hero`, `HeroScope`): the capability under a tab's
  indicator that slides, a thumb that travels between segments of unequal width, a highlight that follows a choice. New
  nodes, drawn by every realizer.
- **A tab's indicator takes the width its slot states**, the tab's or the label's, and a strip states what it does
  when its tabs do not fit (`TabsOverflow`: cut each label, or scroll).
- **A destination's indicator is a box of its own behind the icon**, so it states another size selected than at rest
  and grows about its centre, under a state layer where a theme states one.
- **An app bar states its sizes, its title's alignment and how its title collapses** (`TitleCollapse`: one title that
  shrinks, or two that cross-fade), takes a `subtitle`, and **a collapse's blend takes a curve**
  (`BoxStyle.CollapseCurve`).
- **`MaterialTheme` states Material 3's tabs (primary, and secondary as a named style), navigation bar, navigation
  rail and top app bars (small, centre-aligned, medium, large, and the flexible ones as named styles)** from the token
  files of Compose's Material 3 at 41.1.19, with every colour by state.

## For an app

An app that states no navigation slot writes nothing, and under `PhotonTheme` is drawn as it was. One that states a
member writes the part: `new NavigationTheme { TabHeight = 60 }` is
`new NavigationTheme { Tabs = new() { Container = new() { Height = 60 } } }`. `SliverAppBar` and `AppBar` gain
`subtitle:`, and `SliverAppBar` gains `size:`. None of the five apps measured states a member of this slot (searched on
2026-12-26: Cura, falei.pt, the company site, Family, Auth), so no app meets a migration line today.

Under `MaterialTheme` the navigation is Material 3's, which moves what an app sees: the bar is 64 tall, the selected
label takes the secondary colour, the tab's indicator is as wide as its label and slides.

## Capabilities

### Modified Capabilities

- `theme-slots`: navigation's records, parts and sets; the order they are laid in; the slot's default; Material's
  navigation.
- `catalog-look`: the nine components write no look.
- `motion`: a box glides from where the box of its tag last stood.
- `scrolling`: a collapse's blend takes a curve; a bar's sizes; a bar that cross-fades two titles and is one heading.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `Hero`, `HeroScope`, `BoxStyle.CollapseCurve`; `NavigationTheme` and its
  seven records, `TabsParts`, `DestinationParts`, `TabIndicatorSize`, `TabsOverflow`, `TitleAlignment`,
  `TitleCollapse`; `PhotonTheme`. `IVisualNodeVisitor` gains two members, so every realizer draws them or fails the
  build.
- **Components**: `Tabs`, `BottomNavigation`, `NavigationRail`, `AppBar`, `SliverAppBar`, `NavigationToolbar`,
  `Breadcrumb`, `Pagination`, `PageIndicator`. The keyboard, the roles and what a screen reader hears do not change.
- **Material**: the slot, `MaterialNavigation` (`MaterialTabs.Secondary`, `MaterialAppBars.CenterAligned`,
  `.MediumFlexible`, `.LargeFlexible`).
- **Realizers**: the web realizer and its TypeScript twin (the two nodes, the collapse curve), a module of the runtime's
  set for the glide, Photon's measure and emit walks and `TransitionState`, the email realizer (the nodes drawn in
  place). **Runtime**: `shared/theme-slots.ts`, the generated design system, the transpiled components, the served
  runtime's delta.
- **Public surface**: moves in `eQuantic.UI.Primitives`, `eQuantic.UI.Components`, `eQuantic.UI.Material`,
  `eQuantic.UI.Web` and the native assemblies. **Developer surface outside C#**: does not move.
- **The pins**: under `PhotonTheme` the variant matrix does not move for seven of the nine components. The bar's and
  the rail's markup moves once, and their pixels do not (`design.md`, D5): the issue's "the matrix's pins do not move"
  is wrong for those two, with the evidence there.
- **Principles** (`docs/PRINCIPLES.md`): 4 (written once, realized per target, held by the visitor and
  `StyleCoverageTests`), 5 (no target's word: `Hero` is Flutter's, a collapse's curve is named for what it eases), 6
  (Flutter first), 13 (the loose members go, nothing is kept beside the parts), 14 (four gaps of the SDK closed by
  changing it, none worked around) and 15 (a component writes no look). It bends none.
