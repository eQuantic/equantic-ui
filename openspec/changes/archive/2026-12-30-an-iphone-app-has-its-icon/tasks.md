# Tasks

## 1. The icon

- [x] 1.1 The build that draws the catalog hands it to the package. Verify: `OnIos_TheBuildThatDrawsTheIconHandsItToThePackage` fails with the files collected before the tool runs.
- [x] 1.2 The manifest names the folder as the disk has it. Verify: `OnIos_TheManifestNamesTheCatalogAsTheDiskSpellsIt` fails on a Mac with the name fixed in the tool.
- [x] 1.3 Apple's own tools put it in the app. Verify: `scripts/check-iphone-app.sh` builds the template's app from nothing, with `obj/equantic` there, and fails with either defect.
- [x] 1.4 What an earlier version left is put right with no clean. Verify: `OnIos_AManifestThatNamesAnotherFolderIsWrittenAgain` fails when the tool compares only the times of the files.

## 2. The record

- [x] 2.1 The ledger's entry.
