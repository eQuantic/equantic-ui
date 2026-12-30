- **2026-12-30 · An `InView` says nothing until its child is on screen, and then says the same on every target**
  ([#3353](https://github.com/eQuantic/equantic-ui/issues/3353)): a browser's observer answers for every element it is given, and
  the runtime passed on the `false` of a child that mounted off screen, where Photon says nothing. Reading the two halves for
  it, and asking chromium and firefox, found seven more places where they differed. In a browser a child that became another
  element was reported twice, or never told it had gone, one that only touched the window counted, one that drew no box of its
  own never did, a component inside that drew itself alone was lost, and a `Threshold` of 50 left the rest of the page
  unwatched. On Photon a child was looked for where it was laid out and not where a transform draws it, and the empty mark at
  the end of a list was never on screen. The last report is the position's now, what is observed is the box drawn, and
  `Threshold` refuses what is no part where it is written. Proposed and archived through OpenSpec (`openspec/specs/scrolling`).
