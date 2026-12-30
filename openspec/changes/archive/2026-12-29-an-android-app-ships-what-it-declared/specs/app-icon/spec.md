# app-icon

## ADDED Requirements

### Requirement: What an icon is made from is not in Android's package

An Android app's package SHALL NOT hold a C# file the app compiles from its `Assets` folder, nor the file its icon is made
from. Every other file .NET for Android packs from that folder SHALL be packed as before, except those another requirement
leaves out.

#### Scenario: An icon written in C#

- **WHEN** an app whose icon is `Assets/AppIcon.cs`, beside an `Assets/notes.txt`, is published for Android
- **THEN** the package's assets are `notes.txt` alone

#### Scenario: An icon given as a picture

- **WHEN** an app's icon is `Assets/AppIcon.png`, or a picture `EqAppIconSource` names, and `Assets/Brand/photo.png` is
  another picture
- **THEN** the package holds `Brand/photo.png` and not the icon's

#### Scenario: C# an app ships as content

- **WHEN** an app takes `Assets/Samples/**` out of its compilation
- **THEN** the package holds the C# files there
