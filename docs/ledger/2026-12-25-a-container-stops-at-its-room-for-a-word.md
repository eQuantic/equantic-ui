- **2026-12-25 · On the web a container as wide as what it holds stops at its room for a word.** A word breaks inside its
  text since [#2912](https://github.com/eQuantic/equantic-ui/issues/2912), but in a padded box, a `Pressable`, a `Stack` or a
  column in one that starts its children the text was as wide as the word, so there was nothing to break and the box ran past
  the page. Photon hands the room down and always broke it. CSS asks a word how narrow it can be, and it has two right answers:
  a letter, in a container alone in its room (`overflow-wrap: anywhere`), and the whole word, in a line that takes what it lacks
  from each item (`break-word`), where a short word beside a long sentence was squeezed to a letter a line. So a text wraps by
  a custom property, and the declarations that settle a width say it in their own atomic rule: no element gains a class or a
  wrapper. A page of the dashboard sample grows by 183 to 392 bytes, and with the rule on and off, at 390 and at 1280, no
  element of its 36 routes moves in Chromium. A part of the rule for what stands out of the flow was written and taken out: no
  scene needed it, and Photon breaks no word there either ([#2930](https://github.com/eQuantic/equantic-ui/issues/2930)).
