## Why

Closes #682 ("An Image cannot fill its column: it takes a fixed width and height only"), slice 10 of
feature #2451 ("The style primitives a design system needs, drawn alike on both targets"), a sub-issue of
epic #1035. The plan is `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`: decision
P10, gap H12.

`Image(string source, float width, float height, …)` (`src/eQuantic.UI.Primitives/Nodes/Image.cs`) is a
box of two numbers, because "layout can never infer extent from an undecoded source". That reason holds,
and the conclusion does not follow from it: what layout needs before the file arrives is the box's
ASPECT, never its pixels. So a photograph cannot follow its column, and every app that has one writes
CSS for it. Cura writes three rules of `img { display: block; width: 100%; height: auto; aspect-ratio: … }`
(`Cura.Web/wwwroot/css/landing.css`), eQuantic's site, eQuantic.Auth and Cura each compute a logo's width
from its height by hand (`height * 348.82f / 432f`, `identity.LogoWidth / 5.5f`), and `Markdown` draws an
image as a link because it has no size to give one. `Drawing` already takes a `SizeValue` width and
derives its height from the artwork's aspect, since its artwork arrives as data.

Measured for this change (design.md, "Measured"): today's markup already shifts and already differs from
Photon. An `<img>` in a box leaves the text line's descent under it (4 px in Chromium 145, 5.6 px in
Firefox 146), and a fixed-size image in an overflowing row is squeezed to 100 px before its file arrives
and 133 px after it, where Photon keeps both.

## What Changes

For a developer, an image is sized like every other box, and the picture's own size comes with its name:

```csharp
Image(Images.CaregiverAtHome, SizeValue.Fill, aspectRatio: 4f / 5, label: Strings.Families_Photo,
    cornerRadius: new CornerRadii(24))      // the column's width, the design's 4:5, the photograph covering it
Image(Images.BrandLogo, height: 28, label: "eQuantic")          // the width follows from the file's own aspect
Image(photo.Url, SizeValue.Fill, aspectRatio: 4f / 3)           // a source known when the code runs
Image("/images/hero.jpg", 640, 360, label: "The team")          // as written today, unchanged
```

- **`Image`'s width and height are `SizeValue`** (a number of dp, `SizeValue.Fill`, the window less an
  inset, or left out), and it gains **`aspectRatio`**, the last parameter. An axis left out follows from
  the other and the aspect: the one declared, or else the picture's own. Both given, the box is those and
  the fit draws the picture in it, as today. The constructor stays one, every existing position keeps its
  place, and a number still converts.
- **New `ImageSource`** (`eQuantic.UI.Primitives`): where a picture is, and the size its file states
  (`new ImageSource("/images/hero.webp", 1080, 1447)`). A `string` converts to one that states no size, so
  every source written today still compiles. `Image.Source`, `Image.DarkSource` and `Avatar`'s image take
  it.
- **New generated `Images` catalog**: the web SDK's build reads the header of every picture under the
  app's web root (`wwwroot`: PNG, JPEG with its orientation, GIF, WebP, AVIF, SVG) and writes one C# class
  with an `ImageSource` per file, beside `Vectors` and `Fonts`. The size reaches the server's render, the
  browser's module and Photon the same way, as a value in the app's own code. No image library is added:
  the headers are read in plain C# by the tool that already writes `Vectors`.
- **An image that needs an aspect nobody states is refused**: `ArgumentException` where it is built, on
  the server and in the browser's twin alike, naming the source; and a build error, **EQ3109**, where the
  source is a string constant, in every build and in the editor as it is typed.
- **The web writes the box before the file arrives**: the sizes, `aspect-ratio` as a bare ratio and
  `fit-content` on the axis it derives, so no line stretches it and nothing moves when the file arrives.
  Every image is a block, a filling one may shrink (`min-width: 0`) and a fixed one may not
  (`flex-shrink: 0`), as every other box. **Photon measures the image in the room it is given.** An email
  keeps sizing by pixel attributes and refuses a fill.
- **A dark artwork is drawn in the light one's box.** Where the box's aspect is read from the files and
  the two disagree, the image is refused where it is built, naming both.

A number and a string still convert, and every existing call of the constructor compiles. An app that has a type or a
namespace named `Images` in its root namespace, and pictures under `wwwroot`, moves the catalog with `EqImagesNamespace`.
What moves in the public surface is the type of three members, declared below. What changes on a page
that changes no code: an image in a box no longer leaves a text line's descent under it, and a fixed-size
image in an overflowing row is no longer squeezed. Both become what Photon already draws.

## Capabilities

### New Capabilities

- `image-layout`: how an image's box follows from its two sizes and its aspect, what is refused, what the
  web writes so that nothing moves when the file arrives, how Photon measures it, and how a dark artwork
  shares the box.
- `image-catalog`: how the pictures under an app's web root become the typed `Images` catalog, which
  formats' headers are read and what a file that states no size gets.

### Modified Capabilities

- `build-analyzers`: a new diagnostic, EQ3109, for an image built from constants that needs an aspect no
  one states.
- `email-realizer`: an image in an email derives the dimension it leaves out, and a fill is refused.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`, contract): `Image`'s constructor, `Width`, `Height`, `Source`
  and `DarkSource` change type; `Image.AspectRatio`, `Image.Aspect`, `Image.HeightAt`, `Image.WidthAt` and
  `ImageSource` arrive. `PublicAPI.Unshipped.<branch>.txt` carries the `*REMOVED*` lines of the old constructor and the
  four properties, and the additions.
- **Components** (`eQuantic.UI.Components`, contract): the `Image` factory mirrors the constructor;
  `Avatar`'s `imageSource` takes an `ImageSource`. `Markdown` keeps drawing an image as a link, and
  design.md says why.
- **Web realizer and its twin**: `WebLoweringVisitor.Graphics.cs` (`LowerImage`, `Framed`, `Fills`) and
  `shared/lowering/graphics.ts`, `shared/vocabulary.ts`, `shared/nodes.ts`, `shared/value-types.ts`,
  `shared/components/UI$image.ts`; the component parity fixture and the transpiled pins regenerate, and
  the served runtime's budget takes a delta.
- **eqc**: no new strategy. `ImageSource`'s conversion from a string is marked `[ConversionPassesThrough]`,
  as `SizeValue`'s from a number is, and the catalog is a static class of read-only fields, which eqc
  already writes as one module, as it writes `Vectors`.
- **Photon** (`eQuantic.UI.Native.Framework`, `eQuantic.UI.Native.Components`, experimental):
  `MeasureVisitor`'s measure, minimum width and declared size kind of an image; the emit reads
  `Source.Location`. No shell changes.
- **Email realizer**: `EmailVisitor.Visit(Image)`.
- **Analyzers** (`eQuantic.UI.Generators` and the native generator): EQ3109, with its row in
  `docs/DIAGNOSTICS.md` and the wiki's Diagnostics page.
- **SDK** (`eQuantic.UI.Sdk`): the `_EqImageInputs` and `EqImages` targets, beside `EqVectors`; eqicon
  (`eQuantic.UI.Native.Build`) gains the `images` command and the header reader; EQ4016, a warning, for a
  picture that states no size.
- **Developer surface**: `EqImagesNamespace` joins
  `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`, for an app whose own `Images` the class would
  collide with. Where the class is written is the SDK's own, and no property of an app's says it.
- **Templates and samples**: no template draws an image. `samples/PhotonDesktop/Studio/Gallery.cs` (two
  images, both sizes given) compiles unchanged; the dashboard sample gains the screen that proves a
  filling image on the web, and the desktop sample the same frame on Photon.
- **Docs**: the wiki's Image page in its five languages (a section under the next release's mark),
  Diagnostics, the ledger entry, a new "Images" area in `docs/PRIOR-ART.md`, three rows in
  `docs/FLUTTER-PARITY.md`, and the plan's rows for slice 10.
- **Principles followed** (`docs/PRINCIPLES.md`): 1 (three stylesheet rules leave an app), 2 (the gap is
  "an image is sized by layout", and Cura's frames are one test of it), 5 (`aspectRatio` is the
  vocabulary's own word, already `BoxStyle.AspectRatio` and Flutter's; an address under the web root is a
  target's word, and the catalog's member is not), 6 (the prior art opens design.md), 9 (the build reads
  the file into a typed value, the mechanism `Vectors` and `Fonts` already are; the refusal fails), 13 (no
  old shape is kept), 14 (three defects found by measuring are fixed in the realizer, never in an app).
  None is bent.
