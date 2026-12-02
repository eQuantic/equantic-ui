- **2026-12-02 · Photon blends translucency in sRGB-encoded values, as the web does**: every target Photon drew into
  was `*_sRGB`, so the hardware blended in linear light and a translucent paint came out lighter than on the web: white
  at half alpha over black read 188 on the Reference backend, Metal and Vulkan, where Chromium 156 reads 128. Every
  target, layer and window is 8-bit UNORM now and the shaders write encoded, premultiplied colours, so the hardware
  blends as the browsers and Flutter do. An image keeps its sRGB view and its look, filtered in linear light and encoded
  before it blends. Text keeps its weight: a glyph's coverage takes Skia's mask gamma with the contrast at zero, so
  its edges blend where the linear blend put them, within 2/255 on Material's surfaces, while an icon blends as an SVG.
  #1938's dark slabs join the cross-target golden. `PremultipliedColor` replaces `LinearColor` on the experimental
  native surface ([#1953](https://github.com/eQuantic/equantic-ui/issues/1953)). Proposed and archived through
  OpenSpec (`openspec/specs/blend-space`).
