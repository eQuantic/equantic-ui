# image-optimization Specification

## Purpose
What the `/_equantic/image` endpoint of `eQuantic.UI.Images` reads, refuses and answers, so an
image under `wwwroot` is served resized, in a format the browser takes, as it is displayed.

## Requirements

### Requirement: The optimizer reads the web's formats and nothing else

The image optimizer SHALL decode a source only when its bytes are a JPEG, PNG, GIF, WebP or BMP, and
SHALL refuse any other format before it decodes a pixel. The `/_equantic/image` endpoint SHALL
refuse a file whose extension is not one of those formats', and SHALL answer 400 for a source whose
bytes the optimizer refuses.

#### Scenario: A TIFF under wwwroot

- **WHEN** `/_equantic/image?url=/images/scan.tiff&w=640` is requested
- **THEN** the answer is 400, and the file is not opened

#### Scenario: Text under an image's name

- **WHEN** `/_equantic/image?url=/images/not-an-image.jpg&w=640` is requested and the file holds text
- **THEN** the answer is 400 naming the formats read, where it was 500

### Requirement: A source past the pixel ceiling is refused from its header

The optimizer SHALL refuse a source whose header declares more than 268,402,689 pixels
(16,383 × 16,383) before it allocates a pixel, and the endpoint SHALL answer 400 for it.

#### Scenario: A PNG header asking for 400 megapixels

- **WHEN** a PNG whose header declares 20,000 × 20,000 pixels is optimized
- **THEN** an `InvalidDataException` names its 20000 × 20000 pixels, and the endpoint answers 400

### Requirement: A source past MaxSourceSize is refused whoever hands it over

The optimizer and the blur placeholder generator SHALL read a source to no more than
`ImageOptimizationOptions.MaxSourceSize` bytes and SHALL refuse one that runs past it, whether the
endpoint opened it or a caller handed its own stream over, and the instances `AddImageOptimization`
registers SHALL read the app's own `MaxSourceSize`.

#### Scenario: A caller's stream past the budget

- **WHEN** a well-formed JPEG of a megabyte is optimized with `MaxSourceSize` at 64 KB
- **THEN** an `InvalidDataException` names `MaxSourceSize`, and the stream is not read to its end

### Requirement: An image is optimized as it is displayed

The optimizer SHALL apply a source's EXIF orientation to its pixels before it resizes them, SHALL
take the requested width as the displayed width, and `GetDimensionsAsync` SHALL answer the displayed
size. The result SHALL hold sRGB pixels and no colour profile.

#### Scenario: A photo taken with the camera held upright

- **WHEN** a 40 × 20 JPEG, red on its left half, with EXIF orientation 6, is optimized to PNG at width 640
- **THEN** the result is 20 × 40, red on its top half

#### Scenario: The size as displayed

- **WHEN** `GetDimensionsAsync` reads a 1920 × 1080 JPEG with EXIF orientation 6
- **THEN** it answers 1080 × 1920

#### Scenario: No profile in the result

- **WHEN** an image is optimized to JPEG or WebP
- **THEN** the result holds no ICC profile

### Requirement: An animated source is served as it is

The optimizer SHALL hand an animated source, one of more than one frame, back as it is, and the
endpoint SHALL serve it with its own content type.

#### Scenario: An animated GIF asked for as WebP

- **WHEN** `/_equantic/image?url=/images/animated.gif&w=640` is requested with `Accept: image/webp`
- **THEN** the answer is the GIF's own bytes, with `Content-Type: image/gif`

### Requirement: Formats takes only what an encoder writes

`ImageOptimizationOptions.Formats` SHALL accept `image/webp`, `image/png` and `image/jpeg`, and its
validation SHALL refuse any other, `image/avif` included, so an app that asks for a format no encoder
writes stops at startup. The endpoint SHALL label a response with the content type of its bytes.

#### Scenario: AVIF listed first

- **WHEN** the optimizer is configured with `Formats = ["image/avif", "image/webp"]`
- **THEN** the app does not start, and the error names `Eq:Images:Formats` and `image/avif`, where every browser that takes AVIF was answered with a JPEG labelled `image/avif`

### Requirement: The optimizer builds without a license key

The image optimizer SHALL depend on no package that needs a license key to build or to run, and an
app on Linux, macOS or Windows SHALL get the natives it needs from the package itself.

#### Scenario: A Release build

- **WHEN** `eQuantic.UI.Images` is packed in Release with no key in the environment
- **THEN** it builds, with no audit warning

### Requirement: The optimizer's cache is keyed by the file and bounded

The optimizer SHALL cache one copy per source file, width, quality and format, the file named by the path
it resolves to under the web root, whatever the url's spelling. A request's quality SHALL be rounded to
the nearest of `Qualities`, and `DefaultQuality` SHALL be one of them, or the app SHALL stop at start. The
cache SHALL keep at most `MaxCacheSize` bytes on disk, removing the oldest copies first.

#### Scenario: Two spellings of one file

- **WHEN** `/images/test.jpg` and `//images/test.jpg` are asked at one width
- **THEN** the cache holds one copy

#### Scenario: Qualities that round alike

- **WHEN** one file is asked at `q` 74, 75 and 76
- **THEN** the cache holds one copy, at quality 75

### Requirement: The optimizer's settings are read from configuration

Every setting of the optimizer SHALL be read from `Eq:Images`, under what `UseImageOptimization(images => …)` says, and
checked as the app starts, with an error that names the key. A list the section names SHALL take the place of the default
one whole. The optimized copies SHALL be cached, unless a setting names the folder, in a folder of the app's own under
the system's temporary folder, which no other user of the machine can open, a relative folder SHALL be under the app's
content root, and the server SHALL log the folder it uses. A copy that cannot be kept SHALL cost the copy alone: the image
is answered, and the log says it once.

#### Scenario: A deployment that serves PNG alone

- **WHEN** configuration holds `"Formats": [ "image/png" ]` under `Eq:Images`
- **THEN** the endpoint answers PNG, where the default WebP, kept in front of it, answered first

#### Scenario: A library and the app register the optimizer

- **WHEN** a library calls `AddImageOptimization(images => images.CacheTtlSeconds = 60)`, configuration names another time, and the app calls `AddImageOptimization()`
- **THEN** the copies are kept for 60 seconds, since the second call reads no configuration over the first one's code

#### Scenario: A published app

- **WHEN** a published app calls `UseImageOptimization()` and names no folder
- **THEN** its copies are cached under the system's temporary folder, and nothing is written beside the app

#### Scenario: Two apps, two users of one machine

- **WHEN** two apps that name no folder run as two users of one Linux machine
- **THEN** each caches in a folder of its own user's, and neither can open the other's

#### Scenario: A folder the app may not write to

- **WHEN** the folder a setting names cannot be written
- **THEN** each image is optimized and answered, and the log says that no copy is kept
