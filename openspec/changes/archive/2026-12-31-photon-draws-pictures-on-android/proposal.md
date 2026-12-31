# Photon draws pictures on Android

Closes #302, a sub-issue of the native track's roadmap.

## Why

`IImageLoader`, the platform's image service, had an implementation on Apple and one on Windows. The Android shell set none, so an
`Image`, an `Avatar` with a picture or an `ImagePattern` drew nothing on Android, where the same C# drew it on every
other target, and nothing said so.

## What changes

For a developer, nothing to write. An app that runs on Android shows its pictures: PNG, JPEG, GIF, WebP and whatever else the
device decodes, from a file's path or from inside the source (`data:`), as on iOS, macOS and Windows.

- `AndroidImageLoader` in the Android shell, set by its activity as the other shells set theirs.
- One table of pictures, with the pixels each holds, that every platform's loader is held to.
- An app of the tests' own and `scripts/check-android-pictures.sh`, which runs it on a device or an emulator and reads both what the
  loader answered and what the screen shows.

The parts reached are the Android shell and the tests. `AndroidImageLoader` is added to the native track's declared API. Nothing goes.

## What stays

- A picture under `Assets` reaching every shell by its name is #3069.
- A photograph that states its orientation (EXIF) is drawn as its pixels are stored, as on the other shells: #3072.
- An address on the network is read by no shell.

## Principles

*The SDK resolves the platform's details itself*: the app names a source and learns nothing of Android's decoder. *What .NET and the
platform already have, over a home-grown one*: the decoder is the system's, with no third party.
