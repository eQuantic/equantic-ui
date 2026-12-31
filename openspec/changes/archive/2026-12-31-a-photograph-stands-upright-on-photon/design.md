# Design

## Prior art

- **Flutter** turns the pixels itself, after the codec. Its generator (`BuiltinSkiaCodecImageGenerator`) reads the origin Skia's codec
  states, for a JPEG, a PNG and a WebP alike, answers the exchanged size where the picture lies on a side, and orients the pixels it
  decoded into a second buffer. Skia's generator over ImageIO does the same from `kCGImagePropertyOrientation`. On Android the formats
  Skia does not read go to the system's `ImageDecoder`, from Android 9.
- **.NET MAUI** leaves it to what decodes: Glide on Android, which reads the EXIF and rotates the bitmap, and `UIImage` on Apple, which
  carries its orientation beside the pixels until it is drawn.
- **Blazor** leaves it to the browser.

This change takes Flutter's shape, the turn after the decoder and one implementation of it. It differs on WebP, where Flutter turns by
the EXIF and Chrome and Firefox do not: the web is the other half of the same C# here, so what a browser shows decides.

## What was measured

Chrome 159, WebKit (Safari's, macOS 27.3) and ImageIO over the same files. The browsers show each upright unless the table says
otherwise. ImageIO's pixels were the stored ones for every file.

| File | Chrome | WebKit | What ImageIO states |
|---|---|---|---|
| JPEG and PNG, 1 to 8 | upright | upright | the file's number |
| JPEG, EXIF after the frame header | upright | upright | 6 |
| JPEG, two EXIF blocks, 6 then 3 | the first | the first | 6 |
| JPEG, the number 9 | as stored | as stored | 1 |
| PNG, `eXIf` after the picture's data | as stored | as stored | nothing |
| WebP with EXIF 6 | as stored | turned | 6 |
| HEIF turned in its container | not decoded | turned | 6 |
| AVIF turned in its container | turned | turned | 8 |

`BitmapFactory` answers the stored pixels of a JPEG and a PNG too, on Android 9 and 16. Turned by what `ExifInterface` states, the HEIF
came out upright on both, and the AVIF at its shown size on 16. Android 9 does not decode an AVIF.

## Decisions

**No decoder is asked to turn.** `ImageDecoder` turns by itself and starts at Android 9, where the shell starts at 8. WIC turns by a
rotator that has to be told the orientation. ImageIO turns when it makes a thumbnail, which draws the picture again at a size it is
given. Each would leave the reading to us, or be one more path with its own answer.

**The reading is ours for a JPEG and a PNG, and the platform's for a HEIF and an AVIF.** ImageIO states 6 for a WebP that
Chrome and Firefox show as it is stored, so asking each platform would be an answer of its own from each. The turn of a HEIF
is in its container, `irot` and `imir` among the properties of its main item, and only a platform that decodes the format has any use
for it: `OrientationOf` answers null for a format it does not read, and the loader asks its platform.

**The JPEG is walked to its first scan.** The build stopped at the frame header, so it stated the stored size for a file whose EXIF comes
after it, where a browser turns the picture.

**The pixels are turned after they are decoded, into a second array.** A turn in place saves the second one and is a walk of cycles with
no locality. The two are held together while one is written from the other, and the decoded one goes with the call. A picture that is
upright, which most are, is answered as it is, with no copy.

**The size of a picked picture is the shown one.** `ImageData` says the browser's `naturalWidth` on the web, which is turned.

**One table, one shown picture.** The eight JPEGs hold the same picture stored eight ways: three blocks by two, each of a colour of its
own, so a missing turn is another size and a wrong one another arrangement. Core Graphics, WIC and Android are held to the same pixels,
the build and a picked picture to the same size. Android 9 reads the whole range of a HEIF's colours as the narrower one of video,
which the table allows for and the loader leaves as the system answers.
