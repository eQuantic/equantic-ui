# Proposal

Part of #2256, a Bug under #2069 (The transpiler's fences hold on every path, part six). This change adds the vocabulary, Windows and Android. macOS (`AXSecureTextField`) and iOS read the same node in a change of their own, and #2256 stays open for them.

## Why

#2180 made a password field's value the dots it draws, so no reader is handed the secret. No shell said the field is a password, though. Narrator echoed each character typed into it as in any edit, and TalkBack read an ordinary text field. The web says it with `type="password"`, which every reader knows: Chromium answers UI Automation's `IsPassword`, and Android's `EditText` sets the node's password state.

## What Changes

- **Vocabulary:** `SemanticNode` gains `Obscured`, Flutter's `isObscured`, set from `TextEntry.Obscure`.
- **Windows:** UI Automation's `IsPassword` (30019) is true for such a node. It is watched like the patterns' states, so a field whose dots are shown and hidden again raises a property change on the same element.
- **Android:** the node's password state is set, so TalkBack names the field a password and speaks typed characters only where the user's settings say.
- **Break:** `SemanticNode`'s constructor and `Deconstruct` take one more parameter, appended. Their unshipped shapes from #2180 are replaced.

## Capabilities

### Modified Capabilities

- `native-accessibility`: a password's field is said to be one.

## Impact

- **Code:** `eQuantic.UI.Primitives` (`SemanticNode.Obscured`), `eQuantic.UI.Native.Components` (the text entry's semantics), `eQuantic.UI.Native.Shell.Windows` (`IsPassword`) and `eQuantic.UI.Native.Shell.Android` (`setPassword`).
- **Docs:** the wiki's Photon page gains a marked subsection in its five languages.
