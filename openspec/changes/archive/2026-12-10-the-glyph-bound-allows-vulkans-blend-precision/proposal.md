# Proposal

Closes #2189, a Bug under #2069 (The transpiler's fences hold on every path, part six).

## Why

On an NVIDIA GeForce GTX 1070 (driver 560.94, Windows 11), `AGlyphKeepsItsWeightTests` failed on Vulkan, on `main` as well. On-surface over Material's light surface came out 3 levels from the linear blend, at coverage 162, where the bound is 2.

The cause is the blend unit, not the shader. Vulkan blends a fixed-point attachment at the attachment's own precision, and this GPU rounds the shader's premultiplied colour and alpha to 8 bits before it blends. Measured on 2026-12-10, with every level of the ramp read back:

- **Which model the GPU follows:** the GPU equals the prediction of an 8-bit-rounded source at 224 of 256 levels. An exact blend predicts only 94.
- **Where it misses:** the levels past the bound are exactly the five that rounding predicts (162, 172, 173, 223 and 224).
- **The dark surface:** the same rounding reaches 2 where the exact blend reaches 1, and the GPU drew 2.

No shader can undo a rounding the blend unit makes after it.

## What Changes

`AGlyphKeepsItsWeightTests` holds Vulkan to the bound plus one level, the blend unit's rounding, and says why with the measurement. The Reference backend and Metal keep the bounds they had.

For a developer using the SDK nothing changes: the pixels are the GPU's own, and the test now holds Vulkan to what Vulkan permits.

## Capabilities

No capability changes: the test's bound follows a measurement, and no behaviour of the engine moves (`skip_specs`).

## Impact

`tests/eQuantic.UI.Native.Engine.Tests/AGlyphKeepsItsWeightTests.cs` alone. Principles 9 (a pin, widened by exactly what a measurement explains) and 14 (the divergence is explained, not muted).
