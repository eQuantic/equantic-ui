- **2026-12-09 · A Photon app's icon written in C# draws its SVGs on every head**: a Bug under #1587
  ([#2010](https://github.com/eQuantic/equantic-ui/issues/2010)). The native SDK wrote the `Vectors` catalog for the app's
  screens since #1946 and still handed eqicon the icon's source alone, so an `AppIcon.cs` that draws `Vectors.Launcher`
  built the web icon and failed on every device head, and a native app's icon had to redraw its brand as shapes. The
  native `_EQuanticAppIconInputs` now asks for the catalog first and hands it beside the icon to the Android, iOS,
  Windows and macOS icons and to the one drawn with no target framework. `AppIconVectorsSdkTests` draws each head's icon
  with this build's eqicon and reads the SVG's colour back at its centre. The wiki's Assets page says so in its five
  languages. Proposed and archived through OpenSpec (`openspec/specs/app-icon`).
