- **2026-12-25 · On the web a container as wide as what it holds stops at its room for a word.** A word breaks inside its
  text since [#2912](https://github.com/eQuantic/equantic-ui/issues/2912), but in a padded box, a `Pressable`, a `Stack` or a
  column in one that starts its children the text was as wide as the word, so there was nothing to break and the box ran past
  the page. Photon hands the room down and always broke it. CSS asks a word how narrow it can be, and it has two right answers:
  a letter, in a container alone in its room (`overflow-wrap: anywhere`), and the whole word, in a line that takes what it lacks
  from each item (`break-word`), where a short word beside a long sentence was squeezed to a letter a line. So the declarations
  that settle a width say in their own atomic rule whether a line asks the words, and a text wraps by that. The first version let
  a `Flexible` end the line, and a review found the line around that one still asking: "Total" in a row inside a row broke, and so
  did a badge on an icon, which has only what is left of the stack past its edge. A share now takes what its line was told, what
  stands in it is no wider than it, and a `Positioned` is a room only where it has the whole of a stack that says its width. A
  page of the dashboard sample grows by 239 to 710 bytes, and with the rule on and off, at 390 and at 1280, no element of its 36
  routes moves in Chromium ([#2930](https://github.com/eQuantic/equantic-ui/issues/2930)).
