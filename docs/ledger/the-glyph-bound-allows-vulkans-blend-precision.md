- **2026-12-10 · A glyph's weight is held on Vulkan to the precision its blend unit works at**:
  `AGlyphKeepsItsWeightTests` failed on Vulkan on an NVIDIA GeForce GTX 1070 (3 levels from the linear blend where
  the bound is 2). Read level by level, the GPU rounds the premultiplied source to 8 bits before it blends, as
  Vulkan allows for a fixed-point attachment: it matches that rounding at 224 of 256 levels and misses exactly
  where it predicts. Vulkan is held to the bound plus that one level; the Reference and Metal keep theirs
  ([#2189](https://github.com/eQuantic/equantic-ui/issues/2189)). Proposed and archived through OpenSpec.
