# app-icon Specification

## Purpose
The app's icon: one `IAppIcon`, written like any file of the app and told where it is drawn, rasterized by the build into every size each platform installs, the tab's `favicon.ico` included, and served by the web at the root.

## Requirements

### Requirement: An app states its icon once, written like any file of the app

An app's icon SHALL be an `IAppIcon` in `Assets/AppIcon.cs`, or a designer's `Assets/AppIcon.png`.
`IAppIcon.Build` SHALL take the use it is drawn for, `AppIconUse.Launcher` or `AppIconUse.Small`. The
icon SHALL compile with the `Using` items the app compiles with, each SDK handing them to the icon tool,
less the ones the vocabulary cannot resolve, and with the app's vector catalog where the SDK writes
one, so an icon may draw the app's own SVG artwork. Each SDK SHALL hand the catalog to every icon it
draws, the web's and every device head's, and SHALL write the catalog before the icon is drawn.

#### Scenario: An icon drawing the app's artwork

- **WHEN** an app's `AppIcon.cs` writes `Drawing(Vectors.Launcher, SizeValue.Fill)` with the factory the app's global using brings
- **THEN** the build compiles it and draws the artwork, where it failed with CS1955 and CS0103

#### Scenario: A web host's usings

- **WHEN** the app's usings name ASP.NET namespaces the icon is not compiled against
- **THEN** those usings are dropped and the icon compiles

#### Scenario: A device head's icon drawing the app's artwork

- **WHEN** a Photon app's `AppIcon.cs` draws `Vectors.Launcher`, the catalog of its SVGs
- **THEN** the Android launcher, the iOS asset catalog, the Windows executable's icon, the macOS bundle's icon and the icon drawn with no target framework are all drawn from that artwork, where every one of them failed to compile

### Requirement: An icon's vectors are drawn on every machine alike

The build of an app icon SHALL draw every vector of its tree (`Drawing`, `Icon`) with a rasterizer in
plain C#, on any operating system, filling by the nonzero rule and stroking with round caps and joins,
so that an icon built in a Linux container is the one drawn on a laptop.

#### Scenario: An icon built where no platform rasterizer exists

- **WHEN** an icon drawing an SVG is built on a machine with no platform icon rasterizer
- **THEN** the artwork is drawn, where it was the engine's placeholder box

### Requirement: The web serves the tab's icon at the root

The web set SHALL hold `favicon.ico` with 16, 32 and 48 from the icon's small cut, its transparency
kept, or from the icon when the app draws one artwork. Every page SHALL link `/favicon.ico` whenever the root answers one, with the
built file's sizes when the built file answers it, and the server SHALL answer `/favicon.ico` from the app's own `favicon.ico` when its web root has one, a referenced
project's static web asset included, from the built file otherwise, and with 404 when there is neither.

#### Scenario: A browser asks for the favicon

- **WHEN** a browser requests `/favicon.ico` from an app that declares an icon
- **THEN** it receives the built `favicon.ico` as `image/x-icon`

#### Scenario: An app with its own file

- **WHEN** the app has `wwwroot/favicon.ico`
- **THEN** `/favicon.ico` answers that file, and every page links it without sizes

#### Scenario: A transparent cut reduced

- **WHEN** the small cut's transparent edge is reduced to 16 pixels
- **THEN** its colour is weighed by its coverage and no dark rim appears

### Requirement: Listing a device or deploying starts no tool of the SDK's

The native SDK SHALL write the Android icon only on a path that collects Android resources, and only
when the icon is out of date, so the Android workload's device listing starts no tool and builds no
project of the SDK's, a deploy after a build starts none either, and both work on a source tree.

#### Scenario: A device listing

- **WHEN** `dotnet run --list-devices` runs for an Android app with an icon
- **THEN** no eqicon is built or started, and on a source tree the listing works with no
  `DOTNET_HOST_PATH`

#### Scenario: A deploy after a build

- **WHEN** `dotnet run --device <id>` deploys an app whose icon has not changed since its build
- **THEN** the icon target is skipped as up to date and no eqicon is started

#### Scenario: A cold build

- **WHEN** an Android app with an icon builds from no generated assets
- **THEN** the icon's six files exist before Android collects its resources, with no XA2001, and the
  package carries them

### Requirement: What an icon is made from is not in Android's package

An Android app's package SHALL NOT hold a C# file the app compiles from its `Assets` folder, nor the file its icon is made
from. Every other file .NET for Android packs from that folder SHALL be packed as before, except those another requirement
leaves out.

#### Scenario: An icon written in C#

- **WHEN** an app whose icon is `Assets/AppIcon.cs`, beside an `Assets/notes.txt`, is published for Android
- **THEN** the package's assets are `notes.txt` alone

#### Scenario: An icon given as a picture

- **WHEN** an app's icon is `Assets/AppIcon.png`, or a picture `EqAppIconSource` names, and `Assets/Brand/photo.png` is
  another picture
- **THEN** the package holds `Brand/photo.png` and not the icon's

#### Scenario: C# an app ships as content

- **WHEN** an app takes `Assets/Samples/**` out of its compilation
- **THEN** the package holds the C# files there

### Requirement: An app's icon fills the shape an Android launcher cuts

An Android app that states an icon SHALL have an adaptive one, made from the same source as every other platform's: a
drawing of 108dp whose middle 72 are the artwork, whole, in each of the five densities. Around them the drawing SHALL go on
in the colour the artwork ends in at the nearest point of its edge, opaque. An app with an adaptive icon of its own at
`Resources/mipmap-anydpi-v26/ic_launcher.xml` SHALL keep it.

#### Scenario: On a launcher that cuts circles

- **WHEN** an app whose `Assets/AppIcon.cs` fills its square is installed on Android 16
- **THEN** the artwork fills the circle, with no ring around it and its middle whole

#### Scenario: A drawing moved under the shape

- **WHEN** a launcher shows more than the middle 72dp
- **THEN** what it shows there is opaque, in the colour the artwork ends in on that side

#### Scenario: Layers of the app's own

- **WHEN** an app that states an icon also has `Resources/mipmap-anydpi-v26/ic_launcher.xml`
- **THEN** it builds, and that file is its icon

### Requirement: An iPhone app has its icon in the build that draws it

An iPhone app that states an icon SHALL be packaged with it in every build, the first one included. The SDK SHALL hand
Apple's packaging the files of the catalog after the tool wrote them, and SHALL name the catalog in the app's manifest as
the disk spells its folder.

#### Scenario: A build from nothing

- **WHEN** an app with `Assets/AppIcon.cs` is built for the iPhone with no `obj` folder
- **THEN** its bundle has `Assets.car`, and its `Info.plist` names `AppIcon` as the primary icon

#### Scenario: A folder made under another spelling

- **WHEN** `obj/equantic` is there before the icon is drawn, on a disk that takes it for `obj/eQuantic`
- **THEN** the manifest names the catalog under `obj/equantic`, and the app has its icon

#### Scenario: What an earlier version left

- **WHEN** `obj` has a catalog newer than the icon and a manifest that names another folder
- **THEN** the next build writes the manifest again, with no clean
