- **2026-12-22 · A declaration reaches what reads it, and nothing asks for what no API uses**: `UseContacts`,
  `UseNotifications`, `UseMicrophone` and `UsePhotoLibraryAdd` go, and the general form is refused with `EQ3008`,
  since they wrote a permission no contract used and both stores reject that
  ([#779](https://github.com/eQuantic/equantic-ui/issues/779)). A fact stated on `builder.Bundle` reaches an iPhone's
  manifest, over the value Apple's packaging writes by itself, in a partial manifest of its own that is merged last, so
  the schemes an app's own `Info.plist` lists stay. The compiler names the line that states one an iPhone leaves out:
  `CA1416` for a method only a Mac has a use for, `EQ3009` for a key stated by name. A line under .NET's own guard for
  another system, `if (OperatingSystem.IsMacOS())` in an iPhone's build, states nothing there
  ([#878](https://github.com/eQuantic/equantic-ui/issues/878)). Proposed and archived through OpenSpec
  (`openspec/specs/native-manifests`).
