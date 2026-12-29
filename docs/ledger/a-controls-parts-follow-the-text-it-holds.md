- **2026-12-26 · A control's parts follow whether its entry holds text**: a field's label sits where the text will be
  until the field holds one, and nothing in the vocabulary could say that it does, so the only way was a handler on
  every field and a rebuild. `BoxStyle.Populated` and `PartStyle.Populated` are drawn while the `Control` around them
  holds text in its entry, or says so. The realizer tells it, as it tells a focus, so the server's first paint of a
  field with a value is already the populated one, before any script. A state changes a text's type too
  (`StyleDiff.Type`, `PartDiff.Role`), gliding with the geometry. An entry takes its ink, its type and its caret
  (`ContentStyle.Caret`) from the box it is in, as a text does, and draws its placeholder or leaves it to the field
  (`DrawsPlaceholder`), or is read and not changed (`ReadOnly`). Reading the pins of the six inputs found what the
  inheritance had broken: the catalog's own fields said their fill and not their ink, so inside a section with white
  text a person typed white on white, and at the section's size. Each says both now, and a test puts every control that
  holds an entry in such a section. Reading this with the shadow, the border and the sizes it lands beside found six more
  looks that were stated and not drawn: a type a disabled part states, a populated shadow under a header that collapses, on
  Photon, a state's border left standing under another state's, on the web, the face a state's type does not name, which
  the targets read differently, and corners, a size or a type on a vector shape's hover and a type on a header's scrolled
  style, which are refused where they are written. Proposed through OpenSpec (`a-controls-parts-follow-the-text-it-holds`), under
  [#3010](https://github.com/eQuantic/equantic-ui/issues/3010).
