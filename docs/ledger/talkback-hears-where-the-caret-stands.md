- **2026-12-11 · TalkBack hears where a field's caret stands, and what was typed**: Android's half of
  [#2180](https://github.com/eQuantic/equantic-ui/issues/2180). A field's node carries its selection and says it is
  editable, and after each frame a field reports the text-changed and selection-changed events Android's own edit
  field reports. `FieldEdits.Between` finds where the text changed without splitting a surrogate pair, and a code
  field's window of lines, which slides as its caret moves, is told as edited only when the change ends at the caret
  (the rest of the slide is [#2262](https://github.com/eQuantic/equantic-ui/issues/2262)).
  `uiautomator events` on an API 35 emulator read the tap, the typed letter and two caret moves, and nothing
  without the change. Proposed and archived through OpenSpec (`openspec/specs/native-accessibility`).
