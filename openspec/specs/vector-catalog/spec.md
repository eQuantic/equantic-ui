# vector-catalog Specification

## Purpose
How an app's SVG artwork becomes the typed `Vectors` catalog its screens draw from, written at build time by
either SDK from the same assets folder, so nothing reads a file at runtime on any target.

## Requirements

### Requirement: An app's SVG artwork is its vector catalog on every target

The build of an app SHALL write every `.svg` under its assets folder (`EqAssetsDir`, `Assets` by default) into one C# class, `Vectors`, with a member of drawing data per file, whichever SDK the app is built with (`eQuantic.UI.Sdk` or `eQuantic.UI.Sdk.Native`). The catalog SHALL be written by the same eqicon command with the same arguments on both, to the file one property names (`EqVectorsFile`, in the compiler's generated folder, and in one of the SDK's own on Android) under the same namespace (`EqVectorsNamespace`, by default the app's root namespace as an identifier), and SHALL be compiled into the app, so a screen that names `Vectors.<Name>` compiles on both targets without a line of the developer's. A member SHALL be named after its file's path under the assets folder, the folders included, except a first folder that says the catalog's own name, whatever its case, which SHALL be left out; a file whose member would be named `Vectors`, or after a member every class inherits, SHALL get no member of its own, and the build SHALL say so. It SHALL be written again when the app takes another version of the SDK, and removed by `dotnet clean`.

#### Scenario: A web app gets its catalog

- **WHEN** an app built with `eQuantic.UI.Sdk` has `Assets/Brand/mark.svg`, a 120 × 40 viewBox with one solid shape
- **THEN** its build writes `Vectors.g.cs` under `obj/<configuration>/<framework>/generated/eQuantic.UI.Vectors`, with `public static readonly VectorDrawing BrandMark` drawn from that viewBox and paint, and compiles it

#### Scenario: A Photon app gets the same catalog

- **WHEN** an app built with `eQuantic.UI.Sdk.Native` has the same `Assets/Brand/mark.svg`
- **THEN** its build writes the same `Vectors.g.cs`, with the same `BrandMark`, and compiles it

#### Scenario: The last SVG gone takes the catalog with it

- **WHEN** an app's build wrote `Vectors.g.cs` from `Assets/Brand/mark.svg`, and the file is then deleted while the `Assets` folder stays
- **THEN** the next build removes `Vectors.g.cs` and compiles no catalog, on either SDK, so a screen that still names `Vectors.BrandMark` fails to compile

#### Scenario: The app takes another version of the SDK

- **WHEN** `Vectors.g.cs` was written with one version of the SDK, after the day the next one was packed, and the app takes the next one
- **THEN** its build writes the catalog again, though no artwork changed

#### Scenario: The two SDKs cannot drift

- **WHEN** the web SDK's `_EqVectorInputs` or `EqVectors` target, or the definitions of `EqVectorsFile` and `EqVectorsNamespace`, differ from the native SDK's in anything but a comment or the moment the catalog is written
- **THEN** the suite fails, naming the target and showing both

#### Scenario: A Photon screen draws the catalog's drawing

- **WHEN** the desktop sample's desk repeats `Vectors.DeskTile`, drawn from a 240 × 160 viewBox, 330 dp wide
- **THEN** Photon paints a tiled texture whose period is 330 × 220 dp, and `Vectors.DeskTile` is the drawing `SvgDocument.Parse` reads from the sample's `Assets/desk-tile.svg`

#### Scenario: A folder named as the catalog is not said twice

- **WHEN** an app has `Assets/vectors/logo.svg`
- **THEN** the catalog's member is `Vectors.Logo`, not `Vectors.VectorsLogo`

### Requirement: An SVG that is in the catalog is not packed again on Android

The build of an Android app SHALL leave every `.svg` under its assets folder out of the package's assets, which .NET for Android fills from `Assets/` by default: nothing at runtime reads the file, since the catalog carries its drawing.

#### Scenario: The SVG leaves the package's assets, a file beside it stays

- **WHEN** an Android app built with `eQuantic.UI.Sdk.Native` has `Assets/Brand/mark.svg` and `Assets/Brand/notes.txt`
- **THEN** its `AndroidAsset` items hold `notes.txt` and no `.svg`

### Requirement: The catalog writes only the names it can hold whole

A file whose path under the assets folder holds a control character (U+0085 among them), U+2028, U+2029, or a
backslash that is not the system's own path separator SHALL get no member of `Vectors`. The build SHALL say so on
one line of its error output, the name written with each such character as its code, and the class SHALL carry the
other drawings and nothing else.

#### Scenario: A file name with a line separator

- **WHEN** an app's assets folder holds `good.svg` and a second drawing whose name holds U+2028
- **THEN** `Vectors` declares `Good` alone, and the build writes one line naming the second file with `\u2028` in it

#### Scenario: A backslash in a name on a system whose separator is `/`

- **WHEN** an app built on macOS or Linux has a drawing whose file name holds a backslash
- **THEN** it gets no member, and the build says so
