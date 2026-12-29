- **2026-12-25 · On the web a container as wide as what it holds stops at its room for a word.** A word breaks inside its
  text since [#2912](https://github.com/eQuantic/equantic-ui/issues/2912), but in a padded box, a `Pressable`, a `Stack` or a
  column in one that starts its children the text was as wide as the word, so there was nothing to break and the box ran past
  the page. Photon hands the room down and always broke it. CSS asks a word how narrow it can be, and it has two right answers:
  a letter, in a container alone in its room (`overflow-wrap: anywhere`), and the whole word, where a width is asked of the words
  (`break-word`). Which one it is comes from everything around it, so what settles a width says it for all it holds, in
  properties that inherit: whether a line asks, whether an element is as wide as what it holds, and whether a width in pixels, which
  may be an icon's, holds it. Two versions knew the first
  alone. One broke "Total" in a row inside a row, and the other capped what stands in a line, broke "Settings" in an equal part of
  a row with the page free beside it, and moved a picture wider than its part. The table is written once, in the theme's sheet, by
  the classes the declarations already have. It takes 1.4 to 3.8 KB of a page, 491 bytes at most compressed, and with the rule on
  and off, at 390 and at 1280, no element of the dashboard sample's 36 routes moves in Chromium
  ([#2930](https://github.com/eQuantic/equantic-ui/issues/2930)).
