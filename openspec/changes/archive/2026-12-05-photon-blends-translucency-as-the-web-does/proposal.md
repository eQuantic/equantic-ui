## Why

Closes #1953, a Bug under #1587. Photon blended translucency in linear light, and the browsers and Flutter blend the
sRGB-encoded values, so the same translucent paint came out lighter on Photon than on the web. Measured in Chromium 156,
each CSS scene drawn into a canvas through an SVG image and read back, and on Photon before this change, on the
Reference backend, Metal and Vulkan alike:

| Scene | Chromium 156 | Photon before |
|---|---|---|
| white at alpha 128 over black | 128 | 188 |
| a white group at `opacity: .5` over black | 128 | 188 |
| white at alpha 31 over `#3E2723` | (85, 65, 62) | (113, 104, 103) |

The cause was the targets' format. Every target was `*_sRGB`, so the hardware decoded what it held, blended in linear
light and encoded again. #1938's dark slabs carry a faint white over `#3E2723` and `#1B5E4B`, up to 56/255 apart
between the two spaces, and its cross-target golden fenced them out until this is fixed.

## What Changes

Nothing an app writes changes. A translucent paint on Photon reads what it reads in a browser.

- **Every target stores encoded values.** Metal's and Vulkan's render targets, layers, blur levels and windows are
  8-bit UNORM, so the hardware blends the stored values as the browsers do. Vulkan's swapchain takes a UNORM format in
  the sRGB colour space, and a Metal window's layer is `BGRA8Unorm`.
- **The shaders write encoded, premultiplied colours.** They are regenerated from the one Slang source. A layer's and a
  mask's composite scale what the layer holds, which is encoded now too.
- **An image keeps its look.** It keeps its sRGB view, so it is filtered in linear light as before, and the shader
  encodes the filtered value before it blends. An opaque image's pixels read the bytes it holds.
- **The CPU follows.** `PremultipliedColor` replaces `LinearColor`, and the Reference backend, the CPU blur, the
  tiling sampler, the tile compositor and the readback work in the encoded space.
- **Text keeps its weight.** Blended in encoded values, a glyph's antialiased edge would come out thinner for dark text
  on a light ground and heavier for light text on a dark one, up to 73/255 apart at an edge pixel. Its coverage takes a
  correction first, so text keeps the weight the linear blend gave it while every other paint blends as the web does.
  The correction is Skia's mask gamma, `SkTMaskGamma_build_correcting_lut` in `src/core/SkMaskGamma.cpp`, with the
  contrast at zero, since the target is the linear blend's own weight and not a heavier one: the ground is not known
  where a glyph is drawn, so it is guessed as Skia guesses it, the perceptual inverse of the text's luminance
  (`dst = 1 − src`), and the coverage is the one that blends over it, in encoded values, where a blend in linear light
  lands. Skia's guard leaves the coverage as it is where the two luminances are within 1/256. The luminance weighs the
  decoded channels by ITU-R BT.709 (0.2126, 0.7152, 0.0722), the primaries sRGB shares. `GlyphCoverage.Correct` is the
  normative rule, the Reference backend calls it, and `glyphCoverage` in the Slang source transliterates it for Metal
  and Vulkan, which read it for the commands text draws (`DisplayListBuilder.Glyphs`). Only text takes it, as only
  Skia's glyphs do: an icon's or an artwork's coverage blends as the browser blends an SVG.
- **#1938's dark slabs join the cross-target golden.** The three slabs are scenes of their own on `/azulejo`, drawn
  from the same C# as their goldens, and the browser is held to them as to the hero.

The experimental native surface moves: `PremultipliedColor`, `PremultipliedColor.FromLinear`,
`ColorSpace.ToPremultiplied`, `ColorSpace.LinearToEncoded`, `ColorSpace.EncodedToLinear`, `ColorSpace.ToByte`,
`GlyphCoverage`, `DrawCommand.Glyphs` and `DisplayListBuilder.Glyphs` join it, and `LinearColor`,
`ColorSpace.ToPremultipliedLinear` and `MetalBackend.PixelFormatBgra8UnormSrgb` leave it, the last for
`MetalBackend.PixelFormatBgra8Unorm`.

## Capabilities

### New Capabilities

- `blend-space`: Photon blends translucency in sRGB-encoded values, as the web does.

### Modified Capabilities

- `box-paint`: a vector tile at half opacity over black reads 128, half the encoded value, as the web draws it, and
  Cura's dark slabs are compared across targets like the hero.

## Impact

- `ATranslucentPaintBlendsAsTheBrowserDoesTests` holds the five scenes Chromium was measured on, on the Reference
  backend, Metal and Vulkan. On main each one fails on all three.
- Every Photon golden whose translucent pixels moved is regenerated, and the largest were looked at before and after.
- The tests that held the linear blend read the web's value: a group at half opacity is 128 over black and over white.
- `AGlyphKeepsItsWeightTests` draws every level of glyph coverage as text and holds each pixel to the linear blend, on
  the Reference backend, Metal and Vulkan, the same on all three. What remains: nothing for black on white and white
  on black, where the guess is the ground; 2/255 for Material's on-surface grey over its light surface (at coverage
  147) and 1/255 for its light grey over its dark one, where the ground is not quite the guess. Without the correction,
  black on white misses by 73/255 and the light surface by 55/255. The same ramp drawn as an icon reads 128 at half
  coverage, as an SVG does. The glyphs themselves are not yet measured against Chrome's text, which rasterizes its own
  outlines with its own hinting; that comparison is a follow-up.
