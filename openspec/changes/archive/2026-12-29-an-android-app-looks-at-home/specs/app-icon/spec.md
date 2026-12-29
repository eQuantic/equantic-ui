# app-icon

## ADDED Requirements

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

## MODIFIED Requirements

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
