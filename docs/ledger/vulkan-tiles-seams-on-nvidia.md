- **2026-12-10 · A tiled texture's horizontal seams draw on an NVIDIA GTX 1070 as the Reference draws them**: a Bug
  under #203 ([#2175](https://github.com/eQuantic/equantic-ui/issues/2175)). On that GPU (driver 560.94, Windows 11)
  the Vulkan backend drew the two pixel rows after every horizontal seam of the golden scenes' 4-by-3 tile wrong, and
  never a vertical seam. The filter's upper row there is texel row -1, which `tileIndex` wrapped with
  `((index % size) + size) % size`; SPIR-V defines `OpSRem` of a negative dividend, and the driver answered it wrongly
  for the height of 3. Rebuilt on that machine (#2173), a form that still took the remainder of -1 failed the same way,
  and one that takes the remainder of a non-negative index only passes all 30 Vulkan parity scenes. Proposed and
  archived through OpenSpec, with no requirement of the product moving.
