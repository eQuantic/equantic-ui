## 1. The bundle

- [x] 1.1 `MacAppPayload.Populate` sets a folder read as a bundle aside and links it. Verify: `MacAppPayloadTests` sign and
  verify an app with the real `codesign`, for a folder at the top, one inside another, two of them, and one that starts with
  the dot, then build it again and move it. They fail as the code was, with the first folder alone looked at, with the
  innermost one moved, with an absolute link and with no link
- [x] 1.2 A bundle of the payload stays where its code is signed. Verify: the same tests fail when every dotted folder goes,
  and when a framework is told by its extension
- [x] 1.3 A folder that leaves the payload leaves the bundle, and the app's icon stays. Verify: a test fails when what is
  aside is never emptied, and when the whole of `Resources` is

## 2. The signature

- [x] 2.1 A library in a folder set aside is signed before the app, in the development bundle and in the shipped one.
  Verify: `EveryProgramTheSdksStartTests` fails without either call, with it after the app's, without the hardened runtime,
  with `*.dylib` alone and with every file signed

## 3. An app of the SDK

- [x] 3.1 A Photon app with `assets-v1.2` and `data/v1.2` is built and published through the SDK: refused by `codesign` with
  the code from before, and with the fix it signs, verifies and prints what it read from `AppContext.BaseDirectory`

## 4. Documentation

- [x] 4.1 The wiki's Photon page says where such a folder is in the bundle, in every language, under the release's mark, and
  Upgrading has its entry
- [x] 4.2 One entry for the ledger citing #2965, as a file of its own under `docs/ledger/`
