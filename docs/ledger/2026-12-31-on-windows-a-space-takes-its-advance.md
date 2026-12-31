- **2026-12-31 · On Windows a space takes its advance wherever it stands.** Photon lays a text with spans out word by word and
  asks its measurer for the gap between two words as a lone space, and `DirectWriteTextService` answered nothing: it read
  every line without the whitespace it ends with. So a text with spans drew its words one against the other, 178.5 dp where
  the same words in one run take 203.2, and a field's caret stood still after a space until the next letter. The stand-in
  measurer had the same defect until #285, and nothing held the shells to its rule: a test of #2912, a word the spaces before
  it leave no room for, was the first to ask DirectWrite, and failed in the Windows job alone. The spaces that end a paragraph
  are charged now, up to the room of their line, those a wrap falls on are not, and one contract test asks every measurer a
  machine hosts ([#3401](https://github.com/eQuantic/equantic-ui/issues/3401)).
