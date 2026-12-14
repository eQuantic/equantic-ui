# Tasks

## 1. Measured

- [x] 1.1 Every level of the ramp read back on Vulkan on the GTX 1070, beside two models in double precision, the exact blend and the blend of an 8-bit-rounded source. Verify: the GPU equals the rounded model at 224 of 256 levels, against 94 for the exact one, and misses by 3 at exactly the levels the rounded model predicts

## 2. The bound

- [x] 2.1 `BlendPrecision`: one level more on Vulkan, with the measurement in its comment. Verify: the test passes on this GPU, at 3 over the light surface and 2 over the dark one, and the most plausible wrong fix (only the light surface's bound raised to 3) still fails over the dark surface, at 2

## 3. Documentation

- [x] 3.1 One ledger entry under `docs/ledger/` citing #2189
