## 1. Measure (#1953)

- [x] 1.1 Photon's blend of a translucent white over black and over a dark colour, on the Reference backend, Metal and
  Vulkan
- [x] 1.2 The same scenes in Chromium 156

## 2. Blend in the encoded space

- [x] 2.1 UNORM targets, layers and windows on Metal and Vulkan, images on their sRGB views
- [x] 2.2 The shaders write encoded, premultiplied colours, regenerated from the Slang source
- [x] 2.3 `PremultipliedColor`, and the Reference backend, the CPU blur, the tiling sampler, the tile compositor and the
  readback in the encoded space

## 3. Text keeps its weight

- [x] 3.1 `GlyphCoverage`, Skia's mask gamma with the contrast at zero, called by the Reference backend and
  transliterated in the Slang source for Metal and Vulkan, for the commands text draws
- [x] 3.2 `AGlyphKeepsItsWeightTests`, failing without the correction on all three backends

## 4. Proof, documentation and the suites

- [x] 4.1 `ATranslucentPaintBlendsAsTheBrowserDoesTests`, failing on main
- [x] 4.2 Every moved golden regenerated, the largest looked at before and after
- [ ] 4.3 #1938's dark slabs join its cross-target golden
- [x] 4.4 A ledger entry under `docs/ledger/`
- [ ] 4.5 Every test project of the solution with the Conformance suite in full, each read by its exit code
