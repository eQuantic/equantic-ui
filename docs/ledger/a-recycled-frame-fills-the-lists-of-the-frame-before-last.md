- **2026-11-29 · A recycled frame fills the region lists of the frame before last**: the pressed frame's allocation
  guard read 34,849 bytes on the queue's Linux runner, over its 34,816 ceiling, where it had read 31,246 in October. A
  bisection found two steps, #1211 (+1,344 bytes) and #1884 (+928), and every frame allocated its thirteen region lists
  afresh, so a frame cost more each time a region grew. A host that recycles its frames now hands the frame before last
  to the next one, which fills its lists, and the guard reads a steady frame, after the JIT's final tier, the least of
  five batches: 28,312 bytes, under a ceiling of 31 KiB ([#2008](https://github.com/eQuantic/equantic-ui/issues/2008)).
  Proposed and archived through OpenSpec (`openspec/specs/frame-passes`).
