# Design

## Prior art

- **Flutter** decodes with Skia's own codecs, which it carries in the engine, on every platform. On Android it also asks the system
  (`FlutterJNI.decodeImage`, over `ImageDecoder`) for the formats Skia's codecs do not read, HEIF first, and answers nothing below
  Android 9. Its Skia generator turns the picture by the orientation its file states (`BuiltinSkiaCodecImageGenerator`), and it hands
  the engine premultiplied pixels. What it costs is the codecs' size in every app.
- **.NET MAUI** hands the file to Glide (`PlatformInterop.loadImageFromFile`), a third party's library that every Android app then
  carries, and looks a name that is no file up in the app's drawable resources.
- **Blazor** leaves it to the browser.

This shell takes the system's decoder, as the Apple and Windows ones do: no codec to carry and no third party, and what the device
decodes, an app shows. The orientation is the one point where Flutter does better today, on every shell of ours, and #3072 is where
it is settled for all of them at once.

## Decisions

**`BitmapFactory`, not `ImageDecoder`.** `ImageDecoder` starts at Android 9 and the shell at 8. Two decoders would be two answers to
hold to one table, for nothing an app sees.

**The size first.** The header is read alone and counted by `RgbaImage.ByteCount` before the system allocates a pixel, as the other
loaders count it.

**Straight alpha, from the decoder.** The engine's contract is straight sRGB. `BitmapFactory` answers it directly when told to, so
nothing divides the alpha back out of the colours, which loses the ones under a low alpha.

**A layout that was not asked for is read by the platform.** The configuration asked for is a hint. A picture of sixteen bits a
channel comes in half floats, which hold linear light on Android 9 and the encoded colour on Android 16, and Android 8 leaves a GIF
in its palette, a byte a pixel, with no configuration at all. `Bitmap.getPixels` answers straight sRGB colours for every one of
them, a row at a time. `Bitmap.copy` to eight bits does not: Android 9's writes the linear values as they are, and a grey of 128
came to 55. ARGB_8888, which is what a photograph comes in, is copied row by row.

**The pixels go at once.** `Dispose` lets go of the reference and leaves the pixels to Java's collector, which does not count them.
`Recycle` gives them back when the copy is done.

**Proved on a device.** The decoder is the system's, so no suite that runs on .NET has it. The app of the tests reads the shared table
through the loader and draws three pictures through the shell, and the script reads the log and counts the colours of the screen: a
loader that reads everything and that no host was given draws nothing, and only the screen says so. What a suite can hold anywhere is
that every shell gives its host a loader, and it does.
