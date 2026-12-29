# Tasks

## 1. The icon

- [ ] 1.1 The tool writes the adaptive icon and its artwork, and the SDK declares the same files. Verify: `AndroidIconsTests` and `AppIconVectorsSdkTests` fail with the artwork over the whole drawing, with nothing around it, and with one name different between the two.
- [ ] 1.2 An app's own adaptive icon stands. Verify: `OnAndroid_AnAdaptiveIconOfTheAppsOwnStands` fails without the condition.
- [ ] 1.3 On an Android 16 emulator's home screen the icon fills its circle. Verify: a picture before and after.

## 2. The bars

- [ ] 2.1 What the bars hold is drawn for the mode the host draws in. Verify: `BarContentsTests` fails with the mode read the other way round, and with the cover not read.
- [ ] 2.2 On an Android 16 emulator: light, dark, light again with the app open, and an app fixed in dark mode. Verify: the window's appearance as the system reports it, and a picture.

## 3. The record

- [x] 3.1 The ledger's entry, the wiki in its five languages, and the company site searched.
