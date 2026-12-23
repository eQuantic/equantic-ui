- **2026-12-23 · A Photon app with a `.resx` builds for Android**: every build of one failed with CS2001, the app
  `dotnet new equantic-native` makes included once its `TargetFramework` is `net10.0-android`. The native SDK wrote the class of
  the `.resx` to `obj/…/generated`, where .NET for Android keeps the C# of an app's Java bindings, and with no library to bind it
  deletes every `.cs` under that folder just before the compile. The vector and font catalogs were deleted there too, and
  written again by every build, since they are written after it, but in an app with an icon, whose step reads the vectors
  before it: that one never built either. On Android the SDK has a folder of its own now, what the
  compiler writes goes there with it, the visual editor reads both, and the bindings keep theirs, cleaning included. A catalog
  is written again when the app takes another version of the SDK, and `dotnet clean` removes it, on both SDKs. The one app the samples build for Android
  has no `.resx`, so CI builds the template's app for Android from the packages, with and without a Java class to bind
  (`scripts/check-android-app.sh`). Proposed and archived through OpenSpec (`openspec/specs/resource-accessors`),
  [#2762](https://github.com/eQuantic/equantic-ui/issues/2762).
