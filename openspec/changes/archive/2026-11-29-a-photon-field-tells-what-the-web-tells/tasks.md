# Tasks

## 1. The state

- [x] 1.1 `SemanticNode` carries `Invalid`, appended, and the walk of a text entry sets it
- [x] 1.2 macOS serves `AXInvalid` through the attribute API, and the stock implementation answers every other attribute
- [x] 1.3 Android sets the node's content-invalid flag
- [x] 1.4 iOS carries a fence that says why it has no state to set
- [x] 1.5 `Announcement` carries `Invalid`, read from `aria-invalid`

## 2. Proof

- [x] 2.1 Photon's walk says whether a text entry's value fails its validation
- [x] 2.2 The parity suite compares the state on both targets, with an invalid `TextInput`
- [x] 2.3 AppKit reads back `AXInvalid` "true" and "false", the role through the stock implementation, and the attribute listed

## 3. Documentation

- [x] 3.1 One entry under `docs/ledger/`
- [x] 3.2 The wiki's Components page says what each platform hears, in five languages
