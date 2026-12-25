- **2026-12-25 · A Mac app builds whatever its content folders are called.** `codesign` reads a folder with a dot in its
  name under `Contents/MacOS` as a nested bundle, by the name alone, and refused the whole app over `assets-v1.2`, on
  `dotnet build` and on `dotnet publish`. The message named the folder and not the reason. Such a folder now stands under
  `Contents/Resources/BaseDirectory` with a relative link in its place, so the app reads it where
  `AppContext.BaseDirectory` always said. A framework a package ships stays where its code is signed, and a library in a
  folder set aside is signed before the app, since under `Resources` a signature seals it as data. The tests sign with the
  real `codesign` and then move the app, as a person does
  ([#2965](https://github.com/eQuantic/equantic-ui/issues/2965)).
