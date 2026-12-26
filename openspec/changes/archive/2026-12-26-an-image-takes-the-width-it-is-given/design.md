## Prior art

Every page below was read on 2026-12-26. `docs/PRIOR-ART.md` has no area for images and
`docs/FLUTTER-PARITY.md` no row for `Image`, `AspectRatio` or `ResizeImage`: this change adds both (tasks 9.4).

### Flutter (read first, weighs most)

- **`Image` and `RenderImage`.** `Image` takes a nullable `width` and `height` in logical pixels ("If
  non-null, require the image to have this width"; "If null, the image will pick a size that best
  preserves its intrinsic aspect ratio"). The render object decides in one function, read in
  `rendering/image.dart`: `_sizeForConstraints` folds the two numbers into the constraints, and then
  `if (_image == null) return constraints.smallest;`, else
  `constraints.constrainSizeAndAttemptToPreserveAspectRatio(...)` of the decoded picture over its `scale`.
  So an image with no size takes the SMALLEST size its constraints allow until the file is decoded, zero
  by zero in a loose parent, and its real size after: the layout moves when the picture arrives. Flutter
  got there because its image is an object of the running program, decoded by the engine, and no build
  step knows a file. What it costs the people who use it: an image that must not move the page is wrapped
  in a `SizedBox` or an `AspectRatio`, or given a placeholder of the right size in `frameBuilder` or
  `loadingBuilder`, by hand, with a size the app must learn somewhere.
- **`AspectRatio`** is a node around a child: "The widget first tries the largest width permitted by the
  layout constraints", "determines the height of the widget by applying the given aspect ratio to the
  width", and "If the maximum width is infinite, the initial width is determined by applying the aspect
  ratio to the maximum height". When no size meets both, it "will eventually select a size for the child
  that meets the layout constraints but fails to meet the aspect ratio constraints". That order (the
  width first, the constraints over the ratio) is the one this design takes.
- **`FittedBox`** "Scales and positions its child within itself according to fit", default
  `BoxFit.contain`, `Alignment.center`: the general form of what `ImageFit` and `FocalPoint` already are
  for a picture.
- **`ResizeImage`** (and `Image`'s `cacheWidth`/`cacheHeight`) "Instructs Flutter to decode the image at
  the specified dimensions instead of at its native size", "in physical pixels", and "is generally used to
  reduce the memory footprint of ImageCache". It is the app's to write, per image, in pixels it computes.

Sources: <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/rendering/image.dart>,
<https://api.flutter.dev/flutter/widgets/Image-class.html>,
<https://api.flutter.dev/flutter/widgets/AspectRatio-class.html>,
<https://api.flutter.dev/flutter/widgets/FittedBox-class.html>,
<https://api.flutter.dev/flutter/painting/ResizeImage-class.html>.

### .NET MAUI

`Image` has `Source` (an `ImageSource`, with "an implicit conversion operator that enables the filename to
be specified as a `string`"), and `Aspect` (`AspectFit`, `AspectFill`, `Fill`, `Center`). Its size is the
platform view's: "Images will be displayed at their full resolution unless the size of the Image is
constrained by its layout, or the HeightRequest or WidthRequest property of the Image is specified." The
source shows the measure waits for the file: Android's handler calls `SetAdjustViewBounds(true)` so "the
ImageView's OnMeasure method [can] account for the image's intrinsic aspect ratio during measurement", and
iOS's asks for a new measure once a stream's picture has arrived
(`SourceCouldChangeMeasuredSize` then `InvalidateMeasure`). MAUI does read image files at build ("At
build time, vector images are resized to the correct resolutions for the target platform and device"), and
hands the app nothing of what it read: the file is named by a string, and its size is known only to the
platform at run time. It costs the same
as Flutter's, a layout that moves, plus a name the compiler cannot check.

Sources: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/image>;
`src/Core/src/Handlers/Image/ImageHandler.Android.cs` and `ImageHandler.iOS.cs` of
<https://github.com/dotnet/maui> on `main`, read through the GitHub API.

### Blazor

A page writes `<img>` and sizes it in HTML and CSS: there is no model to read. The `Image` component on
aspnetcore's `main` (`src/Components/Media/src/Image.cs`, "A component that efficiently renders images from
non-HTTP sources like byte arrays") renders an `<img data-blazor-image>` with an object URL, a
`data-state` of `loading` or `error`, and whatever attributes the app adds. Width, height and aspect are
the app's attributes. Whether it ships in a released .NET was not checked.

Source: `src/Components/Media/src/Image.cs` of <https://github.com/dotnet/aspnetcore> on `main`.

### How a build reads a picture's size elsewhere

- **Next.js** has two kinds of source. "When you import a static image, Next.js automatically sets its
  width and height based on the file", and a string does not get that: "You **must** set both `width` and
  `height` properties unless: The image is statically imported. The image has the `fill` property", and
  "Since Next.js does not have access to remote files during the build process, you'll need to provide the
  `width`, `height`... props manually." The two numbers "represent the intrinsic image size in pixels. This
  property is used to infer the correct **aspect ratio** used by browsers to reserve space for the image
  and avoid layout shift during loading. It does not determine the rendered size". A `fill` image needs a
  parent the app positions in CSS.
- **Astro** draws the same line between two folders: "Imported image assets match the `ImageMetadata` type"
  (`src`, `width`, `height`, `format`), the component "infers width and height (for images it can process)
  based on the original aspect ratio to avoid CLS", and "Files in the `public/` directory are always served
  or copied into the build folder as-is, with no processing."

Both answer the same way, and it is the answer this design takes: **the build reads the file into a typed
value the code names, and the size travels in that value. A string carries none.** Neither reads a file
for a string, and neither keeps a table of sizes beside the program.

Sources: <https://nextjs.org/docs/app/api-reference/components/image> (last updated 2026-12-04),
<https://docs.astro.build/en/guides/images/>.

### What the design languages ask of an image

- **Material 3.** A card's anatomy lists an image, and the reference lays it across the card at a height
  the layout states (`layout_width="match_parent"`, `layout_height="194dp"`, `scaleType="centerCrop"`): the
  box is the layout's and the picture covers it. The carousel changes an item's width while it scrolls and
  the picture stays cropped in it ("Masking creates the best effect when `MaskableFrameLayout` contains a
  full-bleed image"), and its uncontained layout is "ideal for use cases where aspect ratios of the items
  must be maintained".
- **Carbon** states the ratios: "When sizing boxes, constrain dimensions to one of the aspect ratios shown
  below whenever possible" (1:1, 2:1, 2:3, 3:2, 4:3, 16:9), and ships an `AspectRatio` component "often
  useful alongside our grid components, or for media assets like images or videos", whose box takes its
  width from the grid.
- **Apple.** The Human Interface Guidelines' Images page states scale factors and formats and no rule for
  an image view's size. Read from the page's data.

What they share: the box follows the layout (a column's width, a card's, a carousel item's), its
proportions are the design's, and the picture is fitted into it. None sizes the box by the file. So the
aspect an image DECLARES is the first-class input, and the file's own is the default for the picture drawn
whole (a logo, an illustration).

Sources: <https://raw.githubusercontent.com/material-components/material-components-android/master/docs/components/Card.md>,
<https://raw.githubusercontent.com/material-components/material-components-android/master/docs/components/Carousel.md>,
<https://carbondesignsystem.com/elements/2x-grid/overview/>,
<https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/react/src/components/AspectRatio/AspectRatio.tsx>,
<https://developer.apple.com/tutorials/data/design/human-interface-guidelines/images.json>.
`m3.material.io` was not read (it answers a fetch that runs no script with an empty page, as the plan
found), so Material's own specification of a card's media is unverified beyond Google's reference above.

### The web platform

`aspect-ratio` "allows you to define the desired width-to-height ratio of an element's box", "At least one
of the box's sizes needs to be automatic in order for `aspect-ratio` to have any effect", and with both
`auto` and a ratio on an `<img>` "the given ratio is used until the content is loaded. After the content is
loaded, the `auto` value is applied, so the intrinsic aspect ratio of the loaded content is used." The HTML
Standard maps an `<img>`'s `width` and `height` attributes to "the dimension properties" and to "the
aspect-ratio property (using dimension rules)", whose form is `auto w / h`. So the attributes are a hint
that yields to the file: right when they ARE the file's size, a shift when they are a frame's.

Sources: <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/aspect-ratio> (Baseline
"since September 2021"), <https://html.spec.whatwg.org/multipage/rendering.html> (sections 15.2 and 15.4.3),
<https://web.dev/articles/optimize-cls> (last updated 2025-02-07).

### What this design does better

- Flutter and MAUI lay an unsized image out twice. Here an image whose box depends on an aspect HAS one
  before anything is decoded, or it does not build: the size is read when the app builds, or declared, and
  the missing case is a build error or an exception that names the source.
- Next.js and Astro give the typed value to a web page. Here the same value reaches the server's render,
  the browser's module and Photon's measure, because it is C# data in the app's assembly, the mechanism
  `Vectors` and `Fonts` already are, and its member is a compile error when the file is gone.
- Next.js asks the app for a positioned parent to fill and for CSS to keep an aspect. Here the node says
  it (`SizeValue.Fill`, `aspectRatio`), and the three declarations the browser needs so that no line
  stretches the picture and nothing moves were measured in two engines and are written by the realizer.

## Context

Measured in the tree at `acca40ab8`:

- `Image(string source, float width, float height, ImageFit fit, string label, string? darkSource,
  CornerRadii cornerRadius, Point? focalPoint, float zoom)` (`Nodes/Image.cs`). The web writes
  `width`/`height` in px, `object-fit`, and nothing else of layout (`WebLoweringVisitor.Graphics.cs`,
  `LowerImage`; twin `shared/lowering/graphics.ts`, `lowerImage`). Photon measures
  `new Rect(0, 0, node.Width, node.Height)` (`MeasureVisitor.cs`), declares the image `SizeKind.Fixed` on
  both axes (`MeasureVisitor.Intrinsics.cs`, `DeclaredSizeKind`) and paints the fit, the focal point and
  the zoom from the node's bounds and the decoded picture (`EmitVisitor.Media.cs`, `EmitImage`).
- `Drawing(VectorDrawing artwork, SizeValue width, float height = 0, …)` already fills its parent's width
  and derives its height (`Vector/Drawing.cs`, `HeightAt`), on the web as `width: 100%` and `aspect-ratio`
  (`LowerDrawing`), on Photon through `ResolveSelf`. `BoxStyle.AspectRatio` is the vocabulary's word for a
  box's ratio, "when exactly one axis is determined, the other derives from it".
- The build already reads files into typed values: `EqVectors` runs `eqicon vectors` over `Assets/**/*.svg`
  and writes `Vectors.g.cs` under the generated folder eqc reads, with the set of files recorded so that a
  deletion is noticed (`Sdk.targets`; `openspec/specs/vector-catalog`); `Fonts` is the second.
- EQ3106 is the precedent for the refusal: a constant outside what a parameter allows is a build error
  from the analyzer both SDKs carry, and "a value known only when the code runs is left to the parameter's
  own check" (`openspec/specs/build-analyzers`).
- The callers: `Avatar` (`new Image(source, side, side, …)`), the `Image` factory, two images in
  `samples/PhotonDesktop/Studio/Gallery.cs`, and the tests. `Card` and `EmptyState` take any node.
  `Markdown` draws `![alt](src)` as its alt text linked to the source, "an Image node is an explicitly sized
  slot by spec".
- The consumers: Cura's three frames are a 1080 by 1447 photograph drawn at 4:5 and at 4:3, and two of
  960 by 717 drawn at 4:3 (`file` on `Cura.Web/wwwroot/images`): **the frame's aspect is the design's,
  never the file's**. Its emblem, the site's logo and Auth's are the other case, a picture drawn whole
  whose width each app computes from its height by hand.
- `eQuantic.UI.Images` is an endpoint that resizes on demand, on SkiaSharp, and "is not wired to the
  `Image` node" (the wiki's Image page).

## Goals / Non-Goals

**Goals:** an image takes a `SizeValue` on each axis and an aspect; the box is known before any file is
read, on every target; the picture's own size is read when the app builds; a box that needs an aspect
nobody states does not build; Cura's three rules go.

**Non-Goals:** loading and error states, a placeholder, the decode crossfade (the node's v1 fences stay);
`srcset` and the optimizer's wiring to the node; a picture under `Assets/` served on the web and bundled by
Photon; a decode at the box's size. Each is named under Open with the issue to propose.

## Decisions

### 1. The shape

```csharp
public Image(ImageSource source, SizeValue width = default, SizeValue height = default,
    ImageFit fit = ImageFit.Cover, string label = "", ImageSource? darkSource = null,
    CornerRadii cornerRadius = default, Point? focalPoint = null, float zoom = 1, float aspectRatio = 0)
```

One constructor, every existing position where it was, `aspectRatio` last. `default(SizeValue)` is
`SizeValue.Hug` (`SizeKind.Hug` is 0), which for an image reads "left out": it has no content to hug but
its picture. The word is `aspectRatio` because the vocabulary already has it (`BoxStyle.AspectRatio`,
width over height, 0 for none) and Flutter does; it would exist if the web did not.

`Image.Aspect` is the ratio the box derives with: `AspectRatio` when declared, else the source's own, else
0. The box, on every target:

| Width | Height | The box |
|---|---|---|
| given | given | the two sizes. The aspect decides nothing where both resolve, and `Fit` draws the picture in the box. |
| given | left out | the width, and the width over `Aspect`. |
| left out | given | the height times `Aspect`, and the height. |
| left out | left out | the source's own width in dp (a pixel of the file is a dp), and that width over `Aspect`. |

"Given" is a number of dp, `SizeValue.Fill` or `SizeValue.WindowMinus`. Two rules complete it:

- **A fill with nothing to fill derives, like an axis left out.** `SizeKind.Fill` already "collapses to Hug
  when the parent is unbounded". So `Image(source, SizeValue.Fill, SizeValue.Fill)` in a column that sizes
  from its content takes the column's width and the width over its aspect, and with no aspect it has no
  extent on that axis, on both targets, before and after the file arrives.
- **The constraints win over the ratio**, as Flutter's `AspectRatio` decides. A box with a `MaxHeight`
  around a filling image is the box's cap: the image keeps its width and its aspect, and the box clips it
  when it says so (measured: 600 by 750 inside a box capped at 300). An image that must fit a capped box
  takes both axes (`SizeValue.Fill` twice) and its fit.

`Fit`, `FocalPoint` and `Zoom` do not change: they were defined against the box, and "the rule needs
nothing of the picture but the fit". When the box has another aspect than the file, `Cover` crops around
the focal point, `Contain` letterboxes and holds the picture at the focal point's fraction of the free
room, `Stretch` distorts, and the zoom scales around the focal point inside the box. When the box derives
from the file's own aspect the three fits draw the same picture.

A fixed size below zero or not finite, and an `aspectRatio` below zero or not finite, throw
`ArgumentOutOfRangeException` where they are written, as the focal point and the zoom do.

### 2. The size travels with the name: `ImageSource`

```csharp
public sealed record ImageSource
{
    public ImageSource(string location, float width = 0, float height = 0);
    public string Location { get; }
    public float Width { get; }      // the size the file states for its picture, as it is displayed; 0 = not known
    public float Height { get; }
    public float Aspect { get; }     // width over height, or 0
    [ConversionPassesThrough] public static implicit operator ImageSource?(string? location);
}
```

A class, not a struct, and measured: a null `string` handed to an `ImageSource?` parameter is null with
the class's nullable conversion, and "a source at a null location" with a struct's. A `float` size, because
an SVG's is one (348.82 by 432). A size is both numbers or neither, and a negative or non-finite one is
refused where it is written. The conversion passes through to the twin, as `SizeValue`'s from a number
does, so a source crosses as the string it is.

Why a value and not a table the constructor looks a string up in. `new Image("/images/x.webp",
SizeValue.Fill)` must know its aspect in three places: the server's render, which is C# the app's compiler
built; the browser's module, which eqc wrote; and Photon. A table keyed by the address would be process
state the constructor reads (two apps in one test process, one address, two files), a second copy the
runtime must be handed before the first image is built, and a third for Photon. A value needs none of it:
it is a field of the app's own class, compiled and transpiled as any other, and it is what Next.js, Astro
and this SDK's own `Vectors` chose.

### 3. The build reads the file: the `Images` catalog

- **Who reads.** eqicon, in a new `images` command, started by `eQuantic.UI.Sdk`'s targets beside
  `EqVectors`. Not eqc: it reads C#, and the server's render is not its output. Not a Roslyn generator: a
  generator reads `AdditionalText`, which is text, and runs in the editor on every keystroke. Not an MSBuild
  inline task: the header reader needs tests of its own.
- **Which files.** Every `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.avif` and `.svg` under the app's web
  root, `wwwroot`, outside `_equantic/`. It is the folder the server answers from, where every measured
  app keeps its pictures (`/images`, `/brand`, `/assets`, `/desk`), and a member's location is the address
  the file is served at, which is what `Image.Source` holds today. A member is
  `public static readonly ImageSource CaregiverAtHome = new("/images/caregiver-at-home.webp", 1080, 1447);`,
  named from its path by the rule `Vectors` uses, extracted so that the two catalogs share it, with one addition
  for both: a first folder that says the catalog's own name (`images/`, `vectors/`, in any case) is left out, since
  `Images.ImagesCaregiverAtHome` says it twice. Two files
  that would take one name (`logo.svg`, `logo.png`) give the second no member, and so does a name the class keeps
  (its own, or one every class inherits), said in the build.
- **Which headers, in plain C#, no decoder.** PNG: `IHDR`, turned by an `eXIf` chunk before the data. GIF: the logical screen. JPEG: the first frame
  header (`SOFn`), turned by the EXIF orientation of its `APP1` when that is 5 to 8. WebP: the `VP8`,
  `VP8L` or `VP8X` chunk. AVIF: the `ispe` of the primary item (`pitm`, `ipma`), turned by `irot`. SVG: the
  root's `width` and `height` when both are absolute lengths; with one of them and a `viewBox`, the other from its
  aspect; else its `viewBox`. The size is the one a
  browser DISPLAYS, and the suite holds each fixture's answer to `naturalWidth` and `naturalHeight` in
  Chromium and Firefox. A header is read to 16 MB at most, the optimizer's own bound
  (`SourceImage.MaxHeaderBytes`).
- **No image library, and why.** SkiaSharp serves the optional `eQuantic.UI.Images` at run time, with its
  natives for three systems. eqicon ships inside both SDKs and runs in every build, on every machine an app
  is built on: a native codec there would be a library every app installs to read a few dozen bytes per
  file. The engine already writes its own PNG (`PngCodec`).
- **A file whose size cannot be read gets no member**, as an SVG the subset cannot carry gets none in
  `Vectors` ("a member that draws nothing would be a compile-time promise the screen does not keep"): the
  build warns, EQ4016, naming the file and why (not a format read, a header past the bound, an AVIF with a
  clean aperture, an SVG with neither a size nor a `viewBox`), and a screen that names it fails to compile.
  It is a warning because a web root may hold any file an app never draws with `Image`.
- **Incremental.** `_EqImageInputs` records the set of files, the namespace and the SDK's version, and
  `EqImages` runs when a file, the record or eqicon is newer than `Images.g.cs`: the mechanism of
  `_EqVectorInputs`. It hooks where `EqVectors` does (before the compile and before eqc), so the editor
  sees a member as it sees a drawing's. The catalog goes when the last picture does.
- **What reaches each target.** `Images.g.cs` is written under the generated folder, compiled into the app
  and read by eqc as any generated source. The server's render reads the static field. The browser imports
  the catalog's module, the whole class, on a page that names a member, as it imports `Vectors`: eqc splits
  a static class into a module per member only when it holds no field (`StaticFunctions`), and a catalog's
  members are read-only fields. A member is an address and two numbers, some 60 bytes before compression.
  Photon reads the same field when the code is shared.
- **A referenced project's, a package's.** The size travels in the value, so nothing is read at the app's
  build for either. A library built with `eQuantic.UI.Sdk` has its own catalog, which the question its app
  asks of its sources names (`EqProjectSources`); a plain class library, as
  `samples/SharedLibrary`'s, declares `new ImageSource(location, width, height)` where it names the picture,
  as it writes its own tokens; a package that ships pictures compiles its catalog in.
- **A source known only when the code runs** (a row's photo, an upload, a remote address) states its size
  with the source, `new ImageSource(photo.Url, photo.Width, photo.Height)`, or its frame's aspect,
  `aspectRatio:`, or both axes. Otherwise it is refused where it is built (decision 4).
- **Photon and `Assets/`.** A Photon app has no web root, and the native SDK writes no `Images` in this
  change: it states its sizes in C#. See Open 1.

### 4. The refusals

An image NEEDS an aspect when an axis is left out, and a SIZE when both are.

- **Where it is built**, in the constructor and in the twin's, with the same words (`utils/guards.ts`):
  `ArgumentException`, parameter `aspectRatio`, when an axis is left out and neither `aspectRatio` nor the
  source states an aspect; parameter `width`, when both axes are left out and the source states no size.
  The message names the source's location and says what to write: an `aspectRatio`, the other axis, or a
  source that states its size (a member of `Images`, or `new ImageSource(location, width, height)`).
- **When the app builds, EQ3109**, an error from the analyzer both SDKs carry, where a call to `Image`'s
  constructor or to a factory that mirrors it hands `source` a `string` constant, leaves `width` or
  `height` out (or writes `SizeValue.Hug`), and leaves `aspectRatio` out or writes a constant 0. A string
  constant carries no size, so the call can only throw. A source of type `ImageSource`, a variable, and a
  call that gives both axes are not reported, and the constructor's own check holds them. EQ3109 is the
  next free id of the analyzers' family (EQ3101 to EQ3108, `docs/DIAGNOSTICS.md`).
- **A file with no size**: no member, EQ4016 (decision 3), so the use is a compile error.

### 5. The dark source, and every caller

- **One box for both artworks.** The mode is the target's to resolve and never the layout's: the box is
  the declared aspect's, or the light source's. The dark artwork is fitted into it by the same `Fit`. Where
  the box derives from the sources' own aspects and both state one, they must agree within one part in a
  hundred, or the constructor throws `ArgumentException`, parameter `darkSource`, naming both sizes: a pair
  exported from two artboards would otherwise be cropped (`Cover` is the default) in one mode only, the
  mode nobody was looking at. A declared `aspectRatio`, or both axes, says the box is the author's, and
  nothing is compared.
- **`Avatar`**: `imageSource` takes an `ImageSource?`, and it builds the image with both sides given, so it
  needs no aspect.
- **`Card`, `EmptyState`** take any node: a card's media is `Image(source, SizeValue.Fill, aspectRatio: 16f / 9)`
  in its content, clipped by the card.
- **`Markdown`** keeps drawing `![alt](src)` as a link. Its source is known when the code runs and states
  no size, which is exactly the image this change refuses. An `imageBuilder` that hands the app the source
  and the alt text is the door, proposed under Open 5.
- **`ImagePattern`** keeps its `string` source: a tile is sized in dp by its author, and the plan's slice 3
  turns a pattern into a brush. An app hands it `Images.Paper.Location`.
- **`eQuantic.UI.Images`** is untouched. The node writes no `srcset` and no `sizes`: both need the
  optimizer's address and its widths, which the vocabulary does not know. See Open 3.
- **An email** sizes an image by pixel attributes, since Word's engine reads those, and a percentage there
  is "based on the physical file's width, not on the parent element's width" (caniemail, `html-width`,
  Outlook on Windows), and `aspect-ratio` is drawn by about 41% of clients (caniemail, last tested
  2023-12-19; <https://www.caniemail.com/features/html-width/>,
  <https://www.caniemail.com/features/css-aspect-ratio/>). So a fixed width with the height left out derives
  the height in px (`Image(Logo, width: 132)`, the line of the wiki's email page that #684 found not to
  compile, compiles, and draws once `Logo` states its size), and a
  `SizeValue.Fill` or `WindowMinus` is refused by the email realizer with `NotSupportedException`, naming
  the source, as it refuses a relative address. This is the target's own limit, and the plan's table
  already says "a width in pixels".

### 6. The web: what is written, and why nothing moves

One function decides the box's declarations, shared by the `<img>` and by the frame of a zoomed picture.
`W` and `H` are the two sizes as `Size()` writes them (`px`, `100%`, `calc(100vw - …)`).

| The box | Declarations |
|---|---|
| both given | `width: W; height: H`. When one of them is not a number: `aspect-ratio` too if an aspect is known, and `contain: size` if none is |
| one given as a number, the other left out | both in px, the second computed (`HeightAt`, `WidthAt`), as `Drawing` writes a dp width |
| one given as a fill or the window, the other left out | the given one, `fit-content` on the other, and `aspect-ratio` |
| the height a FILL, the width left out | the row above, and `contain: size` with `contain-intrinsic-size` at the source's size where it states one (its width, and that over the aspect) |
| both left out | both in px, from the source's size |

Beside them, on every image: `display: block`; `min-width: 0` or `min-height: 0` on an axis that fills, as
a filling box writes it; and `flex-shrink: 0` for the LINE's axis alone: in a row when the width is stated (a
number, given or computed, or the window less an inset) or is derived by the ratio (`fit-content`), in a column when
the height is. A number
across the line says nothing of what the line may take, so `Image(source, SizeValue.Fill, 200)` beside a
fixed 200 in a row of 600 is 400 wide, and `Image(source, 200, SizeValue.Fill)` gives room back down a
column. With no line known it is as a box writes it, either number (`Rigid`). A box of the same sizes reads
either side on the web and its width alone on Photon: #3006, which this change does not take over.
`aspect-ratio` is the ratio as a number, the way `BoxStyle.AspectRatio` writes it on both producers, and
never `auto`. No `width` or `height` attribute is written. Each line is a measurement (section "Measured"):

- `aspect-ratio: 4 / 5` holds 600 by 750 before and after a 4:3 file arrives. `auto 4 / 5`, and the
  attributes `width="4" height="5"`, hold 750 and then jump to 450: the attributes map to `auto w / h`,
  which yields to the file. So a declared aspect is a bare ratio, and the attributes could only ever carry
  the file's own size, which the ratio already states.
- An inline `<img>` adds the line's descent to its box (754 for 750, and 104 for today's 100 by 100):
  `display: block`, as a `Drawing` already is.
- In a row, a filling `<img>` beside a fixed sibling is 400 by 500 until its file arrives and 600 by 750
  after, in Chromium; `min-width: 0` holds 400 by 500 in both engines.
- A row that stretches its children stretches an `<img>` whose height is `auto` to the line (400 by 900),
  and a stretching column, the default, stretches a height-only logo across the column (600 by 300 for 240
  by 300). `fit-content` on the derived axis holds 400 by 500 and 240 by 300 in both engines, and the
  line's own alignment still places the picture. This is what makes the derived axis the aspect's on the
  web as on Photon, without the image knowing its parent.
- Both axes at `100%` in a parent of no decided height: with an aspect the image is 600 by 750 throughout;
  with none it is 0 and then 450. `contain: size` holds it at 0 by 0 extent, and a bounded parent still
  fills (600 by 400, the picture drawn).
- A 200 by 100 `<img>` in an overflowing row is 100 wide, then 133 when its file arrives: `flex-shrink: 0`.
- A width of the window less 300 in a 1000 window, beside 200 in a row of 600, ratio 4/3: 400 by 300 before the file
  and 700 by 525 after in Chromium 145 (600 by 450 before in Firefox 146); a height of the window less 100 down a
  column does the same. With `flex-shrink: 0` it is 700 by 525 throughout, which is Photon's.
- A zoomed filling picture's frame is no replaced element and has no minimum of its own: in a column 400 tall
  beside a 100 sibling it was squeezed to 600 by 300 where Photon keeps 600 by 750, and `flex-shrink: 0` on
  the derived axis holds 600 by 750.

A zoomed picture keeps its frame: the frame, now a block, takes the box's declarations (its `flex-shrink`
among them) and the radius, and
the picture inside is the box's px when both are numbers, as today, and `width: 100%; height: 100%`
otherwise (measured: the frame holds 600 by 750, the picture 900 by 1125 scaled inside it). A dark pair
keeps one style for both artworks. `Fills` answers an image's fill on each axis, so a wrapper around a
filling image stretches. An image whose box is two numbers and that sets nothing new writes what it wrote
before plus `display: block` and `flex-shrink: 0`.

### 7. Photon: the measure, and which raster

`MeasureVisitor.Visit(Image)` resolves each given axis as a canvas and a drawing do (`ResolveSelf`: a
number, the room on a determinate axis, the window less an inset), then derives: an axis left out, or a
fill with nothing to fill, from the other and `Aspect`; both left out, from the source's size; with no
aspect, a fill with nothing to fill is 0. `DeclaredSizeKind` answers `Fill` on an axis that fills and
`Fixed` on every other, so a stretching line never stretches the axis the aspect decides, as it never
stretched a drawing's height. On an overflowing line an image gives room back only where it FILLS the line's
axis, whatever its other side says, down a column too. `MinContentWidth` is the width when it is a number, 0 when it fills, and the
derived width otherwise. `EmitImage` is unchanged: it fits the decoded picture into the node's bounds.

Which raster: the one the shell's loader decodes for the source, whole, once per source
(`MotionScope.Decoded`), whatever the box. Layout never asks for it. A decode at the box's size is
Flutter's `ResizeImage`, a saving of memory the app there writes by hand; here the realizer knows the laid
out size and could ask the loader for it, which is Open 4.

### 8. The surface that moves

`eQuantic.UI.Primitives`: the constructor (removed and added), `Image.Width.get -> SizeValue`,
`Image.Height.get -> SizeValue`, `Image.Source.get -> ImageSource!`, `Image.DarkSource.get -> ImageSource?`
(each removed in its old type), `Image.AspectRatio`, `Image.Aspect`, `Image.HeightAt(float)`,
`Image.WidthAt(float)`, and `ImageSource` whole. `eQuantic.UI.Components`: `UI.Image`'s signature, and
`Avatar`'s constructor and `ImageSource` property. The developer surface gains `EqImagesNamespace`, which an
app writes where its own `Images` collides; where the class is written is the SDK's own. `SizeKind` gains no member, so `EnumValueAbiTests` is untouched.

**Migration: none.** `Image("/a.png", 320, 200, ImageFit.Contain, "label")` compiles and draws the same
box. An app that READS `image.Width` as a `float` reads `image.Width.Value`, and one that reads
`image.Source` as a `string` reads `image.Source.Location`: the two lines the Upgrading page carries,
beside the two changes of drawing (an image is a block; a fixed image is rigid).

### 9. The tests that hold each rule, both ways

Each fails without the change and with the most plausible wrong one (`docs/PROVING.md`).

| Rule | Held by | The wrong version it must fail |
|---|---|---|
| The box table | a theory over the four rows on the constructor's helpers, and the conformance suite executing the same cases on the twin | deriving the height by multiplying |
| The refusals, word for word on both sides | `VocabularyRefusalConformanceTests` | a twin that throws another exception, or none |
| EQ3109 | the analyzers' suite: reported for a constant string with an axis left out; silent for a catalog member, a variable, both axes, a declared ratio | reporting whenever `aspectRatio` is left out |
| The web's declarations, the server and the twin alike | `ImageRealizerTests` and the component parity fixture | `aspect-ratio: auto …`; a missing `min-width: 0` |
| Nothing moves when the file arrives | an e2e page of the dashboard sample in Chromium and Firefox: each case of section "Measured" is laid out with the picture's response held, measured, released, measured again | `height: auto` on the derived axis; no `display: block` |
| Photon's measure | `ImageRenderTests`: the four rows, a fill in a column, in a row beside a fixed sibling, in a scroller, a stretching line | measuring the fill as hug |
| The two targets agree | the same tree's boxes on the web (the e2e's rectangles) and on Photon (the layout's), compared case by case | either realizer stretching the derived axis |
| The headers | fixtures per format, among them a JPEG with orientation 6, an animated WebP, an AVIF with `irot`, an SVG with a `viewBox` alone; each answer compared with the browser's `naturalWidth` and `naturalHeight` | reading a JPEG's size without its orientation |
| The catalog | the SDK's build tests: written, incremental (an unchanged set starts no tool), removed with its last file, EQ4016 for an unreadable file | a catalog that keeps a deleted file's member |
| The style probe | `StyleCoverageTests` enumerates the style members of `Image`: `Width`, `Height` and `AspectRatio` at a sample differ from the default on every realizer | a realizer that ignores `AspectRatio` |

## Measured

A page per case, with the picture's response held, measured, then released and measured again: Playwright
1.58.1, Chromium 145.0.7632.6 and Firefox 146.0.1, 2026-12-26. The picture is a 1200 by 900 PNG, the
container 600 wide. "→" is before and after the file arrives. Both engines agree except where said.

| Case | The image |
|---|---|
| block, `width: 100%; aspect-ratio: 4/5` | 600×750 → 600×750 |
| the same with `aspect-ratio: auto 4/5` | 600×750 → 600×450 |
| `width: 100%; height: auto`, attributes `width="4" height="5"` | 600×750 → 600×450 |
| the same, attributes of the file | 600×450 → 600×450 |
| `width: 100%` alone | 600×0 → 600×450 |
| an inline `<img>` at 4/5; today's inline 100×100 | the box is 754 (Chromium), 755.6 (Firefox); 104, 105.6 |
| both `100%` in a 600×400 box | 600×400 → 600×400 |
| both `100%` and 4/5 in a box of no height | 600×750 → 600×750 |
| both `100%`, no aspect, box of no height | 600×0 → 600×450; with `contain: size` 600×0 → 600×0 |
| `max-height: 300` on the image | 600×300 (the width stays) |
| a box of `max-height: 300` around it | the image 600×750, the box 300 |
| column, 4/5 | 600×750; in a column 300 tall it stays 750, and with `min-height: 0` it is squeezed to 300 |
| row beside a rigid 200, `width: 100%` and 4/5 | Chromium 400×500 → 600×750; Firefox 400×500 → 400×500 |
| the same with `min-width: 0`; as a `flex: 1 1 0` item | 400×500 → 400×500 |
| stretching row beside a 900 tall sibling | 400×900; with `height: fit-content` 400×500 |
| stretching column, `height: 300` and 4/5, no width | 600×300; with `width: fit-content` 240×300 |
| stretching column 400 tall, `height: 100%; width: fit-content` | 320×400 |
| grid of two `minmax(0, 1fr)`; beside a taller cell | 300×375; not stretched |
| vertical scroller 300 tall | 600×750, scrolled |
| horizontal scroller, `height: 200` and 4/5 | 160×200 |
| the zoom's frame, `width: 100%` and 4/5, picture `100%` twice, `scale(1.5)` | frame 600×750, picture 900×1125 |
| a 200×100 image in an overflowing row | 100×100 → 133.33×100 |
| `aspect-ratio: 1.3333334` and `1200 / 900` at 601 wide | both 601×450.75 |
| the declarations of decision 6 together (`width: 100%; height: fit-content; aspect-ratio: 4/5; min-width: 0; display: block`) | column 600×750, and 600×750 in a column 300 tall; row beside a rigid 200, 400×500; grid cell beside a taller one, 300×375; the dark pair in a column, 600×750 |
| `height: 100%; width: fit-content; min-height: 0` and 4/5 in a row 400 tall | 320×400 |
| `width: calc(100vw - 200px); height: fit-content` and 4/5, window 1000 wide | 800×1000 |
| `width: 100%; height: 100%`, 4/5, `min-width: 0; min-height: 0` in a column of content height, with and without the `min-height`, and in a column inside it | 600×750 → 600×750; beside a 50 px sibling the column is 800 |
| `contain: size`, no aspect, both `100%`: a column of content height; a column 400 tall | 600×0 → 600×0; 600×400 → 600×400 |
| the same with 4/5, both `100%`, in a column 400 tall | 600×400 → 600×400 |
| `height: 100%; width: fit-content; min-height: 0` and 4/5 in a column of content height | 0×0 → 1200×1500 |
| the same with `contain: size; contain-intrinsic-size: 1200px 1500px`; in a column 400 tall | 1200×1500 → 1200×1500; 320×400 |
| a 1200 by 900 picture with a marked centre and corners in 600×400, `object-fit: cover` and `contain`, with and without `contain: size` | the same screenshot, byte for byte, in each engine |
| a 40 by 20 JPEG with EXIF orientation 6, its natural size | 20×40 |

In .NET (SDK 11.0.100, a file-based program, 2026-12-26): `Images.Hero` binds to the app's class beside
`using eQuantic.UI.Images;` and inside `namespace eQuantic.Web.Sections`; a null `string` handed to an
`ImageSource?` parameter is null for a class with a nullable conversion and a source at a null location
for a struct; `1200f / 900` is 1.3333334, `601 / (1200f / 900)` is 450.75, `600 / (4f / 5)` is 750.

In the tree and the consumers, by the commands the Context names.

**The loaders and the sampling**, read and then driven (2026-12-26, a probe over `CoreGraphicsImageLoader` and
`ReferenceBackend`): the loader answers the orientation 6 JPEG as 40×20, its pixels unturned, where both
browsers draw it 20×40; `WicImageLoader` reads the first frame with no transform either (read, not driven). A
2×1 texture drawn 8 wide comes out as two flat halves: Photon samples the nearest pixel, on the reference
backend (driven) and in the Metal and Vulkan shader (read, `textured_rgba_fragment` loads a texel). Both are
bugs of their own under #2451, and neither is fixed here.

**A height that fills with the width left out, in a column that takes its height from its content** (the row
above), moved: nothing bounds the height, so the picture decided it once it arrived. Decision 6 now writes
`contain: size` and `contain-intrinsic-size` there. Measured again over seventeen parents, with the picture held
and released, Chromium 145.0.7632.6 and Firefox 146.0.1 (the 1200 by 900 file, declared 4:5 and its own 4:3):

- Where nothing states the height (a column, a block or a hugging row of content height), the box is the source's
  stated one, 1200×1500 at 4:5, before and after: Photon's rectangle. It was 0×0 and then 1200×1500.
- Where the height is known (a column, row or block 400 tall, with and without a sibling, a scroller, a
  `Flexible`'s slot, a column inside a row 400 tall), the box is what it was without the two declarations, and the
  aspect still decides the width: 320×400.
- In an overflowing row, Chromium squeezes a contained picture to 100×400, since containment takes away its
  automatic minimum. The `flex-shrink: 0` of a derived size along the line holds 320×400, which is Photon's.
- A source with an aspect and no size (`new ImageSource(url)` with `aspectRatio`) writes `contain: size` alone:
  where nothing states the height the box is 0×0 before and after, on both targets, and it never moves; where the
  height is known the aspect gives the width.
- A grid cell stretched by a 900 tall neighbour is read two ways, neither moving: Chromium treats the height as
  unstated (1200×1500), Firefox as the track's (720×900).

**Two cases still move, both a WIDTH that fills where the parent takes its width from its content** (a hugging row
inside a hugging column; a hugging column inside a row): 0 and then the room's width, in both engines, while Photon
gives the source's width. Not settled by this change (see Open 8).

**In WebKit** (2026-12-26, on a Linux runner: Playwright 1.58.1, WebKit 26.0, beside Chromium 145.0.7632.6 and
Firefox 146.0.1; the same 1200 by 900 picture held and released):

| Case | WebKit 26.0 |
|---|---|
| stretching row beside a 900 tall sibling, `width: 100%` and 4/5; with `height: fit-content` | 400×900; 400×499.98 |
| stretching column, `height: 300` and 4/5; with `width: fit-content` | 600×300; 240×300 |
| both `100%`, 4/5, `min-width: 0; min-height: 0` in a column of content height: alone, without the `min-height`, with a sibling after, in a hugging column inside a column | 600×750 → 600×750, the column with the sibling 800 |
| the same in a column 400 tall | 600×400 → 600×400 |
| both `100%`, no aspect, `contain: size`: a column of content height; a column 400 tall | 600×0 → 600×0; 600×400 → 600×400 |
| `height: 100%; width: fit-content; min-height: 0` and 4/5 in a column of content height | 0×0 → 720×900 |
| the same with `contain: size; contain-intrinsic-size: 1200px 1500px`; in a column 400 tall | 1200×1500 → 1200×1500; 320×400 |
| `height: 100%; width: fit-content; min-height: 0` and 4/5 in a column 400 tall | 320×400 |
| the marked picture in 600×400, `object-fit: cover` and `contain`, with and without `contain: size` | the same screenshot, byte for byte |

So `fit-content` on the derived axis and `contain: size` behave in WebKit as in the two others, and no fallback is
needed. The one difference is the case `contain: size` is written for: left to the picture, a filling height takes
1200×1500 in Chromium and Firefox once the file arrives and 720×900 in WebKit, and with the two declarations it
holds in all three. The other rows of the tables above (the grid, the scrollers, the overflowing rows, the zoom's
frame) were measured in Chromium and Firefox alone, the two projects `tests/e2e` runs.

**Not measured:** `WicImageLoader`, driven; an email client.

## Risks / Trade-offs

- **`fit-content` and `contain: size` on a replaced element might differ in WebKit** → measured (task 1.1, above):
  they behave as in Chromium and Firefox, so the parent-aware fallback (the line's lowering writing
  `align-self: flex-start` on an item whose cross size its aspect decides) is not written.
- **Every image's markup gains two classes**, so the parity fixture and the pins regenerate → the diff is
  read: two declarations per image and nothing else.
- **A page that relied on the 4 px under an image moves by 4 px** → it becomes what Photon draws; the
  Upgrading page says so.
- **The header reader is ours to keep right** → six formats, each a few dozen lines, each fixture held to
  the browser's own answer; a format it cannot read fails loudly (no member), never quietly.
- **A folder named as its catalog is left out of a member's name** → `images/logo.png` and `logo.png` would both be
  `Images.Logo`: the second gets no member, and the build names both files. A drawing under `Assets/vectors/`
  changes its name with this, which the Upgrading page says.
- **The served runtime grows** by `ImageSource`'s twin and the image's box function → its delta is written
  with what it bought.
- **The catalog crosses whole** to a page that names one member → 60 bytes a picture, cached with the
  page's modules; an app with thousands of pictures under its web root pays for the list there. A module
  per member is eqc's to gain for `Vectors` and `Images` alike (a static class whose fields are read-only
  and built from constants), and is proposed with the other follow-ups (task 9.6).

## Migration Plan

One pull request. Nothing to deploy and nothing to roll back beyond reverting it: no data, no setting an
app must write. The wiki's Image page gains its section under the next release's mark in the five
languages, and Upgrading the two reading lines and the two drawing changes.

## Open Questions

Each is the owner's, with a recommendation.

1. **Where the catalog reads.** This change reads the web root, because it is the only folder of pictures
   a target serves today. `Assets/` is the SDK's own folder for what the build reads (`Vectors`, `Fonts`,
   the app icon) and the one a web head and a Photon head can share, and nothing serves or bundles a raster
   there. **Recommended:** ship the web root now, and file "A picture under Assets is a member of `Images`
   on both SDKs, served by the web and bundled by Photon" (a User Story under #2451, 8 points by the size
   of #1055's fonts), whose members join the same class by the same rule.
2. **The names.** `Images` for the class (beside `Vectors` and `Fonts`; measured not to collide with the
   optimizer's namespace in an app), `ImageSource` (MAUI's word, and `Avatar`'s parameter already),
   `Location`, `aspectRatio`. **Recommended:** as written.
3. **`srcset` and `sizes`.** A filling image downloads its one file at any width. Wiring the optimizer
   needs a service the web realizer asks for an address per width, and a `sizes` the layout cannot state in
   general. **Recommended:** a User Story of its own under #2451 ("An image asks for the width it is drawn
   at"), after Open 1 settles where a picture lives.
4. **A decode at the box's size on Photon** (Flutter's `ResizeImage`, done for the app). **Recommended:** a
   Task under #2451, with the orientation and the sampling filter the section "Not measured" names, each
   driven first.
5. **Markdown's images.** **Recommended:** `imageBuilder` on `Markdown`, a `Func<string, string, VisualNode>`
   of the source and the alt text, under #2452's rule that what a component repeats has a builder.
6. **The pair's tolerance**, one part in a hundred, and whether a pair that disagrees is refused at all.
   **Recommended:** refused: the alternative is a crop that appears in one mode.
7. **The points.** The plan said 5. The header reader for six formats, the catalog's targets and the
   analyzer were not in that estimate. **Recommended:** 8, in one pull request; or 5 and 5, with task
   groups 7 and 8 as a sub-issue of #682, since they depend only on group 2.
8. **A width that fills where nothing states a width** still moves when the file arrives (measured above): the
   parent sizes from its content and the content is the picture. The same two declarations would hold it
   (`contain: size` with the source's size), at the cost of the zoom and of every filling photograph writing them,
   and `width: 100%` under containment in a hugging parent has not been measured. **Recommended:** a Task under
   #2451 that measures it, beside the same case of `Drawing`.
