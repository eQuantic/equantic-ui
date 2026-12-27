# What the catalog still takes as text or as a glyph, and the components without a style of their own

`CatalogCustomizationTests` reads every component of the catalog, every `Sliver` beside them (the public,
non-abstract ones, derived by reflection: a sliver takes a title, a leading slot and a style as a component
does) and every item type either takes,
and fails on a member that carries text, a member that carries only a glyph, or a component that takes no
style of its own, unless this folder lists it. The rule it holds is CLAUDE.md's product principle: every ready-made component takes the
developer's content as a node, a builder for what it repeats, and its family's slot record as `style`.

The list may ONLY SHRINK. Each family has a file of its own, so the family slices (#1547 to #1551) never
edit one file:

- `# owns:` names the components the family holds, and the item types that carry text or a glyph through
  them. A new component belongs to a family before the test passes; the family is the one whose theme slot
  styles it.
- Each entry is `<id>  <kind>  <reason>`, two spaces apart. The id is `Type.Property` for a settable
  property, `Type(parameter)` for a constructor parameter no settable property carries, and the
  component's name for `style`. The kind is `text`, `glyph` or `style`.
- `text` is a member whose type is a `string`, a sequence or a map of them, or a delegate that answers one.
  `glyph` is the same shapes of an `Icons`, an `IconGlyph`, an `Icon` node or an `IconButton`, nullable or
  not: a slot where the developer can only pick from the SDK's glyphs, where Flutter takes whatever the
  developer builds (#2001).
- The reason names the issue that removes the entry (`#N`), or starts with `kept:` and says why the text
  is text by nature (a field's value, an accessible name, a source to parse, an identifier), why the glyph
  is the component's own (a chevron it draws for itself, the default an item builder replaces), or why the
  component has no look of its own.

An entry is written BY HAND. Regenerate with `EQ_UPDATE_CATALOG_CUSTOMIZATION=1` after a REMOVAL: it drops
the entries the catalog no longer measures, and the item types that carry no text or glyph any more, keeps
every other line where it was, and never adds one.
