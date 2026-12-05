- **2026-12-05 · Dialogs, notices, the empty state, the tooltip, the avatar and the consent card take the developer's own content**: a
  Task under #1550 ([#1613](https://github.com/eQuantic/equantic-ui/issues/1613)), the content half of the family
  whose style half is #1612. A dialog's title, content and actions, a banner's title and content, a toast's content
  and action, an empty state's icon, title and body, a tooltip's message, an avatar's child and the consent card's five
  texts were `string`s, and the empty state's icon an `Icon` whose glyph alone travelled. They are nodes, drawn in the
  look each component always gave its text, and a node that names its own look keeps it. The names follow #1580's
  decision 1: `Dialog.Body`, `Banner.Body`, `EmptyState.Body` and `Toast.Message` are `Content`, `DialogAction.Label` is `Child`,
  `Toast.ActionLabel` is `Action`, `Tooltip.Text` is `Message`, `Avatar.Initials` is `Child`, and the consent card's
  texts move from `init` members into the constructor. A dialog's title names it through a `LabelPart` that names
  only the dialog (`LabelPart.NamesContainer`, Flutter's `Semantics(namesRoute: true)`), so a title that is a
  component still names it and a field in the content never takes it. A tooltip's description follows the words of
  its lowered panel, so two tooltips whose messages are components describe their own anchors. An avatar draws its
  child whole, and one whose child is not a string takes the palette's first tint unless it is given a `name`. The
  family's seventeen content entries left the catalog guard's baseline. Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`); the wiki's Components and Analytics pages in five languages and the
  Upgrading page in two carry it.
