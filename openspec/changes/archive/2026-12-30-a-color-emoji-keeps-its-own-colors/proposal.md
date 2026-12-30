# Proposal

Closes #1073, a gap of the native text (#849).

## Why

A color emoji in a Photon text was drawn as a one-colour shape in the ink of the text around it: `☀️` a black disc on the
light theme, `😀` a filled circle. A shell hands the engine what it drew of a text as coverage alone, one byte a pixel, and
the engine pours the ink through it, so whatever a font has in colour is lost before it is drawn. The browser draws the same
text of the same app in the emoji's own colours, and people type emoji in every field a phone has.

## Prior art

- **Flutter** first. Impeller keeps two atlases, `kAlphaBitmap` for the glyphs drawn in the ink and `kColorBitmap` for the ones
  with colours of their own, and a text whose frame `HasColor` is drawn from the second. Its `glyph_atlas.frag` multiplies a
  colour glyph by the ink's **alpha** only (`value * text_color.aaaa`), and draws the silhouette, in the ink, where the text
  is painted through a colour source such as a gradient.
- **The browser**, which is what Blazor draws with, measured in Chrome: `color` with an alpha fades an emoji and its hue does
  nothing to it, `opacity` fades it with the letters, and `background-clip: text` paints a gradient through its outline. A bare
  `☀` or `❤` is whatever the platform's font fallback picks for it.
- **.NET MAUI** hands a text to the platform's own control, so an emoji is in its colours and it has no renderer to teach.

The three agree on what a person sees, and it is what is drawn here.

## What Changes

- **A text's raster carries its colours beside its coverage**: `TextRaster.ColorPages`, one small RGBA page for each emoji or
  group of close ones, no larger than what it holds. A text with none carries nothing more than it did.
- **What is colour is told by the pixels, not by a list of characters.** A shell draws the text in white and in black, and what
  the two differ in is the ink. The rest is colour. One rule, `ColorGlyphs`, serves every shell, and it holds for any color
  font, a glyph that is part ink and part colour included.
- **The engine draws a coloured glyph at the ink's opacity and in none of its colour**, on the Reference backend, on Metal
  and on Vulkan. A gradient text is painted through the emoji's outline.
- **The shells**: Core Text (iOS and macOS), Android's text and DirectWrite (Windows). Core Text draws the letters of a line
  that holds an emoji as it draws any others.

## What does not change

- What a text measures, where it wraps and where it is cut.
- Which characters a platform draws in colour without a variation selector: iOS and Android draw a bare `☀` in colour, and the Mac
  in the ink.
- There is no Linux shell in this repository, so there is nothing to draw there yet.

## Impact

- `ColorGlyphPage`, `ColorGlyphs` and `TextRaster.ColorPages` in `src/eQuantic.UI.Native.Framework/Text`.
- `ColorGlyphTexture`, `TextRasterCache.Entry.Colors` and `EmitVisitor.Text.cs` in `src/eQuantic.UI.Native.Components`.
- `textured_rgba_fragment` in `Sdf.slang`, regenerated, and `ReferenceBackend`: an Rgba8 texture is drawn at the alpha of the paint
  it is given. Every image drawn before was given an opaque one.
- `CoreTextService`, `AndroidTextService`, `DirectWriteTextService` and `CoverageCanvas`.
- `openspec/specs/color-glyphs`, a new capability.
