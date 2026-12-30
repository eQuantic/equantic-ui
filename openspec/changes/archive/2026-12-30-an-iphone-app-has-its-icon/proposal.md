# Proposal

Closes #3393, a sub-issue of #196. An iPhone app that states its icon has it, from its first build on.

## Why

An app with an `Assets/AppIcon.cs` went to the iPhone with no icon. The build ended with no error, and the home screen drew the system's empty placeholder. Two things did it, each enough on its own:

- **The catalog was collected before it was drawn.** The target reads the folder of the catalog into `ImageAsset` and then starts the tool that writes it. In a build from nothing the folder is empty, so Apple's tool was given nothing.
- **The manifest spelled the folder another way than the disk.** What Google Fonts gives is kept under `obj/equantic`, and the icon goes to `obj/eQuantic`. A Mac takes both for one folder, named as the first to make it did. Apple's packaging compares the text of `XSAppIconAssets` with the path the disk gives, letter by letter, and leaves the icon out when they differ.

## Prior art

- **Flutter** has the catalog in the project's own folder, committed, so it is there before any build.
- **.NET MAUI** writes the catalog in a build, as here, and collects the files after the task that draws them.
- **Blazor** in a phone app is a MAUI one.

## What Changes

- The files of the catalog are collected after the tool wrote them.
- The tool names the folder in the manifest as the disk has it.

What a developer writes does not change, and an `obj` left by an earlier version works with no clean.

## Capabilities

### Modified Capabilities

- `app-icon`: an iPhone app has its icon in the build that draws it.

## Impact

- **Code:** `eQuantic.UI.Sdk.Native` (`Sdk.targets`), `eQuantic.UI.Native.Build` (`Program.cs`).
- **Public surface:** unchanged.
- **Unchanged:** the icon of every other platform.
