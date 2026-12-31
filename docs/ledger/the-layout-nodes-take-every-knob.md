- **2026-12-31 · The layout nodes take every knob as an argument.** Twenty-four knobs of the types a screen is made of had
  no factory at all, so a bar with a background was `new Row(gap: 8) { Background = … }` in a tree of factories, and
  twenty-one more were a tail the factory set after `new`. The knobs of `Row`, `Column`, `Grid`, `Stack`, `Spacer`,
  `Flexible`, `Positioned`, `Pinned`, `SafeArea`, `AdaptiveNode`, `ScrollView`, `InView`, `CustomScrollView`, `Card` and
  `Divider` are constructor parameters now, their factories set nothing but the key, and no property of theirs has an
  initializer. A number `Flexible`, `Spacer`, `Pinned` or `InView` cannot hold is refused by the constructor, naming the
  parameter (`flex`, where it said `Flex`), and `Spacer.FixedLength` keeps `Gap(length)` as its one door. The browser's
  `Row` and `Column`, which took a configuration in the place of an argument since the first hand-written screens, take
  one shape and share one constructor (#2146).
