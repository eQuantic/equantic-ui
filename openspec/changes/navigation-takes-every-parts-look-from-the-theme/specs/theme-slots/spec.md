## ADDED Requirements

### Requirement: The navigation slot is a record per component whose parts are part looks

`NavigationTheme` SHALL hold one record for each of `Tabs`, `Bar` (BottomNavigation), `Rail` (NavigationRail), `AppBar`
(AppBar and SliverAppBar), `Breadcrumb`, `Pagination` and `PageIndicator`, each naming its parts as `PartStyle`s, at
rest and, where a part can be selected, in a `Selected` set. A component SHALL lay them in one order: layer by layer,
from the SDK's default to the instance's `style:`, the part at rest, then the `Selected` set across the same layers
where the part is selected. Inside a part, hover, focus, pressed and disabled SHALL be the part's own diffs, taken from
the control the part stands in.

#### Scenario: A tab that is selected

- **WHEN** a theme states `Tabs = new() { Rest = new() { Label = new() { Foreground = grey } }, Selected = new() {
  Label = new() { Foreground = blue } } }` and a page draws a strip of three tabs with the second selected
- **THEN** the first and the third labels are grey and the second blue, on the web and on Photon

#### Scenario: A state of a condition

- **WHEN** the same theme states `Selected.Label.Hover = new PartDiff { Foreground = navy }` and
  `Rest.Label.Hover = new PartDiff { Foreground = black }`
- **THEN** the selected tab's label is navy under the pointer and another tab's black

#### Scenario: A nearer layer's look at rest does not undo a farther layer's selected look

- **WHEN** a theme states a selected destination's indicator fill and an instance's `style:` states the indicator's
  shape at rest
- **THEN** the selected destination is drawn with the theme's fill in the instance's shape

#### Scenario: A colour that follows the instance's variant

- **WHEN** a `PageIndicator` of `Variant.Success` is drawn under a theme whose `PageIndicator.Selected.Dot` is filled
  with `ColorRole.Base`
- **THEN** the current page's dot takes that theme's success colour

### Requirement: A tab's indicator takes the width its slot states, and flies to the tab that is chosen

A tab's `Indicator` part SHALL be drawn at the bottom edge of its tab, across the tab less `IndicatorInset` at each
end under `TabIndicatorSize.Tab`, and across the tab's content, never narrower than `IndicatorMinWidth`, under
`TabIndicatorSize.Label`. When the selection moves, the indicator SHALL fly from the tab it left to the tab that is
chosen, as a `Hero` inside the strip's own `HeroScope`: on `IndicatorMotion`, else on the theme's flight role; drawn as
the indicator's own box at every frame, its corners its own; and longer by `IndicatorStretch` of its length at the
middle of the way. A motion of no duration SHALL not fly. Under Reduce Motion the indicator SHALL fade in at its new
place and nothing SHALL travel.

#### Scenario: An indicator as wide as its label

- **WHEN** a strip of three tabs named "All", "Unread messages" and "Sent" is drawn under `MaterialTheme` with the
  second selected
- **THEN** the indicator is as wide as the words "Unread messages" are drawn, centred under them, on the web and on
  Photon, in the server's first paint with scripts off as after hydration

#### Scenario: A label narrower than the least width

- **WHEN** the tab named "All" is selected under the same theme
- **THEN** its indicator is 24 wide, centred under the label

#### Scenario: The indicator flies under Material

- **WHEN** the selection moves from the first tab to the third under `MaterialTheme`
- **THEN** half way through 250 ms the indicator's left edge and its width are each between the first tab's and the
  third's, its two top corners are 3 at that frame, and at the end it stands under the third, on both targets

#### Scenario: The indicator flies under Photon's own theme

- **WHEN** the selection moves from the first tab to the third under `PhotonTheme`
- **THEN** the indicator arrives in 200 ms, and at the middle of the way it is 15% longer than a tab's indicator at
  rest

#### Scenario: A second press on the way

- **WHEN** the second tab is chosen while the indicator is half way to the third
- **THEN** the indicator goes on from where it is to the second tab

#### Scenario: Two strips on one page

- **WHEN** choosing a tab of a first strip replaces a second strip under it, whose own selected tab differs
- **THEN** the first strip's indicator flies inside the first strip, and no indicator flies from one strip to the
  other

#### Scenario: Reduce Motion

- **WHEN** the person asked for reduced motion and the selection moves
- **THEN** the indicator is drawn under the new tab, fading in, and nothing travels

#### Scenario: A language whose indicator stands still

- **WHEN** a theme states an `IndicatorMotion` of no duration
- **THEN** the indicator is under the new tab in the frame the selection moves

### Requirement: A strip of tabs states what it does when its tabs do not fit

`TabsTheme.Overflow` SHALL be `Truncate` or `Scroll`. Under `Truncate` the tabs SHALL share the strip alike and a label
SHALL be cut after `LabelMaxLines`. Under `Scroll` each tab SHALL be as wide as its content and never narrower than
`MinTabWidth`, the strip SHALL scroll sideways, and the selected tab SHALL be brought into view when the selection
moves. The strip's role, its one tab stop and its arrow keys SHALL be the same under both.

#### Scenario: Twelve tabs in a strip of 360

- **WHEN** twelve tabs are drawn under a theme that states `Overflow = TabsOverflow.Scroll` and `MinTabWidth = 90`
- **THEN** each tab is at least 90 wide with its label whole, and the strip scrolls

#### Scenario: An indicator that flies from a tab out of view

- **WHEN** the selection moves, in that strip, from a tab scrolled out of view to one in view
- **THEN** no pixel of the indicator is drawn outside the strip at any frame of its flight

#### Scenario: The arrows reach a tab out of view

- **WHEN** the first tab is selected and the right arrow is pressed until the twelfth is
- **THEN** each press selects the next tab and the selected tab is in view after each, on the web and on Photon

### Requirement: A destination's indicator is a part of its own behind the icon

A destination of a `BottomNavigation` and of a `NavigationRail` SHALL draw its `Indicator` as a box of its own, centred
behind its icon, so its look MAY state another size selected than at rest, each about that centre, and its icon SHALL
keep its rectangle. A `StateLayer` part SHALL be drawn over the indicator's place, outside layout, where a layer
states one, and SHALL show the destination's hover, focus and press.

#### Scenario: Material's indicator grows from its centre

- **WHEN** a destination becomes selected under `MaterialTheme`
- **THEN** its indicator goes from no width to 56 by 32 about one centre, the icon and the label stand where they
  stood, and the bar keeps its height, on the web and on Photon

#### Scenario: Photon's pill

- **WHEN** a bar and a rail are drawn under `PhotonTheme`, at rest, selected and pressed
- **THEN** every pixel is what it was before the part existed

#### Scenario: A hovered destination

- **WHEN** a destination that is not selected is hovered under `MaterialTheme`
- **THEN** a layer of 56 by 32 is drawn about its icon in `OnSurface` at 0.08, and the selected destination's
  indicator does not change

### Requirement: An app bar states its sizes, its title's alignment and how its title collapses

`AppBarTheme` SHALL state the toolbar's look, the looks handed to the leading slot and to the actions, the title's and
the subtitle's, the diff the bar takes once content is scrolled under it, and, per `SizeVariant`, a collapsing bar's
expanded height and its expanded title's look. `TitleAlignment.Center` SHALL centre the title in the bar where the
leading slot and the actions leave room, and place it as near the centre as they leave where they do not.
`TitleCollapse.Scale` SHALL draw one title that shrinks into the toolbar, and `TitleCollapse.Crossfade` two, the
expanded one fading out as the bar collapses and the toolbar's fading in.

#### Scenario: A large bar under Material

- **WHEN** `SliverAppBar(title: "Inbox", size: SizeVariant.Large)` is drawn under `MaterialTheme`
- **THEN** the bar is 152 tall expanded and 64 collapsed, its expanded title is drawn in Headline medium 28 above the
  bar's bottom edge, and its toolbar's title in Title large

#### Scenario: A height the app states

- **WHEN** the same bar states `expandedHeight: 200`
- **THEN** it is 200 tall expanded

#### Scenario: A centred title

- **WHEN** a bar 360 wide with a leading button of 48 and one action of 48 is drawn under a style that states
  `TitleAlignment.Center`
- **THEN** the title's centre is the bar's, on the web and on Photon

#### Scenario: A centred title beside three actions

- **WHEN** the same bar holds three actions and a title too long to be centred
- **THEN** the title stands between the leading button and the actions, overlaps neither, and is cut with an ellipsis
  where it does not fit

#### Scenario: A subtitle

- **WHEN** `AppBar(title: "Inbox", subtitle: "3 unread")` is drawn
- **THEN** the subtitle is drawn under the title in the slot's `Subtitle` look, and the bar's heading is named "Inbox"

### Requirement: The navigation slot has a default that states the SDK's own looks in roles

`NavigationTheme.Default` SHALL state what the nine navigation components drew before this change, each colour a role
of the theme in hand, and `PhotonTheme` SHALL answer it. A theme that answers no navigation slot SHALL be drawn by it.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix and the goldens of the nine components are produced under `PhotonTheme`
- **THEN** every golden of a component at rest is pixel for pixel what it was, and every cell of the matrix is byte
  for byte what it was except the tab strip's, whose indicator is now a Hero in a scope, and the bar's and the rail's,
  whose indicator is now a box beside the icon

#### Scenario: A theme of its own that answers no slot

- **WHEN** a theme answers its own `Colors(Variant.Primary)` and no navigation slot, and a strip of tabs is drawn
  under it
- **THEN** the selected tab's label and indicator take that theme's primary colour

### Requirement: Material's navigation is drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the primary
tabs, the navigation bar, the navigation rail and the small, medium and large top app bars, each part in each state
the files state, and SHALL offer the secondary tabs, the centre-aligned bar and the flexible bars as named styles.
Where the token files state no value and another of Google's sources does, the package SHALL state that source's and
say so; where Compose's code departs from a token, it SHALL state the token and say so.

#### Scenario: The navigation bar

- **WHEN** a BottomNavigation is drawn under `MaterialTheme`
- **THEN** the bar is 64 tall on `SurfaceContainer`, the selected destination's indicator is 56 by 32 in
  `SecondaryContainer`, its icon is `OnSecondaryContainer` and its label `Secondary` in Label medium

#### Scenario: A tab under the pointer

- **WHEN** a tab that is not selected is hovered under `MaterialTheme`
- **THEN** its label is `OnSurface` and its cell is filled with `OnSurface` at 0.08

#### Scenario: Secondary tabs

- **WHEN** a strip is drawn with `style: MaterialTabs.Secondary`
- **THEN** its indicator is 2 tall and as wide as its tab, and the selected label is `OnSurface`

#### Scenario: A bar with content under it

- **WHEN** content is scrolled under a small top app bar under `MaterialTheme`
- **THEN** the bar is filled with `SurfaceContainer` and draws no shadow

## MODIFIED Requirements

### Requirement: Navigation and collections read their family's slot

Tabs, BottomNavigation, NavigationRail, AppBar, SliverAppBar, Breadcrumb, Pagination and PageIndicator SHALL read
the theme's `Navigation` slot; ListItem, List, Divider, Accordion and SwipeableRow its `List` slot;
Table and DataTable its `Table` slot; Badge, Avatar and EmptyState its `Badge` slot; Calendar and
DatePicker its `Calendar` slot. Each value SHALL resolve from the slot, then the slot record's `Default` where it has
one, then the component's default, and a theme that answers none of them SHALL draw every one of these components as
before.

#### Scenario: A theme with taller tabs

- **WHEN** an app's theme answers a `Navigation` slot whose `Tabs.Container` states a height of 60
- **THEN** its tab strips are 60 tall, on the web and on Photon

#### Scenario: Material 3's navigation bar

- **WHEN** a page renders a BottomNavigation under `MaterialTheme`
- **THEN** the bar is 64 tall and the selected destination's indicator 56 by 32, as Material 3's token files state

#### Scenario: The design system's own theme

- **WHEN** a page renders these components under `PhotonTheme`
- **THEN** it is drawn pixel for pixel as it was before their slots
