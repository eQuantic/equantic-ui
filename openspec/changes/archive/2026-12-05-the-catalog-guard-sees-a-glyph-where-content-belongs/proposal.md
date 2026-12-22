## Why

Closes #2001, under the feature #1545 (the catalog takes the developer's content, builders and style). The guard
#1546 put on the tree, `CatalogCustomizationTests`, names every member of the catalog that carries text where the
developer's content belongs, and every component without a style of its own. It measures text only. A member typed
as a glyph is the same closed slot: where Flutter takes whatever the developer builds (an app bar's actions, a
button's icon, a field's prefix icon, an empty state's illustration), the developer can only pick from the SDK's
glyphs and hand nothing else, an image or a glyph with a badge on it included.

Measured on main with the glyph kind in place: fourteen members of the catalog take only a glyph, and no baseline
lists any of them. `AppBar.Actions` and `NavItem.Icon`, which #1611 makes nodes, are two of them: no guard would have
reported that they were closed, and none would report the next one.

## What Changes

- **A third kind, `glyph`.** The census names a settable property the catalog declares, or a constructor parameter
  no settable property of its name carries, whose type is an `Icons`, an `IconGlyph`, an `Icon` node or an
  `IconButton`: alone, nullable, in a sequence or a map's values, or answered by a delegate. Text and glyph are
  measured by one walk over those shapes, each with its own leaf. An `Icon` node is counted, because a member typed
  as one takes a glyph and no other node (`EmptyState.Icon`, `IconButton.Glyph`).
- **An item that carries only a glyph is an item.** A family owns an item type that carries a glyph and no text, as
  it owns one that carries text, and the regenerator keeps the name while either is measured.
- **Every glyph member found is listed with its reason.** Seven name a new Task, #2091 (`Button.Leading`,
  `IconButton.Glyph` and `SelectedGlyph`, `TextInput(leading)`, `FormInput.Leading`, `CultureSwitcher.Icon`,
  `SwipeableRow.ActionIcon`). Three name #1611 (`AppBar.Actions`, `NavItem.Icon`, `NavItem.SelectedIcon`) and one
  #1613 (`EmptyState.Icon`), the family slices that already promise them. Three are kept: `MenuItem.Icon` and
  `TreeNode.Icon`, the default an item's or a row's builder replaces, as their labels are kept, and
  `TreeEditRequest.Icon`, the glyph the tree draws itself beside a new item's name field.
- **The README beside the baselines** documents the kind, and the guard's failure message names it.

No component changes: this is the guard, and the slots it names are opened by the issues their entries cite.

## Capabilities

### Modified Capabilities

- `catalog-customization`: the guard gains the glyph kind, and a family owns an item type that carries a glyph.

## Impact

- `tests/eQuantic.UI.Web.Tests/Coverage/CatalogCustomizationTests.cs` and its baselines under
  `catalog-customization/`, with the README there.
- A branch that adds a glyph-typed member to the catalog now fails until a family's file lists it. A branch that
  opens one of the fourteen regenerates (`EQ_UPDATE_CATALOG_CUSTOMIZATION=1`) to drop its entry, as for text.
