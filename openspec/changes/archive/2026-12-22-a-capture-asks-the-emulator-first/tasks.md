## 1. The emulator is asked

- [x] 1.1 The status bar is commanded once it allows its demo mode, and being in it is read back. Verify: in `scripts/check-capture-readme.sh`, a bar that notices late fails main's script, a fixed pause, and a script that reads `isInDemoMode` alone
- [x] 1.2 No picture is taken of the splash screen. Verify: the same case fails with the wait taken out, and with one that asks only for the app's window
- [x] 1.3 The notifications' icons are hidden and put back. Verify: the case fails with either taken out
- [x] 1.4 A question never answered fails the target by name, takes no picture and puts the settings back. Verify: a bar that never allows its demo mode, and a splash screen that never goes
- [x] 1.5 An Android that cannot be asked is refused at once, and a flag the emulator refuses is said in its own words. Verify: the two cases fail with the script as it was before them

## 2. Against the real thing

- [x] 2.1 Three runs in a row, each on an emulator just booted: six pictures at 9:41, each of its own screen, with no notification's icon
- [x] 2.2 An Android 9 emulator is refused in two seconds, with its settings as they were

## 3. Documentation

- [x] 3.1 One entry for the ledger citing #2654, as a file of its own under `docs/ledger/`
