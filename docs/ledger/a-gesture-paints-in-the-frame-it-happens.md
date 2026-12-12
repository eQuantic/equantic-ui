- **2026-12-12 · A gesture's state change is written in the task that asked for it, and its result paints in the frame
  that follows**: a Bug under #2194 ([#2284](https://github.com/eQuantic/equantic-ui/issues/2284)). BenchBoard
  measured every light gesture at 32 ms against Blazor's 16: the runtime rendered a `SetState` on the next animation
  frame, so its DOM changed inside that frame's callbacks and anything waiting for the change and then for a frame
  saw it one frame late (every first mutation but the route change's ran in a frame callback, measured with the
  harness's own Chromium). A render now runs in the microtask checkpoint that ends the asking task, as Flutter builds
  in the frame the mark was made for and Blazor renders in the event; a render asked for during a render, or after a
  task already ran eight, waits for the frame with its hidden-tab backstop. The style atomizer looks up a declaration
  it already atomized under the theme in use, which was about a fifth of the grid's render. On a quick run, toggle,
  filter typing and form submit went from 32 to 16 ms unthrottled, sort 1,000 rows from 101 to 78 ms and inline edit
  from 68 to 50 ms; what is left, the grid lowered whole by a gesture that changes one row, is
  [#2288](https://github.com/eQuantic/equantic-ui/issues/2288). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
