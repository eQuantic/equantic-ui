- **2026-12-14 · What the runtime's core is made of, measured**: a Task under #2328
  ([#2297](https://github.com/eQuantic/equantic-ui/issues/2297)). `scripts/runtime-core-split.cs` splits the core every
  page downloads by area, from the set's metafile and source maps, with each area's raw bytes and its marginal saving
  at Brotli 11 and gzip 9. The core is 579,133 bytes raw. The Server sends it at 207,876 bytes, compressed at Brotli's
  fastest level, where Brotli 11 gives 156,623. The .NET semantics are 41.1% of its module bytes. Four cuts are filed with their
  measured savings: #2338 (the set precompressed at Brotli 11), #2339 (a page imports the .NET semantics it uses), #2340
  (device realizations leave the core) and #2341 (no table viewport for a page with no table).
