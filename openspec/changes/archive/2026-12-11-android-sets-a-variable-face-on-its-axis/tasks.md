# Tasks

## 1. The axis

- [x] 1.1 `AndroidTextService.PaintFor` sets a variable file's `wght` on the paint, clamped to the file's range, and asks the typeface for its own weight so no fake bold is laid over the instance

## 2. Proof, on an Android 15 emulator (API 35)

- [x] 2.1 A probe in `WalletMobile`, not committed, measures "Handgloves" in the variable test face at the six weights of `AlongTheAxis`, at 17 and at 170 dp. Verify:
  - without the change, all six measure 1.000 em;
  - with it, at 170 dp they measure 0.5000, 0.8353, 1.0000, 1.1000, 1.3000 and 1.5000 em, the table to the whole dp each glyph rounds to;
  - at 17 dp they measure 0.529, 0.824, 1, 1.118, 1.294 and 1.529 em, since Android's measurement rounds each advance to a whole dp. That rounding is older than this change, and is #2251

## 3. Documentation

- [x] 3.1 The wiki's DesignSystem page, in its five languages: "A variable face on Android", under the mark of 0.2.0-preview.81
- [x] 3.2 One ledger entry under `docs/ledger/` citing #1061
