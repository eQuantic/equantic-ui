# Tasks

## 1. The contract

- [x] 1.1 `ColorGlyphPage` and `TextRaster.ColorPages`, null for a text with no colours
- [x] 1.2 `ColorGlyphs`: the ink told from the colours, a line at a time, in pages cut to what they hold

## 2. The engine

- [x] 2.1 An Rgba8 texture at the paint's alpha, in the Slang source and in the Reference backend
- [x] 2.2 The realizer draws the pages after the coverage, for a text, its runs and a field
- [x] 2.3 A gradient through the outline of a page

## 3. The shells

- [x] 3.1 Core Text, with the letters drawn as they are alone
- [x] 3.2 Android
- [x] 3.3 DirectWrite

## 4. Proof

- [x] 4.1 The rule, with no font: `ColorGlyphsTests`
- [x] 4.2 The platform's own emoji on the Reference backend, Metal and Vulkan: `AColorEmojiKeepsItsColorsTests`
- [x] 4.3 The golden `color-glyphs`, on the three backends
- [x] 4.4 A real screen on the iOS Simulator and on an Android emulator, in both themes
