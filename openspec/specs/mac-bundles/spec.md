# mac-bundles Specification

## Purpose
How the SDK builds a Mac app's bundle so that it signs, verifies and still finds its files where a .NET app looks for them.

## Requirements

### Requirement: A content folder signs whatever its name

A Mac app's bundle SHALL sign and verify whatever the folders of the app's output are called. A folder `codesign` reads as a
nested bundle by its name, and that has no `Info.plist` in itself, under `Contents` or under `Resources`, SHALL stand under
`Contents/Resources/BaseDirectory`, with a relative link to it in its place under `Contents/MacOS`, so that the app finds its
files where `AppContext.BaseDirectory` says. A folder that is a bundle SHALL stay under `Contents/MacOS`. Native libraries in
a folder set aside SHALL be signed before the app is, with the app's identity and runtime. A folder that leaves the app's
output SHALL leave the bundle at the next build. This holds for the bundle of a build and for the one of a publish.

#### Scenario: A folder with a version in its name

- **WHEN** an app has `<Content Include="assets-v1.2/**" CopyToOutputDirectory="PreserveNewest" />` and is built on a Mac
- **THEN** the build succeeds, `codesign --verify --deep --strict` accepts the app, and
  `File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets-v1.2/a.json"))` reads the file

#### Scenario: A folder inside another one

- **WHEN** the folder is `data/v1.2`, or the name starts with the dot, as `.config` does
- **THEN** the same holds

#### Scenario: The app is moved

- **WHEN** the built app is dragged to another folder
- **THEN** its signature is still valid and it reads its files

#### Scenario: A framework a package ships

- **WHEN** the output has `Player.framework/Resources/Info.plist`
- **THEN** the framework stays under `Contents/MacOS` and is signed there

#### Scenario: A library in such a folder

- **WHEN** the output has `runtimes/osx.10.10-x64/native/libx.dylib` and the app is published with a signing identity
- **THEN** the library is signed with that identity and the hardened runtime, before the app is
