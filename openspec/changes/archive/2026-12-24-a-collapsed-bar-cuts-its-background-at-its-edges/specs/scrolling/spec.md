## MODIFIED Requirements

### Requirement: An app bar collapses into its toolbar

`SliverAppBar` SHALL occupy `expandedHeight`, or its toolbar's height when that is greater, and SHALL collapse to its
toolbar's height. Its toolbar (leading, actions) SHALL be drawn at the viewport's start while the bar collapses, by
layout on both targets, and SHALL scroll away with the bar's end when the bar is not pinned. Its title SHALL be ONE
node: the toolbar's when there is no `FlexibleSpaceBar`, otherwise the flexible title, drawn at the bar's bottom start
and scaled from `expandedTitleScale` to 1 as the bar collapses, its bottom start corner held in place. A
`FlexibleSpaceBar`'s background SHALL fade to nothing as the bar collapses and, once the bar has collapsed by `c`
points, SHALL have its top drawn at the bar's own top, `-c`, under `Pin` (it scrolls with the bar), at `-c / 4` under
`Parallax` (Flutter's quarter), and at the viewport's start under `None`, as Flutter's `_getCollapsePadding` places it. It
SHALL be cut at the bar's edges, as Flutter's `ClipRect` cuts it: past the bar's end it SHALL paint nothing and take no
press, at every offset and under every mode, on the web and on Photon.

#### Scenario: The field guide's bar

- **WHEN** a pinned `SliverAppBar` of `expandedHeight` 200, a toolbar of 56 with a back button and a search action, a
  title and a `FlexibleSpaceBar` over a cover is scrolled to 0, 72 and 144 points, on the web and on Photon
- **THEN** the toolbar is drawn at the viewport's start at each offset, the title's scale is 1.5, 1.25 and 1, the
  cover's opacity is 1, 0.5 and 0, and at 144 the bar shows 56 points with the title in the toolbar's band

#### Scenario: A row under a collapsed bar

- **WHEN** a pinned `SliverAppBar` of `expandedHeight` 200 over a `FlexibleSpaceBar` with a background is scrolled by 72
  points and then until it has collapsed, under each `CollapseMode`, in chromium, in firefox and on Photon
- **THEN** what is pressed anywhere under the bar's end, at 128 and at 56, is the row there and never the bar, and the
  background paints nothing there

#### Scenario: The theme's toolbar

- **WHEN** a `SliverAppBar` with no `style` of its own is laid out under a theme whose navigation slot sets an
  `AppBarHeight` of 64
- **THEN** it collapses to 64 points, as an `AppBar` under the same theme is 64 tall, the view having handed it its
  theme beside its constraints

#### Scenario: A bar that is not pinned

- **WHEN** the same bar, not pinned, is scrolled to 300 points
- **THEN** the bar and its toolbar have scrolled out of the viewport on both targets
