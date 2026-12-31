# image-catalog Specification

## Purpose
How the pictures under an app's web root become the typed `Images` catalog its screens draw from, written at build
time with the size each file states, so a page knows a picture's aspect before a byte of it arrives and a name that is
not there fails the build.

## Requirements

### Requirement: The pictures under an app's web root are its typed catalog

The build of an app built with `eQuantic.UI.Sdk` SHALL write every picture under its web root (`wwwroot`,
outside `_equantic/`: `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.avif` and `.svg`) into one C# class,
`Images`, with an `ImageSource` per file that holds the address the file is served at and the size its
header states. The class SHALL be written by eqicon into the compiler's generated folder, under the
namespace `EqImagesNamespace` names (by default the app's root namespace as an identifier: every other
character `_`, and `_` before a segment that starts with a digit), SHALL put its namespace in scope, and SHALL be compiled into the app and read by eqc
as any generated source, so a screen that names `Images.<Name>` compiles without a line of the developer's
and the member's size reaches the server's render and the browser's module alike. A member SHALL be named from its file's path by the rule
`Vectors` names a drawing, which leaves out a first folder that says the catalog's own name (`images/` here, `vectors/`
there, in any case). Of two files that would take one name the second SHALL get none, and so SHALL a file
whose name would be the class's own or a member every class inherits; the build SHALL warn with EQ4016,
naming the file and what holds the name. A file whose path the catalog cannot write (a control character,
U+2028, U+2029, or a backslash that is not the system's separator) SHALL get no member, with the same
warning, its name written safely. A file the project took out of its content SHALL get no member, and no
warning, since the published app does not have it. No link under the web root SHALL be followed. No image library SHALL be
referenced to read a header.

#### Scenario: A photograph under the web root

- **WHEN** an app has `wwwroot/images/caregiver-at-home.webp`, 1080 by 1447 pixels
- **THEN** its build writes `Images.g.cs` with
  `public static readonly ImageSource CaregiverAtHome = new("/images/caregiver-at-home.webp", 1080f, 1447f);`

#### Scenario: The member reaches the browser

- **WHEN** a page writes `Image(Images.CaregiverAtHome, SizeValue.Fill)`
- **THEN** the server renders an `aspect-ratio` of 1080 over 1447, the page's module reads the same member
  from the catalog's module, and hydration writes the same classes

#### Scenario: Two pictures of one name

- **WHEN** an app has `wwwroot/images/logo.png` and `wwwroot/logo.gif`
- **THEN** `Images.Logo` is the first, and the build warns EQ4016 naming both files

#### Scenario: A project whose name is no identifier

- **WHEN** a project named `my-app` sets no namespace
- **THEN** its catalog is written in `my_app`

#### Scenario: The SDK's own output is not a picture of the app

- **WHEN** the web root holds `_equantic/icons/icon-192.png`
- **THEN** the catalog has no member for it

#### Scenario: A picture the project does not publish

- **WHEN** a project removes `wwwroot/drafts/**` from its `Content`, and the folder holds `next.gif`
- **THEN** the catalog has no member for it

#### Scenario: A project another one references

- **WHEN** an app references a project built with `eQuantic.UI.Sdk` whose component draws `Images.Hero`
- **THEN** that project's catalog is among the sources eqc reads, and the component's module names the picture

#### Scenario: The last picture gone takes the catalog with it

- **WHEN** an app's build wrote `Images.g.cs` from one file, and the file is deleted
- **THEN** the next build removes `Images.g.cs`, so a screen that still names the member fails to compile

### Requirement: A picture's size is read from its header, as it is displayed

eqicon SHALL read a picture's size from its header alone, decoding nothing: a PNG's `IHDR`, its two numbers
swapped when an `eXIf` chunk before the picture's data states an orientation of 5 to 8; a GIF's logical
screen; a JPEG's first frame header, its two numbers swapped when its EXIF orientation is 5 to 8; a WebP's
`VP8`, `VP8L` or `VP8X` chunk; an AVIF's `ispe` for its primary item, swapped when its `irot` turns it a
quarter; an SVG's root `width` and `height` when both are absolute lengths, in CSS pixels; where one of them
is and the root has a `viewBox`, that one and the other from the `viewBox`'s aspect; and the `viewBox`'s size
where neither is. The size SHALL be the one a browser reports for the file. A header SHALL be read to
16 MB at most.

#### Scenario: A photograph taken with the camera held upright

- **WHEN** a JPEG whose frame header states 40 by 20 carries EXIF orientation 6
- **THEN** its member states 20 by 40, which is the `naturalWidth` and `naturalHeight` Chromium and Firefox
  report for it

#### Scenario: Each format against the browser

- **WHEN** a fixture of each format (a PNG, a GIF, a progressive JPEG, a lossy, a lossless and an animated
  WebP, an AVIF and one with a quarter turn, an SVG with a size and one with a `viewBox` alone) is read
- **THEN** each size is the one the two browsers report for the same file

#### Scenario: An SVG with one absolute side

- **WHEN** an SVG's root states `width="240"` and `viewBox="0 0 120 40"`, and no height
- **THEN** its member states 240 by 80

#### Scenario: An SVG with a fractional size

- **WHEN** an SVG's root states `viewBox="0 0 348.82 432"` and no size
- **THEN** its member states 348.82 by 432

### Requirement: A picture that states no size gets no member

A file under the web root that carries a picture's extension and whose size eqicon cannot read (its bytes
are not that format's, its header runs past the bound, an AVIF with a clean aperture, an SVG with neither an
absolute size nor a `viewBox`, a side below 0.0001 or above 4294967296, a file that cannot be opened) SHALL
get no member, and the build SHALL warn with EQ4016, naming the file and the reason. For an SVG that is not
XML the reason SHALL give the line and position, and quote nothing of the file. The build SHALL NOT fail for
it: a web root may hold a file no screen draws.

#### Scenario: Text under a picture's name

- **WHEN** `wwwroot/images/broken.png` holds text
- **THEN** the build warns EQ4016 naming `images/broken.png`, and `Images` has no member for it

#### Scenario: A screen that names it

- **WHEN** a screen writes `Images.Broken`
- **THEN** the compile fails on the missing member, beside the warning that says why

### Requirement: The catalog is written again only when its pictures change

The target that writes the catalog SHALL run when a picture under the web root is added, changed, removed or
replaced, by an older file too, when the namespace or the SDK's version changes, and when the tool does, and SHALL be skipped
otherwise, a design-time build included. What it writes SHALL be removed by `dotnet clean`.

#### Scenario: A build with nothing new

- **WHEN** an app is built twice with no change under its web root
- **THEN** the second build starts no eqicon for the catalog, and `Images.g.cs` is the same file

#### Scenario: A picture replaced by one of another size

- **WHEN** `wwwroot/images/hero.webp` is replaced by a picture of another size
- **THEN** the next build writes the member with the new size
