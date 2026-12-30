- **2026-12-29 · An Android app ships what it declared, and not its icon's source**
  ([#3342](https://github.com/eQuantic/equantic-ui/issues/3342),
  [#3343](https://github.com/eQuantic/equantic-ui/issues/3343)): `builder.Entitlements.RequireNetworkClient()` was a key
  of the Mac's signature and nothing on Android, which refuses every connection of an app without `INTERNET`. .NET for
  Android adds that permission to a Debug package by itself, so only the app that shipped was cut off. The declaration is
  the permission now. The same package held `Assets/AppIcon.cs`, the source its icon is drawn from, since Android packs all
  of `Assets/`, and no C# the app compiles leaves in it any more. `scripts/check-android-app.sh` publishes an app in Release and reads the
  bundle, which nothing did. Proposed and archived through OpenSpec (`openspec/specs/native-manifests`,
  `openspec/specs/app-icon`).
