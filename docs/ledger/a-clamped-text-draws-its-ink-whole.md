- **2026-12-27 · A text of a stated number of lines keeps its tails on the web.** A `Text` with `maxLines` cut the tails of its last
  line and the accents of its first where its style's line is tighter than the font, whether or not it had more lines to hide. One
  line is cut at its width alone now, and several lines are cut past the box, by a distance that follows the line height: over
  thirteen fonts, in Chromium and Firefox, that is where the tails are whole and the hidden line does not show yet. Chromium takes no
  `calc()` in `overflow-clip-margin`, so the number is worked out and written in each role's rule. Safari has no such property and
  cuts several lines where it did ([#3139](https://github.com/eQuantic/equantic-ui/issues/3139)).
