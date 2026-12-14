# Tasks

## 1. Where a field's text changed

- [x] 1.1 `FieldEdits.Between`. Verify: `FieldEditsTests`, with typing, deleting, replacing, pasting, clearing, a repeated letter, and both halves of a surrogate pair
- [x] 1.2 `FieldEdits.Edited`: in a window on a larger text, only a change that ends at the caret is an edit. Verify: `FieldEditsTests`, with an edit at the caret and a slide of the window

## 2. Android

- [x] 2.1 The node's selection and its editable state
- [x] 2.2 The text-changed and selection-changed events, after a frame, for a field found again by its id. Verify on an API 35 emulator: `uiautomator events`, around the wallet sample with a field holding "Ada" added for the probe, reads:
  - a tap: a selection change to 3-3;
  - typing "m": a text change from "Ada" at 3, one added and none removed, then 4-4;
  - two left arrows: 3-3, then 2-2.

  Without the events, the same session reads no text event

## 3. Documentation

- [x] 3.1 The wiki's Photon page, in its five languages: "TalkBack hears a field's caret and its edits", under the mark of 0.2.0-preview.81
- [x] 3.2 One ledger entry under `docs/ledger/` citing #2180
