# Tasks

## 1. Measured

- [x] 1.1 `VulkanParityTests` on an NVIDIA GeForce GTX 1070 (driver 560.94, Windows 11). Verify: `tiled-texture` and `tiled-texture-rotated` fail, the difference only in the two pixel rows after each horizontal seam
- [x] 1.2 The shader rebuilt there with `index % size` corrected when negative, which still takes `OpSRem` of -1. Verify: both scenes fail the same way

## 2. The fix

- [x] 2.1 `tileIndex` takes the remainder of a non-negative index only, and the outputs are regenerated. Verify: the 30 Vulkan parity scenes, the goldens and the generated-shader guards pass on that GPU (138 passed)
- [ ] 2.2 `Sdf.metallib` regenerated on a Mac with the Xcode Metal toolchain. Verify: the macOS job's Metal parity passes

## 3. Documentation

- [x] 3.1 The comment beside `tileIndex` says which driver read the remainder how
- [x] 3.2 One ledger entry under `docs/ledger/` citing #2175
