## MODIFIED Requirements

### Requirement: The keyboard follows the field's kind

A `TextInputSession` SHALL tell a shell the kind of the field being edited, and SHALL start the
keyboard over when the caret moves to a field of another kind. The iOS shell SHALL open
`UIKeyboardType.EmailAddress`, `PhonePad`, `Url`, `NumberPad` and `DecimalPad` for `Email`, `Phone`,
`Url`, `Number` and `Decimal`, with the matching `UITextContentType` for the first three; the Android
shell SHALL describe `ClassText | TextVariationEmailAddress`, `ClassPhone`, `ClassText |
TextVariationUri`, `ClassNumber` and `ClassNumber | NumberFlagDecimal`. A field of any kind but `Text`
SHALL be edited without autocorrection or suggestions.

The session SHALL also tell the autofill the field asks for, a `TextAutofill`: `Email`, `Phone` or
`Url` for those kinds, and `None` for any other kind, for a field that hides what is typed whatever its
kind, and for a surface that takes keys. A shell SHALL put its platform back to its own default for
`None`, so the autofill the field before asked for is not offered, and SHALL never close the app for a
field that asks none: on iOS, `None` SHALL reach UIKit as a nil `textContentType`.

#### Scenario: From a name to a phone number

- **WHEN** the caret moves from a `Text` field to a `Phone` field on the next frame
- **THEN** the session reports `Retargeted`, and its kind is `Phone`

#### Scenario: The same kind

- **WHEN** a frame passes with the caret still in the `Decimal` field it was in
- **THEN** the session reports no change, and its kind is `Decimal`

#### Scenario: An obscured e-mail field asks for no autofill

- **WHEN** the caret moves to a field of kind `Email` that hides what is typed
- **THEN** the session's autofill is `None`, and a plain field's is `None` too

#### Scenario: A field with no hint on iOS

- **WHEN** a screen of an iOS app puts the caret in a plain text field on its first frames
- **THEN** the app stays up and presents its frames, the keyboard open, with no autofill offered
