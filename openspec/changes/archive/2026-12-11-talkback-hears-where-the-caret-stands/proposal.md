# Proposal

Part of #2180, after #2259 gave the node its selection and Windows its text pattern. This change is Android's half. macOS and iOS read the same node in a change of their own.

## Why

#2259 put a field's selection on `SemanticNode`, and Windows reads it. On Android the node's text reached TalkBack, but not where the caret stood. Moving the caret said nothing, and typing reported only that the window's content changed. Android's own `EditText` tells TalkBack three things: its selection on the node, a text-changed event with where the change starts and how much went and came, and a selection-changed event with the selection's two ends. TalkBack speaks the characters typed, and the characters, words or lines the caret moved over, from those.

## What Changes

- **The node:** a field's node carries its selection (`setTextSelection`, with the anchor and the caret, as Flutter's engine passes them). A field a person types into, and that is not disabled, says it is editable, which is where TalkBack offers moving the caret by character, word and line.
- **The events:** after each frame that changed the tree, a field found again by its id reports:
  - `TYPE_VIEW_TEXT_CHANGED` when its text changed, with the text before, where the change starts, how much went and how much came;
  - `TYPE_VIEW_TEXT_SELECTION_CHANGED` when its selection moved, with the two ends and the text's length.

  A password field's events say it is a password's.
- **A code field's window:** a code surface hands a reader the lines around its caret, a window that slides as the caret moves between lines. There, a change is told as an edit only when it ends where the caret now stands, which is how typing, deleting and pasting look and a slide never does (`FieldEdits.Edited`). The selection a slide leaves is counted in the new window, which #2262 takes up.
- **Where the change lies:** `FieldEdits.Between`, in `Native.Components`, finds the span from the text before and after. A shell knows only those two. It never splits a surrogate pair, so a reader is never told half an emoji. The vocabulary's `TextEdit` is not reused: it says how an edit was made, which a shell reading two values does not know.

## Capabilities

### Modified Capabilities

- `native-accessibility`: TalkBack hears a field's caret and its edits.

## Impact

- **Code:** `eQuantic.UI.Native.Components` (`FieldEdits`) and `eQuantic.UI.Native.Shell.Android` (`PhotonAccessibility`).
- **Docs:** the wiki's Photon page gains a marked section in its five languages.
