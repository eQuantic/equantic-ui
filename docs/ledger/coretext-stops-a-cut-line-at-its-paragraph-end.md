- **2026-12-11 · CoreText stops a cut line at its paragraph's end**: a Bug ([#2174](https://github.com/eQuantic/equantic-ui/issues/2174)),
  found by the review of #2165. A block cut to its lines on the Mac rebuilt its last line to the end of the content so
  CoreText could mark it, and a line that ended its paragraph at a hard break ran the next paragraph into it:
  `Text("short\nsecond", maxLines: 1)` drew "shortsec…" where the web, Android and Windows draw "short". The line that
  ends its paragraph is now drawn as the layout gave it, a cut line is rebuilt to its own paragraph's end, and
  `TruncationContractTests` holds both on the macOS job as it holds DirectWrite on Windows.
