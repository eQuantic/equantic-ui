# Tasks

## 1. The Mac

- [x] 1.1 A password's field's element carries the `AXSecureTextField` subrole, told on the same element as the field
      changes, the table's own subrole (none) when its dots are shown

## 2. iOS

- [x] 2.1 The UIKit headers read: no public trait for a secure field; `secureTextEntry` is a `UITextInputTraits` member,
      read from a `UITextInput`, which the element is not. The fence is written where the traits are set

## 3. Held

- [x] 3.1 `AppKitAccessibilityTests`, through the real AppKit dispatch: a password's field is `AXTextField` with the
      `AXSecureTextField` subrole, which AppKit describes as "secure text field", and a name field has none; a field
      whose dots are shown is the same element with no subrole. Both fail with main's bridge, and the second with the
      subrole told only when the element is made

## 4. Documentation

- [x] 4.1 The wiki's Photon page, "On the Mac and on iOS", in its five languages
