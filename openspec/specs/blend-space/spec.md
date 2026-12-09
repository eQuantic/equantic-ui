# blend-space Specification

## Purpose
How Photon composites a translucent paint over what is below it: in the sRGB-encoded values the browsers, Flutter
and Skia blend, so a page reads alike on both targets, while an image keeps the look its linear filter gives it and
text keeps the weight a blend in linear light gave its glyphs.

## Requirements

### Requirement: Photon blends translucency in sRGB-encoded values, as the web does

Every target Photon draws into SHALL store sRGB-encoded, premultiplied values, and a translucent paint SHALL blend
over what is below it in those values, as the browsers and Flutter blend, on the Reference backend, Metal and Vulkan
alike. A group composited at an opacity SHALL blend the same way. An image SHALL be filtered in linear light, as
before, and encoded before it blends.

#### Scenario: White at half alpha over black

- **WHEN** a white paint at half alpha, or a white group at half opacity, is drawn over black
- **THEN** Photon reads 128, as Chromium 156 reads it, within 1, where a blend in linear light read 188

#### Scenario: A faint white over a dark colour

- **WHEN** white at an alpha of 31/255 is drawn over `#3E2723`, and a white group at 9% opacity over `#1B5E4B`
- **THEN** Photon reads (85, 65, 62) and (48, 108, 91), as Chromium 156 reads them, within 1

#### Scenario: Two colours

- **WHEN** red at half alpha is drawn over blue
- **THEN** Photon reads (128, 0, 127), as Chromium 156 reads it, within 1

#### Scenario: An image keeps its look

- **WHEN** an opaque image is drawn
- **THEN** each of its pixels reads the byte the image holds, as before

### Requirement: Text keeps the weight a blend in linear light gave it

A glyph's coverage SHALL be corrected before it blends, so text keeps the weight a blend in linear light gave it, on
the Reference backend, Metal and Vulkan with the same values. The correction SHALL be Skia's mask gamma with the
contrast at zero: the ground guessed as the perceptual inverse of the text's luminance, its luminance weighed by ITU-R
BT.709, and the coverage left as it is where the two are within 1/256. Only text SHALL take it: an icon's or an
artwork's coverage SHALL blend as the browser blends an SVG.

#### Scenario: Dark text on a light ground, and light on dark

- **WHEN** every level of glyph coverage is drawn as black text on white, and as white text on black
- **THEN** each pixel is the linear blend of that coverage, within 1, where a blend without the correction misses by
  up to 73/255

#### Scenario: A theme's text on its own ground

- **WHEN** every level of glyph coverage is drawn as Material's on-surface grey over its light surface, and its light
  grey over its dark surface
- **THEN** each pixel is the linear blend of that coverage within 2/255 on the light surface and 1/255 on the dark one

#### Scenario: An icon is not text

- **WHEN** an icon's coverage of one half is drawn black over white
- **THEN** it reads 128 within 2, as the browser blends an SVG, where the same coverage as text reads 188 within 1
