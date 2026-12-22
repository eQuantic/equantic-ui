- **2026-12-22 · On the web a line that overflows starts at its start, as on Photon**: a Bug under #2498
  ([#2596](https://github.com/eQuantic/equantic-ui/issues/2596)). A centred row whose child is wider than it was
  centred past both edges on the web, so the child's start stood where no scroller goes, and one that stands at the end
  lost all of its overflow there; Photon starts both at the line's start, as Flutter and .NET MAUI do. Both lowerings now
  write CSS's `safe center` and `safe flex-end`, `MainAlign` says what each member does with children that overflow, and
  what fits stands where it stood. Measured in Chrome 159 and Firefox 146: 500 in a line of 300 started at -100 and -210,
  and starts at the line's padding. The review drew the whole catalogue both ways and found one component that leaned on
  the old place: on the web, an avatar's letters wider than its circle now end in an ellipsis, as on Photon, instead of
  passing its edges. Proposed and archived through OpenSpec (`openspec/specs/flex-layout`).
