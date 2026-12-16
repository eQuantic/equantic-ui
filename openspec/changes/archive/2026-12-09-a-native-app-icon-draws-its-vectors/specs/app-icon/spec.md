## MODIFIED Requirements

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
