# app-icon

## ADDED Requirements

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
