# Design: navigation takes every part's look from the theme

Issue #2574, slice 10 of #2452's plan. Written on 2026-12-26 against the branch
`feat/navigation-takes-every-parts-look-from-the-theme` at `6fb67b4f0`, with #815, #814, #3010, #3011 and #2728 with
#3012 read as designed and assumed landed, and revised on 2026-12-27 over the `Hero` of #1561 (pull request #3107, read
at `refs/epic/pr-3107`, `dddf42571`, which is not in this tree). Nothing was built and no suite was run: every claim about the tree names its
file, every claim about another system names its page under "Sources", each read on 2026-12-26, and what nobody read
or measured is marked so.

## Prior art

### Flutter (read: `tabs.dart`, `tab_bar_theme.dart`, `navigation_bar.dart`, `navigation_bar_theme.dart`, `navigation_rail_theme.dart`, `app_bar.dart`, `app_bar_theme.dart`)

- **One theme per component**, every member nullable: `TabBarThemeData` (`indicator`, `indicatorColor`,
  `indicatorSize`, `dividerColor`, `dividerHeight`, `labelColor`, `labelStyle`, `unselectedLabelColor`,
  `unselectedLabelStyle`, `overlayColor` as a function of the states, `tabAlignment`, `indicatorAnimation`),
  `NavigationBarThemeData` (`height`, `indicatorColor`, `indicatorShape`, `labelTextStyle` and `iconTheme` as functions
  of the states, `overlayColor`), `NavigationRailThemeData` (a selected and an unselected label style and icon theme,
  `useIndicator`, `minWidth`), `AppBarThemeData` (`backgroundColor`, `scrolledUnderElevation`, `centerTitle`,
  `titleSpacing`, `toolbarHeight`, `titleTextStyle`, an icon theme for the leading slot and one for the actions).
  Why: it grew a member at a time. What it costs: three vocabularies for "selected" in four themes (a second member,
  a function of the states, a second theme object), and sizes a theme cannot say: the navigation bar's indicator is
  `_kIndicatorWidth = 64` and `_kIndicatorHeight = 32`, constants of `navigation_bar.dart`.
- **The tab's indicator is painted, not laid out**: `_IndicatorPainter` draws one decoration between the tabs' rectangles
  as the controller's animation runs. `TabBarIndicatorSize` is `tab` or `label`, the primary tab bar takes `label`, and
  an indicator of the label's size moves on `TabIndicatorAnimation.elastic` (it stretches), one of the tab's size on
  `linear`. What it costs: the indicator belongs to one widget, and nothing else in an app can slide a mark that way.
  Its general answer to "a box that travels from one place to another" is `Hero`, which flies a tagged child from the
  rectangle it had to the one it has, between two routes. A flight is an entry of the overlay of the navigator the
  routes belong to (`heroes.dart`, `manifest.overlay.insert`), and a `HeroControllerScope` is "an inherited widget to
  host a hero controller", which "will be picked up by the navigator in the child subtree" (`navigator.dart`): Heroes
  are matched, and drawn, per navigator.
- **A collapsing bar is two things**: `FlexibleSpaceBar` scales ONE title by `expandedTitleScale` (Material 2's), and
  `SliverAppBar.medium` and `.large` draw TWO, the expanded one in the flexible space and the collapsed one shown by an
  `AnimatedOpacity` of 500 ms on `Cubic(0.2, 0.0, 0.0, 1.0)` once the bar has collapsed, a timed fade and not one that
  follows the scroll.

`docs/FLUTTER-PARITY.md`'s rows for `ThemeData`'s component themes and `SliverAppBar` stand. What this design does
better: one shape for every part and state (a `PartStyle` and a set laid over), sizes a theme states, a slide any
component can use, and a census that fails when a component writes a look.

### Jetpack Compose's Material 3 (the author's reference; `androidx-main`, tokens `VERSION: 41.1.19`)

- **Tabs** (`TabRow.kt`, `Tab.kt`). One indicator, a child of the row's layout, placed by `tabIndicatorOffset(index,
  matchContentSize)`: its offset and its width each animate to the selected tab's on
  `MotionSchemeKeyTokens.DefaultSpatial`. A primary row matches the content's width (the label's intrinsic width less
  the 16dp padding at each side, never under 24dp); a secondary row takes the tab's. A divider is drawn under the
  tabs. The label's colour glides on `DefaultEffects` when the tab becomes selected and on `FastEffects` when it stops.
  A scrolling row gives a tab at least 90dp and starts 52dp from the edge. A tab with an icon over its text is 72dp
  where the token states 64.
- **The navigation bar** (`NavigationBar.kt`, `ShortNavigationBar.kt`, `NavigationItem.kt`). The indicator is a box of
  its own behind the icon, laid out at `totalIndicatorWidth * progress` and placed at the centre, its alpha the same
  progress, on `DefaultSpatial` (the older `NavigationBar` uses `DefaultEffects` for the alpha and `FastSpatial` for
  the width). The ripple is a second box of the indicator's FULL size, "the indicator has a width-expansion animation
  which interferes with the timing of the ripple, which is why they are separate composables". The icon's and the
  label's colours glide on `DefaultEffects`. `NavigationBar` is `TallContainerHeight` (80dp) and `ShortNavigationBar`
  `ContainerHeight` (64dp), with the same 56 by 32 indicator.
- **Top app bars** (`AppBar.kt`). A one-row bar animates its container to the scrolled colour, on `DefaultEffects`, once
  content is under it (`overlappedFraction > 0.01`), and draws no shadow. A two-row bar (medium, large) draws two
  titles: the top one's alpha is `TopTitleAlphaEasing = CubicBezierEasing(.8, 0, .8, .15)` of the collapsed fraction,
  the bottom one's `1 - fraction`, the container's colour `FastOutLinearInEasing` of the fraction, and the title's
  semantics move from the bottom row to the top at one half. The paddings are the code's: 4dp at the bar's sides, 12dp
  before a title nothing leads, 24dp under a medium bar's expanded title and 28dp under a large one's.

What it costs the person who uses it: every one of these is internal to its composable, so another design system
writes another tab row.

### .NET MAUI and Blazor

- **MAUI** (`Shell.cs`, `TabbedPage.cs`, `NavigationPage.cs`, `Page.cs`) states colours and lets the platform draw:
  `Shell.TabBarBackgroundColor`, `TabBarForegroundColor`, `TabBarTitleColor`, `TabBarUnselectedColor`,
  `TabBarDisabledColor`, `TitleColor`, `NavBarHasShadow`; `TabbedPage.BarBackgroundColor`. No part has a size, a type
  or a state a theme can say, and an app that wants its own draws its own bar.
- **Blazor** has no navigation components of its own (its templates' menu is CSS). Fluent UI Blazor's `FluentTabs`
  states `Orientation`, `Size` and `ShowActiveIndicator`; the look is the web component's stylesheet.

### The design systems, for which parts each has and what a state changes

| System | Tabs | Bars of destinations | The bar at the top | Read in |
|---|---|---|---|---|
| Material 3 | container, label, icon, indicator (label-wide and sliding, or tab-wide), divider; a colour per part for active and inactive by rest, hover, focus and pressed; a state layer in another colour | container, indicator, icon, label, badge; selected by an indicator that grows and by colour; icon over label, or beside it on a wider window | container, leading icon, title, subtitle, trailing icons; four sizes; a colour once content scrolls under it; two titles that cross-fade | the token files and Compose's source |
| Fluent 2 | four appearances (`transparent`, `subtle`, and two circular ones), three sizes, horizontal or vertical; an indicator per tab that travels from the last tab's rectangle by a transform, on `durationSlow` and `curveDecelerateMax`; an unselected tab shows a neutral indicator under the pointer; disabled is a colour | (`Nav`, not read past its shared styles) | none of its own | `useTabStyles.styles.ts`, `useTabAnimatedIndicator.styles.ts` |
| Apple | no values published; segmented controls for a view's tabs | a tab bar: icon, label "beneath or beside" by size class, a badge ("a red oval containing white text"), a tint for selected and one for unselected; more tabs than fit become a More tab; in iOS 26 the bar can minimize as the page scrolls | title on the leading edge or centred, a large title that "transitions to a standard title as people begin scrolling" | `tab-bars.json`, `toolbars.json` |
| Carbon | line and contained tabs; the selected one a 2px bottom border in `$border-interactive`; tabs that do not fit scroll, with a button at each end | (UI shell, not read past its files) | a header of its own | `_tabs.scss` |
| Polaris | a tab is a pill: `bg-fill-transparent-hover`, `bg-fill-transparent-selected`; no indicator; tabs that do not fit go under a disclosure tab | none | none | `Tabs.module.css` |

Two things the table decides. **How a tab is marked selected is values**: an underline (Material, Fluent, Carbon), a fill
(Polaris, Fluent's circular ones, Carbon's contained), so the slot states a `Tab` and an `Indicator` part and no set of
marks. **A mark that travels is general**: both authors that publish a web implementation, Google's Material Web
(`tabs/internal/tab.ts`) and Microsoft's Fluent UI React, keep an indicator in every tab and move the newly selected
one from the last one's rectangle. That is what the `Hero` of #1561 does for any tagged node, and D2 is written on it.

## The start, measured

- `NavigationTheme`: 60 members, 43 `float?`, 11 `ColorToken?`, 5 `FontWeight?`, 1 `int?`
  (`src/eQuantic.UI.Primitives/Theme/NavigationTheme.cs`). `MaterialTheme.Navigation` states 28 of them, none a colour.
- The census: 37 looks no slot moves and 3 members that move nothing, each tagged `#2574`
  (`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/navigation.baseline.txt`).
- **A tab's indicator belongs to its tab and does not slide**: `Tabs.Build` adds, to every cell, a track with a bar inside
  it when the tab is selected. Its own summary says "v1 fences: Scrollable mode (edge-fade gradient), the indicator
  TRANSLATION between tabs". Tabs share the strip equally (`Flexible`), and a label is one line cut with an ellipsis.
- **A destination's pill is the box that holds its icon** (`BottomNavigation.Build`, `NavigationRail.Build`): its fill
  appears when selected and at 0.4 under a press. No hover is written, where spec B4 gives one.
- **A collapsing bar scales one title**: `SliverAppBar.ExpandedTitle` scales the title by
  `FlexibleSpaceBar.ExpandedTitleScale` and blends to 1 with `BoxStyle.Collapsed`. A collapse blends each member in
  proportion to the fraction, with no curve: the web writes `calc(from + (to - from) * var(--eq-collapse, 0))`
  (`src/eQuantic.UI.Web/CollapsedLook.cs`), and `--eq-collapse` is published by the runtime each frame.
- **A bar's title is at the start**: `AppBar`'s summary says "titleAlign Platform (iOS center) joins the platform
  services".
- **What already glides.** A box's fixed width that a rebuild changes glides in layout on Photon
  (`GlideChannel.Width`) and is a CSS transition on the web. A table's mark glides its four edges where the grid puts
  it (`TableViewCell.Glide`, `MeasureVisitor.Table.cs`, "as Flutter's `AnimatedPositioned` lays its child out"), for
  a grid alone. `Transform2D.FractionalTranslate` moves a box by a fraction of its own size, which slides a mark
  between places of EQUAL width and no other.
- **A `Hero` is built, in another lane** (#1561, pull request #3107, ready and not in this tree): D2 reads it member by
  member. Photon's own handoff asks for the travel: "Indicator = 3dp rrect bar (top corners rounded), Primary — drawn
  once, translated between tabs", "Indicator slides Base 200ms standard, stretching ~15% mid-flight"
  (`docs/design/Photon DS - Phase B.dc.html`, B5).
- `CustomMultiChildLayout` could place an indicator under a label, and its children are "hidden until the browser
  places them": a tab strip drawn with it would show nothing in the server's first paint. Not taken.
- **The plan and the issue against the tree.** The issue's "today its bar is 80dp where the tokens read state 64" is
  right about the token file and leaves out that Compose keeps both: `NavigationBar` at `TallContainerHeight` (80) and
  `ShortNavigationBar` at `ContainerHeight` (64). The issue's "the matrix's pins do not move" cannot hold for the bar
  and the rail (D5), nor for the tab strip, whose indicator becomes a `Hero` (D3). The plan's slice 10 depends on
  slices 2 and 3; it also needs #1561, an extension of it (D2) and #2728.
- No app states the slot: Cura, falei.pt, the company site, Family and Auth were searched for `NavigationTheme`, and
  only Auth names it, to forward a theme's own.

## Decisions

### D1. The slot: a record per component, parts at rest and sets laid over

```csharp
public sealed record NavigationTheme
{
    public TabsTheme? Tabs { get; init; }
    public DestinationsTheme? Bar { get; init; }           // BottomNavigation
    public DestinationsTheme? Rail { get; init; }          // NavigationRail
    public AppBarTheme? AppBar { get; init; }              // AppBar, SliverAppBar
    public BreadcrumbTheme? Breadcrumb { get; init; }
    public PaginationTheme? Pagination { get; init; }
    public PageIndicatorTheme? PageIndicator { get; init; }
    public static NavigationTheme Default { get; }         // what the nine components draw today, in roles
}

public sealed record TabsTheme
{
    public PartStyle? Container { get; init; }             // the strip: its height, fill, padding
    public PartStyle? Divider { get; init; }               // the line under the tabs; drawn where a layer states it
    public TabsParts? Rest { get; init; }                  // every tab, and one that is not selected
    public TabsParts? Selected { get; init; }              // laid over the selected tab
    public TabIndicatorSize? IndicatorSize { get; init; }  // Tab, Label
    public float? IndicatorInset { get; init; }            // from each end of what the indicator spans
    public float? IndicatorMinWidth { get; init; }
    public MotionSpec? IndicatorMotion { get; init; }      // the indicator's flight; the theme's flight role where none
    public float? IndicatorStretch { get; init; }          // the part of its length it gains at the middle of a flight
    public TabsOverflow? Overflow { get; init; }           // Truncate, Scroll
    public float? MinTabWidth { get; init; }               // of a tab in a strip that scrolls
    public int? LabelMaxLines { get; init; }
}
public sealed record TabsParts { PartStyle? Tab, Label, Indicator; }

public sealed record DestinationsTheme
{
    public PartStyle? Container { get; init; }             // the bar or the rail: its size, fill, elevation, edge, padding
    public DestinationParts? Rest { get; init; }
    public DestinationParts? Selected { get; init; }
    public float? IndicatorLabelGap { get; init; }
    public float? ItemGap { get; init; }                   // between destinations
    public float? HeaderGap { get; init; }                 // under a rail's header
}
public sealed record DestinationParts { PartStyle? Item, Indicator, StateLayer, Icon, Label; }

public sealed record AppBarTheme
{
    public PartStyle? Container { get; init; }             // the toolbar: its height, padding, fill
    public PartDiff? Scrolled { get; init; }               // what the container takes once content is under it
    public PartDiff? Collapsed { get; init; }              // what a collapsing bar's container blends to
    public Curve? CollapseCurve { get; init; }             // the curve of that blend
    public PartStyle? Leading { get; init; }               // the ink and the icon size handed to the leading slot
    public PartStyle? Actions { get; init; }               // and to the actions
    public PartStyle? Title { get; init; }
    public PartStyle? Subtitle { get; init; }
    public TitleAlignment? TitleAlignment { get; init; }   // Start, Center
    public float? TitleInset { get; init; }                // before a title nothing leads
    public float? TitleGap { get; init; }
    public TitleCollapse? Collapse { get; init; }          // Scale, Crossfade
    public Curve? TitleFadeCurve { get; init; }            // the toolbar's title, under Crossfade
    public SizeStyles? Expanded { get; init; }             // per size: the bar's expanded height and the padding about its title
    public SizeStyles? ExpandedTitle { get; init; }        // per size: the expanded title's type and ink
    public SizeStyles? ExpandedSubtitle { get; init; }
}
```

`BreadcrumbTheme` is `Crumb`, `Current` (laid over the last crumb), `Separator`, `SeparatorGlyph` (an `IconGlyph`,
which crosses in a slot since #814) and `Gap`. `PaginationTheme` is `Page`, `Selected` (laid over the current page),
`Ellipsis`, `Step` (a `ButtonTheme`, the steps' `style:`), `Gap` and `StepGap`. `PageIndicatorTheme` is `Dot`,
`Selected`, `Readout` and `Gap`.

**The order a part's look is laid in**, written once for the family as `SelectionParts.Lay` is for the selection
controls: layer by layer (the SDK's `Default`, the theme's slot, the nearest `Theme`'s, the instance's `style:`) the
part at rest, then `Selected` across the same layers where the part is selected. Inside a part, hover, focus, pressed
and disabled are its own diffs, so "selected and hovered" is the hover of the selected look, which is how Material's
token files name it (`ActiveHoverLabelTextColor`). Each part is a box inside the destination's or the tab's
`Pressable`, so it takes that control's states (#1391, #2602).

**A colour that follows the instance's variant** is a role: `PageIndicator` keeps its `variant`, and its selected dot
is `ColorRole.Base`, resolved for it (`PartStyle.ApplyTo(box, theme, variant)`).

**The instance's `style:` stays the family's record**, as the selection controls kept theirs: nine signatures do not
move, and `NavigationTheme.Merge(theme.Navigation, Style)` stays the one line. A `style:` of the component's own
record is weighed under "Open".

**A kind is a named style** (C4): `MaterialTabs.Secondary`, `MaterialAppBars.CenterAligned`,
`MaterialAppBars.MediumFlexible` and `.LargeFlexible` are `NavigationTheme`s of the package, handed as `style:`.

### D2. The indicator flies on the `Hero` #1561 built, inside a `HeroScope`

A first form of this design proposed a `Hero` of its own. Another lane had built one: #1561, pull request #3107. Its
rule is general, "a tag that left and arrived in one commit flies from the box it left to the Hero that arrived"
(`HeroFlights`, its summary), on any commit and not only a navigation: the browser reads "which Heroes a write takes
away and brings" (`heroes.ts`, its header), and Photon decides at the end of each frame from the Heroes that left the
tree and those that arrived (`HeroClock.Commit`). So this design builds on it, and adds to it the one thing it lacks.

**What that Hero already gives a tab's indicator, read in its code.**

| Question | Answer | Where |
|---|---|---|
| Does an indicator that is a `Hero` only in the selected tab fly when the selection moves? | Yes, on both targets: the Hero at the old tab's position leaves and one at the new tab's arrives in the same commit, and `HeroFlights.Commit` pairs them by tag. A Hero that keeps its position is on neither side and never flies. | `HeroFlights.Commit`; `HeroClock.Commit`, `.Decide`; `heroes.ts`, `commit` |
| Reduce Motion | Nothing flies: the arriving indicator fades in at its own place over `Motion.ReducedCrossfadeMs`, 120 ms. Material Web does the same (a keyframe from an opacity of 0 where `shouldReduceMotion()`, `tab.ts`); Fluent turns the transition off (`transitionProperty: 'none'` under `prefers-reduced-motion`, `useTabAnimatedIndicator.styles.ts`); Apple publishes no value for it. | `HeroFlight.Reduce`, `.OpacityAt` |
| A second press during a flight | Handled: "a flight whose destination leaves ends with that commit. Another Hero of its tag that arrives in it flies on from the box the flight had reached". | `HeroFlights.Commit`, `turned` |
| Its motion | `Hero(motion:)`, a `MotionSpec`, else the theme's `MotionRoles.Flight` (300 ms on the standard curve in the handoff, 500 ms in `MaterialTheme`). | `HeroClock.MotionOf`; `MotionRoles.cs` |
| An indicator whose width changes on the way | The default flight draws the ARRIVING Hero's picture, "scaled uniformly to cover the in-flight box, centred and clipped": an indicator on its way from 80 to 160 wide would show the middle of the wide one, its ends square until it lands. `Hero(shuttle:)` answers it with no change: the strip's shuttle draws the indicator's own box, laid out at `HeroShuttle.Size` on every frame, so its corners are its own all the way. | `HeroPicture.cs`; `HeroShuttle.cs`; `HeroFlight.Shuttle` |
| A stretch on the way | `Hero(path:)`: a `FlightPath` is the box at a progress, a function a component writes. | `FlightPath.cs`; `HeroFlight.BoxAt` |

**What is missing, each with its evidence.**

1. **What names the strip.** "A tag names one Hero on a screen": `HeroFlights.Commit` counts a tag over everything that
   left and everything that arrived in the commit (`Shown(departures, tag)`), and with two on a side "none of them
   flew" and the developer is told. Two strips that change in one commit do exactly that: Material's primary tabs over
   secondary ones, where choosing a primary tab replaces the secondary strip, and a navigation between two pages that
   each hold a strip, where the tag is on one Hero a side and the indicator would fly from one page's strip to the
   other's. A strip cannot derive a tag of its own: `Tabs` is stateless, `ComponentContext` exposes nothing of its
   position (`UiComponent.cs`), and its labels are not unique to it.
2. **A flight is drawn above everything.** "Every shuttle SHALL be drawn above the page and above every overlay layer
   the page shows" (#1561's `motion` delta), "over all the frame drew" (`HeroClock.DrawFlights`), "in a layer of its own
   over everything the page has" (`heroes.ts`), and the pictures are taken "outside every clip"
   (`EmitVisitor.Heroes.cs`). That is right for a picture between two screens and for an underline in a strip that
   stands still. It is wrong in a strip that scrolls (`TabsOverflow.Scroll`): an indicator that flies from a tab
   scrolled out of view starts outside the strip and crosses whatever stands beside it. And it is wrong for any mark
   drawn UNDER content: a pill that travelled between a bar's destinations, or a thumb between segments (#814's G4),
   would fly over their icons and labels.

**The smallest change that closes both: `HeroScope`, Flutter's `HeroControllerScope`.**

```csharp
public sealed class HeroScope : SingleChildNode   // layout-transparent
{
    public HeroScope(VisualNode child);
}
```

- **A tag is matched inside the scope the Hero stands in.** `HeroSide` gains the scope's position (null for the
  screen, which is the outermost scope), and `HeroFlights` pairs and counts a tag among the Heroes of one scope. A Hero
  inside a scope flies to a Hero of its tag in the same scope and to no other, so "a tag names one Hero on a screen"
  becomes "in a scope". A scope that leaves takes its Heroes with it: a strip on a page that leaves does not fly to
  the next page's.
- **A flight between two Heroes of a scope is drawn in the scope's own layer**: over what the scope holds and under
  what is drawn after it, cut where the scope is cut, and moving with it. So a strip that scrolls puts its scope
  inside what scrolls, and a component whose mark belongs under its labels puts its scope around the marks alone,
  under the labels: where the scope stands in the tree is where its flights are drawn, and no other knob is needed.
- Everything else is that Hero's: the motion, the path, the shuttle, the placeholder, Reduce Motion, a second press,
  a Hero inside a Hero.

**Each target.** The engine's change is `HeroSide`'s member and the filter in `HeroFlights.Commit`, transpiled as the
rest of it is. Photon: the paint walk marks the scope's end in the display list, as it marks a Hero's place
(`HeroClock.Drew`, `DrawingPlace`), and `HeroClock` draws that scope's shuttles there, inside the clips and the
transform in force, where it draws the screen's at the frame's end. The web: the scope's flights go in a layer inside
the scope's element, which steps out of the document around each write as #1561's placeholder does
(`before-write.ts`, `after-write.ts`) and is cut by the nearest box that clips, by the same means. An email draws a
scope's child and no flight. The guard is the visitor: `IVisualNodeVisitor` gains `Visit(HeroScope)`.

**Whose it is.** It changes #1561's engine, its two realizers and two sentences of its spec, so it is better filed
beside #1561, under #193 (motion), than done inside a slice of this family: one owner for one artifact. It is 5 points
(the engine's filter, a layer per scope on each target, the twins, a cross-pin and a browser test), where the Hero this
design first proposed was 8. N2 depends on it and on #3107.

### D3. Tabs

The anatomy, for every theme: the strip (`Container`) holds one cell per tab (`Tab`, the `Pressable`'s surface), which
holds the content (`Label`) and, where the layers state one, the `Indicator` at the cell's bottom edge; a `Divider`
under the cells where a layer states one.

- **`IndicatorSize`**. `Tab`: the indicator spans the cell less `IndicatorInset` at each end, today's tree. `Label`:
  it spans the content's box, never under `IndicatorMinWidth`, drawn at the cell's bottom edge; the content's box is a
  child of the cell that hugs, and the indicator is anchored to it (#3103's rule for a part anchored to its control).
- **It travels.** The strip's cells stand in a `HeroScope`, inside what scrolls under `Overflow.Scroll`, and the
  selected tab's indicator is a `Hero` of one tag the component writes, on `IndicatorMotion`, else the theme's flight
  role. Its shuttle draws the indicator's own box at the flight's size, and its path lengthens that box by
  `IndicatorStretch` of its length at the middle of the way. A motion of no duration does not travel: the Hero's own
  rule ("a motion of no duration arrives at once", `HeroFlights.Commit`), which is how a language whose indicator
  stands still says so. The strip's markup pins move once for it, the Hero's mark and the scope's, as the bar's and the
  rail's do (D5), and its goldens at rest do not.
- **An indicator at rest** is drawn where `Rest.Indicator` states something: Fluent's neutral line under the pointer is
  `Rest.Indicator.Hover`.
- **`Overflow`**. `Truncate`, today's: the tabs share the strip alike, and a label is cut after `LabelMaxLines`.
  `Scroll`: each tab is as wide as its content, never under `MinTabWidth`; the strip scrolls sideways inside
  `Container`'s padding with no scrollbar drawn, and selecting a tab brings it into view (`ScrollRequest`). The
  keyboard does not change: one tab stop, the arrows move the selection and wrap, and the selected tab is scrolled to.
- The content a `tabBuilder` draws is handed the label's ink, type and icon size, as today.

### D4. What a strip of tabs says, unchanged

`AdjustableRole.Tablist` around `PressableRole.Tab`s with `Selected`, one tab stop, a name per tab. The indicator, the
divider and the state's fill are paint, and a flight takes nothing from the page: the arriving indicator keeps its
place, and the shuttle "takes no pointer and is hidden from assistive technology" (#1561's design). Right to left, the
row mirrors and the indicator flies the other way, since it goes where layout put it.

### D5. The bar and the rail

The anatomy, for every theme: `Container` holds the destinations; a destination (`Item`, the `Pressable`'s surface)
holds a stack and the `Label`; the stack holds the `Indicator`, the `StateLayer` where a layer states one, and the
icon in `Icon`'s ink and size, centred, in that order, so the icon is drawn over both.

- **The indicator is a box of its own**, where today it is the box around the icon. Its look at rest and its look
  selected state its size, so Material's is 0 wide at rest and 56 selected and glides between them about its centre on
  the look's transition (`StyleChannels.Size` and `Opacity`), while the icon stands still. Photon's states 56 by 26 in
  both and a fill selected, which is what it draws.
- **The state layer** is #2998's part: a box of its look's size over the indicator's place, outside layout, that takes
  the destination's hover, focus and press, drawn only where a layer states one. It is a second box because the
  indicator's own width is moving, Compose's reason.
- **This moves the bar's and the rail's markup pins, once.** A pill that changes size behind an icon that does not
  cannot be the icon's parent. The alternative, a set in the slot that picks between "the box around the icon" and "a
  box behind it", would name an implementation and no design. So the two components' cells of the variant matrix and
  their transpiled pins are regenerated in N3 with the diff read line by line, and their goldens, the pixels, do not
  move under `PhotonTheme`.
- **Material's indicator does not travel between destinations**: Compose grows each in place. So the bar and the rail
  hold no `Hero`. A language whose pill does travel (Apple's tab bar) is the case D2's second gap names: with the Hero
  as it is, the pill would fly over the icons, and with a scope around a layer of pills under the destinations it
  flies under them. That anatomy is its language's slice (#2454).
- A badge on a destination stays `Badge.Over(icon, count)`; where it stands on the icon is the badge's slot (#2575).
- The counts stay the components' (3 to 5, 3 to 7): behaviour. A label is one line, cut.
- Material's item with the icon BESIDE the label and its expanded rail are anatomy the catalog does not have ("Open").

### D6. App bars

- **Parts.** `Container`; `Leading` and `Actions` hand their slot an ink and an icon size (Material's leading icon is
  `OnSurface` and its trailing ones `OnSurfaceVariant`, where one ink is handed to both today); `Title`; `Subtitle`.
- **`subtitle:`**, a node, on `AppBar` and `SliverAppBar`, drawn under the title in `Subtitle`'s look and outside the
  heading. Material's four sizes and Apple's toolbar state one.
- **`TitleAlignment.Center`**: the title is centred in the BAR where the leading slot and the actions leave room, and
  as near the centre as they leave where they do not, cut with an ellipsis last (Flutter's
  `NavigationToolbar.centerMiddle`). A grid of three tracks (`Flex`, `Auto`, `Flex`) says it on both targets, if a
  `Flex` track holds what it holds as CSS's `1fr` does; task 5.1 measures Photon's, and a grid track that does not is
  changed there, in the grid.
- **`Scrolled`** is the diff `BoxStyle.Scrolled` takes, from the slot. **`Collapsed`** is the collapsing bar's.
- **`SliverAppBar(size:)`**, a `SizeVariant`: the bar's expanded height is `Expanded`'s for that size where the app
  states none (`expandedHeight` stays, and wins), and its expanded title takes `ExpandedTitle`'s look. Small, the
  default, expands to nothing, as today.
- **`Collapse`**. `Scale`, today's: one title, drawn `FlexibleSpaceBar.ExpandedTitleScale` times larger while expanded.
  `Crossfade`: two titles, the expanded one in its size's look at the bottom of the bar, fading out as the bar
  collapses, and the toolbar's, fading in on `TitleFadeCurve`. The toolbar's title is the bar's ONE heading at every
  fraction, since the toolbar is always on screen, and the expanded one is excluded from the accessibility tree
  (`ExcludeSemantics`); what is heard is one heading named once.
- **A collapse's blend takes a curve**: `BoxStyle.CollapseCurve`, a `Curve?`, the curve the collapse's fraction passes
  through before the box's `Collapsed` blends. The gap: `Collapsed` is linear, and Compose eases the top title's alpha
  on (.8, 0, .8, .15) and the container's colour on `FastOutLinearInEasing`. One curve per box is enough for every
  case read (the two titles and the container are three boxes). On the web the box's collapsed declarations are driven
  by a paused animation whose timing function is the curve and whose delay is the fraction
  (`animation-delay: calc(var(--eq-collapse, 0) * -1s)`), which task 5.2 measures in the browsers the SDK supports; if
  one refuses it, the runtime publishes the eased fraction beside `--eq-collapse` for each curve a header's boxes
  name. Photon passes the fraction through `Curve.Ease`. `StyleCoverageTests` enumerates `BoxStyle`, so the member
  fails that suite until both draw it.

### D7. Breadcrumb, pagination and the page indicator

Material 3 states none of the three (no token file, no composable): `MaterialTheme` leaves their records to
`Default`, drawn with Material's roles and type, and the census keeps no line for them. Each component's looks become
parts (D1). Kept as the components' own, with the reason in the baseline: `Pagination`'s window and `PageIndicator`'s
eight dots (behaviour), the hit target of a dot (`Touch.MinTarget`), a number's tabular figures (a number that must
not move as it changes).

### D8. What each language states

**`PhotonTheme`** answers `Default`: every number and role the components write today, and the indicator's travel
its handoff states and the tree never drew: `IndicatorMotion` of 200 ms on the standard curve (`Motion.State`) and an
`IndicatorStretch` of 0.15 (B5). `docs/design/tokens.json` gains the recipes, and `HandoffTokenPinTests` holds them.
B5's "panel swipe drags the indicator proportionally" needs panels a finger swipes, which `Tabs` does not have: it
stays the fence the component's summary names.

**`MaterialTheme`**, from the token files at 41.1.19 unless marked:

| Part | Value |
|---|---|
| Tabs, container | `Surface`, 48dp, no elevation; a divider of 1dp in `OutlineVariant` (`DividerTokens`, drawn by `TabRow.kt`) |
| Tab label | `TitleSmall`; `OnSurfaceVariant`, and `OnSurface` under hover, focus and press; selected `Primary` in every state; 16dp at each side (`Tab.kt`); two lines at most (`Tab.kt`) |
| Tab state layer (Material Web, `_md-comp-primary-navigation-tab.scss`) | not selected: `OnSurface` at 0.08 hovered and 0.1 focused, `Primary` at 0.1 pressed; selected: `Primary` at 0.08, 0.1 and 0.1 |
| Tab indicator | `Primary`, 3dp, the label's width and never under 24dp (`TabRow.kt`), the two top corners 3dp (Material Web's token; Compose rounds all four under a `TODO` that calls its value outdated); `IndicatorMotion` of 250 ms on (0.3, 0, 0, 1) (`tab.ts`, `EASING.EMPHASIZED`, which that file calls approximated; Compose's is the `DefaultSpatial` spring, which waits for #341) and no stretch, where the theme's flight role is 500 ms |
| `MaterialTabs.Secondary` | label `OnSurfaceVariant`, `OnSurface` selected; indicator 2dp, the tab's width; state layer `OnSurface` |
| A strip that scrolls | a tab at least 90dp, the strip 52dp from its start (`TabRowDefaults`) |
| Bar, container | `SurfaceContainer`, 64dp (`ContainerHeight`), no shadow ("Open", 2) |
| Destination | indicator 56 by 32, `CornerFull`, `SecondaryContainer`, 0 wide and clear at rest; icon 24dp, `OnSurfaceVariant`, selected `OnSecondaryContainer`; label `LabelMedium`, `OnSurfaceVariant`, selected `Secondary`; 4dp from indicator to label; 6dp above and below the item; state layer `OnSurface` at 0.08, 0.1 and 0.1 (Material Web's `_md-comp-navigation-bar.scss`: the bar's token file at 41.1.19 names no state layer) |
| Rail | `Surface`, 96dp wide (`ContainerWidth`), 44dp above the first item, 4dp between items, items 64dp tall, no edge; destinations as the bar's, with the state layer `OnSecondaryContainer` (`NavigationRailColorTokens`); 40dp under a header |
| App bar, small | `Surface`, 64dp, 4dp at each side; scrolled `SurfaceContainer` with no shadow (the token states `Level2` and no shadow colour, and Compose and Flutter draw none); title `TitleLarge` in `OnSurface`, 12dp before it where nothing leads; subtitle `LabelMedium` in `OnSurfaceVariant`; leading `OnSurface`, actions `OnSurfaceVariant`, icons 24dp |
| Medium, large | 112dp and 152dp; expanded titles `HeadlineSmall` and `HeadlineMedium`, 24dp and 28dp above the bar's bottom edge (`AppBar.kt`); `Collapse = Crossfade`, the toolbar's title on (.8, 0, .8, .15), the container on (0.4, 0, 1, 1) |
| `MaterialAppBars.MediumFlexible`, `.LargeFlexible` | 112dp (136 with a subtitle) and 120dp (152); titles `HeadlineMedium` and `DisplaySmall`; subtitles `LabelLarge` and `TitleMedium` |
| `MaterialAppBars.CenterAligned` | `TitleAlignment = Center` |

Not stated, because not read: Material's guidance on how many lines an expanded title takes and on when a strip
scrolls (`m3.material.io` answers a script and no page), the navigation bar's colours while disabled (no token), and
the shadow, if any, of a rail.

### D9. Right to left, long labels, many destinations, the first paint

| Question | Answer |
|---|---|
| Right to left | every row mirrors; the rail's edge is `BorderSides.End`; an indicator flies to where layout put it; a centred title is centred |
| Two strips on one page | each is a scope: neither's indicator meets the other's, in one commit or across a navigation |
| A second press while the indicator flies | it goes on from where it is to the new tab (`HeroFlights`) |
| Reduce Motion | the indicator fades in under the new tab in 120 ms, and nothing travels |
| A label too long | a tab's is cut after `LabelMaxLines` under `Truncate` and whole under `Scroll`; a destination's is one line, cut; a title is one line, cut, in the toolbar |
| Many | tabs: `Overflow`; a bar refuses a sixth destination and a rail an eighth, as today |
| A badge on a destination | `Badge.Over`, placed by the badge's slot |
| The server's first paint | the indicator under the selected tab, the selected destination's indicator at its full size, the bar expanded and its toolbar title clear: every look a rebuild or a scroll would glide to is drawn at rest, with no script |
| No script at all | nothing travels and nothing collapses; every part is where layout put it |

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts and sets | a part look becomes a `BoxStyle` | read directly | read directly | the census: the family's file holds only `kept:`; `ThemeSlotsTests`; a source test per component (it reads no variant's colours and no colour of the theme) |
| `HeroScope` | a layer inside the scope's element | the scope's shuttles drawn at its end in the display list | the child, in place | the visitor; `HeroFlightsTests` for two scopes that change in one commit; a cross-pin of a strip that scrolls: the shuttle's rectangle at the start, the middle and the end, on both targets, and no pixel of it outside the strip; a mark under a label stays under it in flight |
| The indicator's flight | #1561's runtime module | #1561's `HeroClock` | the indicator, in place | a cross-pin of a three-tab strip under each theme: the indicator's rectangle and its corners at the start, the middle and the end, on both targets; a second press half way; Reduce Motion; the first paint with scripts off |
| The indicator behind the icon | a width that glides | `GlideChannel.Width` | the selected look | goldens of the bar and the rail unchanged under `PhotonTheme`; under `MaterialTheme` the indicator's rectangle at 0, half and full about one centre while the icon's does not move |
| `CollapseCurve` | a paused animation the fraction scrubs | the fraction through the curve | none | `StyleCoverageTests`; a cross-pin of the toolbar title's opacity at five fractions |
| A centred title | a grid of three tracks | the same | a row | the title's centre against the bar's, with one action, three, and a title too long |
| Material's navigation | | | | one golden both targets are compared with per component, an assertion beside each (the bar's 64, the indicator's 56 by 32, the tab indicator as wide as its label); the same screens in Compose beside them |
| What a reader hears, the keyboard | | | | the accessibility tree and the arrow keys of each component, equal on both targets and to today's, pinned before the first edit |

**What a target itself cannot do.** An email draws no state and no motion, which #2451's ladder already says. Nothing
else: every mechanism here is drawn by the web and by Photon.

## The slices

The plan gave the family 8 points. It is 29, because three looks need the SDK changed and Material's navigation has
far more states than `NavigationTheme` has members. Each slice is one pull request that a person can use by itself.

| # | What holds | Type | Points | Issue | Depends on |
|---|---|---|---|---|---|
| N1 | A Hero flies inside the scope it stands in | User Story | 5 | new, under #193, beside #1561 | #1561 (pull request #3107) |
| N2 | Tabs take every part's look from the theme, and their indicator flies to the tab that is chosen | User Story | 8 | new, under #2574 | N1, #1561 |
| N3 | The navigation bar and the rail take every part's look from the theme | User Story | 5 | new, under #2574 | #2998 (the state layer), #2728 |
| N4 | An app bar takes every part's look from the theme, and collapses as its language collapses it | User Story | 8 | new, under #2574 | #2570 (`SizeStyles`) |
| N5 | Breadcrumb, pagination and the page indicator take every part's look from the theme | User Story | 3 | new, under #2574 | #814 (a glyph in a slot) |

#2574 stays as their parent and closes with the last. N2 to N5 each replace their own members of `NavigationTheme`
and their own lines of the census, so they run beside each other, and `main` is whole after each: the record holds
the new records beside the members no slice has reached yet, each look stated once.

## The surface that moves

Arrive: `HeroScope` (and `HeroSide`'s scope, in #1561's engine), `BoxStyle.CollapseCurve`, `TabsTheme`, `TabsParts`, `DestinationsTheme`,
`DestinationParts`, `AppBarTheme`, `BreadcrumbTheme`, `PaginationTheme`, `PageIndicatorTheme`, `TabIndicatorSize`,
`TabsOverflow`, `TitleAlignment`, `TitleCollapse`, `NavigationTheme.Default`, `AppBar(subtitle:)`,
`SliverAppBar(subtitle:, size:)`, `MaterialTabs`, `MaterialAppBars`. Go: the 60 members of `NavigationTheme`. The
lines an app meets, by slice, are in the proposal's "For an app" and in each slice's own change; three examples:

- `TabLabelSize = 15` is `Tabs = new() { Rest = new() { Label = new() { Type = … } } }`.
- `BarPillWidth = 64` is `Bar = new() { Rest = new() { Indicator = new() { Width = 64 } } }`.
- `ScrolledElevation = 0` is `AppBar = new() { Scrolled = new() { Elevation = 0 } }`.

Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`, `shared/nodes.ts` and the lowering of the scope, `shared/heroes.ts`,
the generated enum unions and `EnumValueAbiTests`' baseline (four enums, and `NodeKind` appended for the scope), the bridge's pinned
JSON, `docs/design/tokens.json`, the wiki's Components and Fields and Styles pages in five languages under the mark of
the release each slice ships in, and the served runtime's delta. The company site's `/ui` page and code samples are
searched for `NavigationTheme` and the nine components' signatures in each slice.

## Open, the owner's

1. **The split and its 29 points**, and N1 filed beside #1561 under #193 and delivered before N2. Recommended: as
   tabled; N2 waits for #3107 on `main`.
2. **Material's navigation bar: 64 or 80.** The token file states both and Compose ships both. Recommended: 64
   (`ContainerHeight`, the one the issue names, and what `ShortNavigationBar` draws), with `MaterialBars.Tall` as a
   named style at 80. The bar's elevation token is `Level2` and Compose's default is `Level0`: recommended, no shadow.
3. **The tab strip's, the bar's and the rail's markup pins move once** (D3, D5). Recommended: accept, with the
   goldens held.
4. **The stretch as a number.** `IndicatorStretch` is the handoff's 15% and Flutter's `elastic`, drawn by a path the
   component writes, since a `FlightPath` is a function and a slot is data. Recommended: a number; a second shape of
   stretch, if a language has one, is a closed set then.
5. **Material's item with the icon beside the label, its expanded rail, a tab with an icon over its label and a
   search bar in an app bar** are anatomy the catalog does not have. Recommended: stories of #2454, each with its
   token files named here.
6. **The instance's `style:`**: the family's record (kept) or the component's own (`Tabs(style: TabsTheme)`).
   Recommended: the family's, as the selection controls have it; the other is nine signatures and one decision for
   every family.
7. **The names**: `HeroScope`, `IndicatorMotion`, `IndicatorStretch`, `DestinationsTheme`, `TabIndicatorSize`,
   `TabsOverflow`, `TitleCollapse`, `CollapseCurve`.

## Sources, each read on 2026-12-26

- Compose Material 3 at `androidx-main`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `tokens/PrimaryNavigationTabTokens.kt`, `SecondaryNavigationTabTokens.kt`, `NavigationBarTokens.kt`,
  `NavigationBarVerticalItemTokens.kt`, `NavigationBarHorizontalItemTokens.kt`, `NavigationRailBaselineItemTokens.kt`,
  `NavigationRailCollapsedTokens.kt`, `NavigationRailColorTokens.kt`, `NavigationRailExpandedTokens.kt`,
  `NavigationRailVerticalItemTokens.kt`, `NavigationRailHorizontalItemTokens.kt`, `AppBarTokens.kt`,
  `AppBarSmallTokens.kt`, `AppBarMediumTokens.kt`, `AppBarLargeTokens.kt`, `AppBarMediumFlexibleTokens.kt`,
  `AppBarLargeFlexibleTokens.kt`, `SearchBarTokens.kt`, `StateLayerTokens.kt`, `DividerTokens.kt`,
  `MeasurementTokens.kt` (each `VERSION: 41.1.19`), and `TabRow.kt`, `Tab.kt`, `NavigationBar.kt`,
  `ShortNavigationBar.kt`, `NavigationItem.kt`, `NavigationRail.kt`, `WideNavigationRail.kt`, `AppBar.kt`; the
  directory's listing through GitHub's API (132 files)
- Material Web at `main`, under <https://raw.githubusercontent.com/material-components/material-web/main/>:
  `tokens/versions/v0_192/_md-comp-primary-navigation-tab.scss`, `_md-comp-secondary-navigation-tab.scss`,
  `_md-comp-navigation-bar.scss`, `_md-comp-navigation-rail.scss`, `_md-comp-top-app-bar-small.scss`,
  `tabs/internal/tab.ts`, `labs/navigationtab/internal/_navigation-tab.scss`, `internal/motion/animation.ts`
- Flutter at `master`, under <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>:
  `tabs.dart`, `tab_bar_theme.dart`, `navigation_bar.dart`, `navigation_bar_theme.dart`, `navigation_rail_theme.dart`,
  `app_bar.dart`, `app_bar_theme.dart`; and, read on 2026-12-27,
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/widgets/heroes.dart> and
  `navigator.dart` beside it
- Fluent UI React v9, under <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/>:
  `react-tabs/library/src/components/Tab/useTabStyles.styles.ts`, `useTabAnimatedIndicator.styles.ts`
- Apple, from each page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/tab-bars.json>,
  <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/toolbars.json>
  (`navigation-bars.json` answered 404: the page is part of toolbars now)
- Carbon: <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/tabs/_tabs.scss>
- Polaris: <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-react/src/components/Tabs/Tabs.module.css>
- .NET MAUI at `main`: <https://raw.githubusercontent.com/dotnet/maui/main/src/Controls/src/Core/Shell/Shell.cs>, and
  `TabbedPage/TabbedPage.cs`, `NavigationPage/NavigationPage.cs`, `Page/Page.cs` beside it
- Fluent UI Blazor: <https://raw.githubusercontent.com/microsoft/fluentui-blazor/main/src/Core/Components/Tabs/FluentTabs.razor.cs>
- Pull request #3107 of this repository, at `refs/epic/pr-3107` (`dddf42571`), read on 2026-12-27:
  `src/eQuantic.UI.Primitives/Nodes/Hero.cs`, `HeroPicture.cs`, `Motion/HeroFlights.cs`, `HeroFlight.cs`, `HeroSide.cs`,
  `HeroShuttle.cs`, `FlightPath.cs`, `Theme/MotionRoles.cs`, `src/eQuantic.UI.Native.Components/HeroClock.cs`,
  `EmitVisitor.Heroes.cs`, `src/eQuantic.UI.Runtime/src/shared/heroes.ts`, and the change
  `openspec/changes/archive/2026-12-25-an-element-flies-between-routes`
- Photon's own handoff: `docs/design/Photon DS - Phase B.dc.html`, B5

Not read: <https://m3.material.io> (a script and no page), so nothing here says what M3 Expressive's guidance is beyond
what the token files and Compose's source show; Fluent's `Nav`, Carbon's and Polaris's breadcrumb and pagination past
their file names; Material Web's motion for a tab's label; a device or a simulator. Not measured: anything, since no build and no browser was run for this design; group 1 of
the tasks is what it rests on.
