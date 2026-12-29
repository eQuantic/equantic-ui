## ADDED Requirements

### Requirement: A button's icon states a look of its own

`ButtonTheme.Icon` SHALL state, per variant, the look of what leads a button's label: its ink, its icon size, and
what the button's hover, focus, press and disabled condition change of it. A `Button` SHALL draw its leading node
and its spinner in a box of that look, so the icon follows the BUTTON's states apart from the label, on the web
and on Photon, and SHALL draw them as before where the look states nothing. The member SHALL cross to the
browser and merge as every slot member does.

#### Scenario: A subtle button hovered

- **WHEN** a ghost `Button` with a leading icon is hovered with the pointer over its label, under a theme whose
  container states `Foreground = #424242` and `Hover = { Foreground = #242424 }` and whose icon states
  `Hover = { Foreground = #0f6cbd }` and `Pressed = { Foreground = #115ea3 }`
- **THEN** both targets draw the label in `#242424` and the icon in `#0f6cbd`, and pressed, the icon in `#115ea3`

#### Scenario: Material's disabled icon

- **WHEN** a disabled `Button` with a leading icon is drawn under `MaterialTheme`
- **THEN** both targets draw the icon in `TextPrimary` at 0.38 and the label in `TextSecondary` at 0.38

#### Scenario: A theme that states no icon

- **WHEN** a `Button` with a leading icon is drawn under `PhotonTheme`
- **THEN** its markup and its display list are what they were before the member existed
