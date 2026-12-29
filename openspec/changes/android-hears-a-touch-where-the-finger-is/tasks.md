# Tasks

## 1. The touch

- [x] 1.1 `PhotonSurfaceView` hears its touches and hands them to `PhotonActivity`, whose `OnTouchEvent` goes. Verify: `TheAndroidViewHearsItsOwnTouchesTests` fails with the activity hearing them again, and with the view hearing none.

## 2. What covers the view

- [x] 2.1 `ViewInWindow` says how much of the view each side's cover reaches, and the safe area and the keyboard's inset ask it. Verify: `ViewInWindowTests`, over the windows a Pixel 6 answered on Android 14 and 15, fails with each side's place left out or swapped.

## 3. What a screen reader is told

- [x] 3.1 `SemanticsSnapshot` answers the bridge's questions, and a frame nobody hears drops what it kept. Verify: `SemanticsSnapshotTests` fails with the snapshot kept, with a frame nobody hears walking the screen, and with every question walking it.

## 4. The proof

- [ ] 4.1 On an Android 14 emulator, a tap on a field, one on a button, a mouse's click, two fingers at once and a tap with the phone on its side each reach what is under them, and the first title stands right below the status bar. Each fails on `main`.
- [ ] 4.2 On an Android 15 emulator, the same walk passes. On `main` it fails at one step, the tap where the reader says a button is with the phone on its side.
- [x] 4.3 The ledger's entries. The wiki and the company site say nothing of a touch's place or of an Android version.
