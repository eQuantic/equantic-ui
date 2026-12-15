- **2026-12-15 · A password's field is a secure text field on the Mac.** VoiceOver on the Mac read a password's field
  as an ordinary `AXTextField` and echoed what was typed into it. Its element now carries AppKit's `AXSecureTextField`
  subrole, the one `NSSecureTextField` and WebKit's `type="password"` carry, which AppKit describes as "secure text
  field", and a field whose dots are shown loses it as the same element. iOS stays fenced: UIKit has no public trait for
  a secure field, and its `secureTextEntry` is read from a text input, which Photon's element is not, so VoiceOver there
  reads the field's dots and never its secret, until #2419 makes the element a text input as Flutter's is
  ([#2256](https://github.com/eQuantic/equantic-ui/issues/2256)).
