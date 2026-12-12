# Tasks

## 1. The node

- [x] 1.1 `SemanticNode.Obscured`, appended, set from `TextEntry.Obscure`, with the API declared

## 2. The shells

- [x] 2.1 Windows: `IsPassword` true for an obscured node, and watched. Verify: `UiaPasswordTests`, and `UiaClientTests`, where a real client reads `IsPassword` true on a PIN field and false on a name field, and reads the PIN's document as four dots. Without the property, three tests fail; unwatched, the reveal test fails
- [x] 2.2 Android: `info.Password`. Verify on an API 35 emulator: `uiautomator dump` of the wallet sample, with a PIN field added for the probe, reads `password="true"` and text `••••`. Without the line it reads `password="false"`

## 3. Documentation

- [x] 3.1 The wiki's Photon page, in its five languages: "A password's field", under the mark of 0.2.0-preview.81
- [x] 3.2 One ledger entry under `docs/ledger/` citing #2256

macOS's `AXSecureTextField` subrole and iOS follow in a change of their own, under #2256.
