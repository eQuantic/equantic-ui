- **2026-12-29 · An `InView` counts a child larger than what it scrolls in.** `Threshold` was a part of the child alone,
  so at 0.5 a post taller than two windows was never reported, however long the reader stayed on it. A child larger than
  its room, the window or a scroll view around it, counts now when it fills that part of the room it can take there, asked
  of each axis: measured by the window's area, a column of 672 in a window of 1440 would reach 47% at the most. A child
  that fits is asked for the threshold itself, to the bit. The rule is `InViewThreshold`, written once and run by Photon
  and, as its transpiled twin, by the browser. There the observer is made again when the child, a scroll view around it or
  the window has another size, and when a render states another `Threshold`, which it never heard before
  ([#3351](https://github.com/eQuantic/equantic-ui/issues/3351)). Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
