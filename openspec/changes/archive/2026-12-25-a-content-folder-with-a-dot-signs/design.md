## Context

`MacAppPayload` decides what goes under `Contents/MacOS` and rebuilds it at every build. Its rules are strict because
`codesign` refuses the whole bundle over one entry it can't sign.

## Prior art

- **Apple** says it in "Placing content in a bundle": code goes in `MacOS`, `Frameworks` and `PlugIns`, everything else in
  `Resources`, and a folder in a place for code must have no dot in its name, because "the code-signing machinery assumes that
  any directory with a name that contains a dot is a bundle". A framework is itself laid out with relative links that a
  signature accepts.
- **MAUI** puts an app's raw assets under `Resources`, and the app reads them with
  `FileSystem.OpenAppPackageFileAsync`, a call of its own.
- **Flutter** puts an app's assets under `App.framework/Resources/flutter_assets`, and an app reads them through
  `rootBundle` alone.

What we do differently: an app of this SDK reads its content from `AppContext.BaseDirectory`, as every .NET app does, on
every target. So the place moves and the path the app reads does not.

## Decisions

### The folder moves, and a link stands in its place

Measured on macOS 27.3 with `codesign --force --deep --sign -` and `--verify --deep --strict`:

| the layout | signs | verifies |
|---|---|---|
| `MacOS/assets-v1.2/a.json` | no | no |
| `MacOS/assets/v1.2/a.json` | no | no |
| `Frameworks/runtimes/osx.10.10-x64/native/x.dylib`, a link to it under `MacOS` | no | no |
| `Resources/assets-v1.2/a.json`, a link to it under `MacOS` | yes | yes |

Alternatives:

- **Refuse the folder with a message that says why.** It asks the developer to rename a folder for a reason of one
  platform's tool, which the product principle rules out.
- **Move all content under `Resources`.** It is Apple's layout, and it moves files that sign where they are. A rule that
  tells content from code by its file is a guess for every kind of file a package ships.
- **Sign without `--deep`, each file by itself.** The folder is refused by the bundle's own signature too, since the
  walk over `Contents/MacOS` is what reads it as nested code.

### A folder is a bundle by its `Info.plist`

`codesign` takes a folder where it stands when it has an `Info.plist` in itself, under `Contents` or under `Resources`,
measured for each. Its extension says nothing: a `.framework` with no `Info.plist` is refused, and `v1.2` with one is
taken. A bundle stays, because its code is signed there and only sealed under `Resources`.

### The code in a folder set aside is signed before the app

A library under `Resources` is data for `--deep`, so it would keep the signature its package gave it, or none. Under the
hardened runtime a library of another team is refused when the app loads it, and notarization refuses one with no
signature. The files are the ones macOS loads by name, `*.dylib` and `*.so`.

## Risks

- **A framework inside a dotted folder that is no bundle** (`v1.2/X.framework`) goes aside with it, and its code is not
  signed. No package of .NET lays one out so, and the libraries of `runtimes/` are files.
