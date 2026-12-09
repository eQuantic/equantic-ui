## ADDED Requirements

### Requirement: A glyph slot takes the developer's node

`Button.Leading`, `IconButton`'s `icon` and `SelectedIcon` (in place of `glyph` and `SelectedGlyph`), `TextInput`'s
and `FormInput`'s `leading`, `CultureSwitcher.Icon` and `SwipeableRow`'s `actionIcon` SHALL each take a `VisualNode`,
and the factories that mirror their constructors SHALL take it too. Each component SHALL state, on the box around the
node, the icon size and the colour it gave the glyph the member took, so an `Icon` that names no size and no colour
SHALL be drawn as that glyph was drawn, and a node that names its own SHALL keep it.

#### Scenario: An icon with no look of its own draws as the glyph did

- **WHEN** a `Button` is led by `Icon(Icons.Plus)`, an `IconButton` shows `Icon(Icons.Close)`, a `TextInput` is led by
  `Icon(Icons.Search)` and a `SwipeableRow`'s action shows `Icon(Icons.Check)`
- **THEN** each glyph is drawn at the size and in the colour the component gave its glyph when the member took one,
  at the same bounds, on Photon and on the web

#### Scenario: A node of the developer's own is drawn whole

- **WHEN** an `IconButton` is given an `Icon` that names its own colour, and a `TextInput` is led by a `Row` holding a
  `Text`
- **THEN** the icon button draws the icon in that colour, and the field draws the row where its leading glyph was, on
  Photon and on the web

#### Scenario: A selected icon button swaps its node

- **WHEN** an `IconButton` with a `SelectedIcon` is selected
- **THEN** it draws the selected node in the selected tint, and draws its `icon` when it is not selected

#### Scenario: A loading button keeps its spinner

- **WHEN** a `Button` led by a node is loading
- **THEN** the spinner takes the leading slot and the node is not drawn
