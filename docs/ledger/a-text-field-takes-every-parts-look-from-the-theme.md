- **2026-12-30 · A text field takes every part's look from its theme, and its label sits where the theme puts it**: the
  component wrote its focused border, its error, its placeholder and its leading glyph itself, and knew one place for a
  label, above the container. `InputTheme` states a look per part (`FieldParts`), the sets laid over them in error and
  read-only, and the records laid over it for a search field, a picker's closed field and an upload's area, and fifteen
  loose members went. `LabelPlacement` puts the label above, inside or on the border. One component, `Field`, draws it
  around any control, so a brand's own control wears the same field, and it is not built again when the focus moves.
  `MaterialTheme` draws Material 3's filled field and search bar from their token files, and `MaterialFields.Outlined`
  its outlined one. A press anywhere in a field puts the caret in its text. Joining `main` found the field centring what
  stands beside several lines over all of them, where `main` had just stood it on the first: the SDK's look follows
  `main`, and a theme states `MultilineAlign` for the middle, which is Compose's. Proposed through OpenSpec
  (`a-text-field-takes-every-parts-look-from-the-theme`), under
  [#815](https://github.com/eQuantic/equantic-ui/issues/815).
