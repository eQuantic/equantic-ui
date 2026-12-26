# Tasks

## 1. The SDKs

- [x] 1.1 On Android, the accessors, the vector catalog and the font catalog go to a folder of the SDK's own
- [x] 1.2 What the compiler writes follows, unless the app names a folder
- [x] 1.3 What an earlier SDK left among an app's bindings is removed before they are read
- [x] 1.4 A catalog is written again for another version of the SDK, and a clean removes it, on both SDKs
- [x] 1.5 The design host reads the SDK's folder beside the one it is given
- [x] 1.6 The web SDK names its folder by the same property, and writes where it wrote

## 2. Proof

- [x] 2.1 The folders, asked of MSBuild for Android, for an iPhone and for the desktop
- [x] 2.2 The visual editor draws a page with what is in the new folder, from the one path its extension gives
- [x] 2.3 `scripts/check-android-app.sh`: the template's app from packages, from clean, again, after a property changed, with a
  Java class bound and with it gone, then cleaned, in CI's `build-packages`
- [x] 2.4 The check against main's SDK and against the most plausible wrong versions

## 3. Documentation

- [x] 3.1 One entry under `docs/ledger/`
