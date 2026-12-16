# Proposal

Closes #2256, a Bug under #2069, whose first part (the vocabulary, Windows and Android) #2261 delivered.

## Why

A password's field (`TextEntry.Obscure`) reached VoiceOver on the Mac as an ordinary `AXTextField`, so VoiceOver named
it a text field and echoed each character typed into it. #2261 gave the vocabulary `SemanticNode.Obscured` and told UI
Automation and Android, and left the Apple shells to a change of their own.

## What Changes

- **macOS:** such a field's element carries AppKit's `AXSecureTextField` subrole, which `NSSecureTextField` and WebKit's
  `type="password"` carry, and which AppKit itself describes as "secure text field". It is told on the element that
  stands for the field, so a field whose dots are shown keeps its element and loses the subrole.
- **iOS, a fence:** UIKit's public traits name no secure field (`UIAccessibilityConstants.h`, iPhoneOS 27.2 SDK), and its
  one public word for one is `UITextInputTraits.secureTextEntry`, which VoiceOver reads from an element that is a
  `UITextInput`. Flutter's text field element is one (`TextInputSemanticsObject`, which hands its `secureTextEntry` the
  node's `isObscured`); Photon's iOS element is not, so there VoiceOver names the field a text field and reads its value
  as its dots, which #2259 already made it. The bridge says so in a comment where the traits are set, the wiki's Photon
  page says so in its five languages, and making the element a `UITextInput`, as Flutter's is, is #2419.

For a developer: nothing to write.

## Prior art

Flutter's macOS embedder backs a text field's semantics with an `NSTextField` and marks no obscured field secure; AppKit's
own `NSSecureTextField` is the model this follows. On iOS Flutter's answer is the `UITextInput` element above.

## Parts reached

- `eQuantic.UI.Native.Shell.MacOS` (`PhotonAccessibility`), and a comment in `eQuantic.UI.Native.Shell.iOS`. No public
  or developer surface moves.
