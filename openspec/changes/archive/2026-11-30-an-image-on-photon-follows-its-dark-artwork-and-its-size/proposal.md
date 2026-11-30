# Proposal

Closes #1945 and #1949, two Bugs under #1587.

## Why

On Photon an `Image` ignored its `DarkSource`: `EmitVisitor.Media.cs` read `Source` alone, so a dark window drew the
light artwork, an ink wordmark on a dark surface, where the web shows one of the pair by the palette's mode.

The Apple image loader counted a decoded image's buffer in `int`, and so did the Windows one: for a very large image
the product wrapped, a header claiming 65,536 by 65,537 pixels came to 262,144 bytes, and the buffer was far shorter
than the pixels it described. Since #1937 a raster tile reads those bytes in managed code, so the short buffer threw
in the middle of a frame instead of failing the decode.

## What Changes

- **The image draws the artwork of the window's mode.** In dark mode Photon draws `DarkSource`, where the image has
  one, and `Source` otherwise, as `PatternPainter` already picks an `ImagePattern`'s. The mode is read every frame, so
  a mode switched with the window open draws the other artwork; the decode cache keys each by its own source.
- **A decoded image's buffer is counted wide, once.** `RgbaImage.ByteCount(width, height)` counts the RGBA bytes in a
  type no product of two pixel counts overflows, and refuses an image an array cannot hold with a
  `NotSupportedException` that names its size. The CoreGraphics and WIC loaders ask it before they allocate.

For a developer: an `Image` with a `DarkSource` looks on Photon as it does on the web, and an image too large to
decode fails with its size rather than drawing short or throwing elsewhere.

## Impact

- `src/eQuantic.UI.Native.Components`: `EmitVisitor.Media.cs`.
- `src/eQuantic.UI.Native.Framework`: `RgbaImage.ByteCount`, declared in the API file (the native track is
  experimental, `EQX0001`).
- `src/eQuantic.UI.Native.Shell.Apple` and `src/eQuantic.UI.Native.Shell.Windows`: the two image loaders.
- The web does not change. The developer surface does not move.

Principles followed: one rule written once (the buffer's count), read by every loader; the realizer resolves the
pair as it resolves a colour token's, with no branch in app code.
