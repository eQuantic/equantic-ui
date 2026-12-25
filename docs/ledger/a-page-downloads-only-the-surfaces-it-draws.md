- **2026-12-25 · A page downloads only the surfaces it draws**: a Task under #2297's measurement
  ([#2341](https://github.com/eQuantic/equantic-ui/issues/2341)). A page with no table downloaded the table's whole
  viewport, and the after-write half of the canvas, the layout builder, the custom layout and the web frame with it: the
  step the core runs after each write imported the six modules by name, though the lowering of every one of those nodes
  already travelled with its node (#2205). Each module now registers what it does after a write when it loads
  (`shared/surfaces.ts`), and the core asks the ones the page loaded, in one order whatever order they loaded in.
  `CanvasPointer` and the two bases of a custom layout's delegate left with them. The core is DELTA_RAW bytes smaller,
  DELTA_GZIP gzipped. A test reads the set's metafile and fails on any module that registers a surface and is in the core
  (`openspec/specs/served-runtime`, `openspec/specs/web-lowering`).
