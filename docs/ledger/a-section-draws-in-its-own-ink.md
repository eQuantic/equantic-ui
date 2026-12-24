- **2026-12-24 · A section draws in its own ink.** A component inside `new Theme(value, child)` read the section's colours
  from `context.Theme`, and what named none was still drawn in the app's: a dark section of a light page had its headings,
  its icons and its drawings in the page's dark ink, on the web and on Photon. They take the section's `TextPrimary` now. A
  foreground a box states above still wins, inside the section or outside it, and one a box states for a hover alone wins
  while the hover lasts. The web declares the colours of a section once, on its child's own element, and writes nothing
  where they are the ones in effect ([#2310](https://github.com/eQuantic/equantic-ui/issues/2310)). Proposed and archived
  through OpenSpec (`openspec/specs/section-colours`).
