## MODIFIED Requirements

### Requirement: The keyboard follows the field's kind

A `TextInputSession` SHALL tell a shell the kind of the field being edited, and SHALL start the
keyboard over when the caret moves to a field of another kind. The iOS shell SHALL open
`UIKeyboardType.EmailAddress`, `PhonePad`, `Url`, `NumberPad` and `DecimalPad` for `Email`, `Phone`,
`Url`, `Number` and `Decimal`, with the matching `UITextContentType` for the first three, and
`NumbersAndPunctuation` for `SignedNumber` and `SignedDecimal`, since neither number pad has a minus; the Android
shell SHALL describe `ClassText | TextVariationEmailAddress`, `ClassPhone`, `ClassText |
TextVariationUri`, `ClassNumber`, `ClassNumber | NumberFlagDecimal`, `ClassNumber | NumberFlagSigned` and
`ClassNumber | NumberFlagSigned | NumberFlagDecimal`, and a hidden number SHALL keep its flags. A field of any kind
but `Text` SHALL be edited without autocorrection or suggestions.

The session SHALL also tell the `Autofill` the field asks for, which is the one its entry holds: what it was given, or what its kind
implies. It SHALL be `None` for a field that asks for nothing, one that hides what is typed and names none included, and for a
surface that takes keys. A field that comes to ask for something else SHALL start the keyboard over. The iOS shell SHALL tell
UIKit the `textContentType` of each, and one that this iOS has no name for, a birthday and all of a payment card but its number
before iOS 17, SHALL be told as `None`. A shell SHALL put its platform back to its own default for `None`, so the autofill the
field before asked for is not offered, and SHALL never close the app for a field that asks none: on iOS, `None` SHALL reach
UIKit as a nil `textContentType`.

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

#### Scenario: A field whose minimum is below zero

- **WHEN** the caret moves through a `MoneyInput` whose `min` is 0, one whose `min` is below zero, a `NumberInput`
  whose `min` is below zero and one with no `min`
- **THEN** the session reports `Retargeted` at each, its kind is `Decimal`, `SignedDecimal`, `SignedNumber` and
  `Number`, and `-0,5` and `-5` typed on the keyboard reach the app as -50 cents and -5

#### Scenario: A signed decimal on a phone

- **WHEN** a signed decimal field is tapped on the iOS simulator and on the Android emulator
- **THEN** the keyboard that opens has the minus, and `-0,5` typed on it reaches the field

#### Scenario: A field that names its autofill

- **WHEN** the caret moves to an obscured field that names `CurrentPassword`, and then to a `Number` field that names `OneTimeCode`
- **THEN** the session's autofill is each in turn, and the keyboard of the second is the digits

## ADDED Requirements

### Requirement: Android's autofill sees the fields of a screen

An `AutofillSession` SHALL tell a shell the fields of the last frame that ask to be filled, in the order Tab walks them, each with
an id that stays while the field stands where it is, what it asks for, what it holds, the name a screen reader says, which is its
title's where one stands over it, its bounds, whether it hides what is typed and whether it holds the caret. A field that asks for
nothing, asks for `None`, is disabled or is read-only SHALL not be told of. After a frame the session SHALL say, once each, that the
caret left such a field, that it entered one, which of the fields the shell was told of hold something else now, and that all of
them have left the screen. A field that is disabled, or that an open modal layer covers, SHALL still be on the screen, and a covered
one SHALL not be told of nor filled. The field being edited SHALL be left and entered again when it has come to rest somewhere else
than the shell was told, once, and an edit SHALL be owed before the frame that draws it, so a shell can tell it before a key or a
finger submits the form.

The Android shell SHALL give the system's autofill those fields as virtual children of its view, SHALL tell it when the caret enters
and leaves one and when one changes, and SHALL commit the form when it has left the screen. What the person chooses SHALL
reach each field it is for: the one being edited as an edit of the keyboard, with the caret after the text, and another
through its `OnChanged`, once. A field with no `OnChanged` SHALL take nothing.

#### Scenario: A sign-in is filled at one touch

- **WHEN** the caret is in the username of a form with a username and a password, and the person chooses what the service offers
- **THEN** both fields hold it, each handler ran once, and the caret is after the username

#### Scenario: From one field to the next

- **WHEN** the caret moves from a field that asks to another that asks, and then to one that does not
- **THEN** the first is left and the second entered, and then the second is left and none is entered

#### Scenario: A button that sends what was just typed

- **WHEN** the last letter of a password is typed while the app is slow to draw, and the button that sends the form is tapped
- **THEN** the service is told of the password with that letter before the form is committed

#### Scenario: The form is sent

- **WHEN** the service was told of the fields of a form and the next frame has none of them
- **THEN** the form is committed, once

#### Scenario: The fields are disabled while the form is sent

- **WHEN** the service was told of a form and the next frame draws the same fields disabled
- **THEN** the form is not committed, and an edit after they come back is told

#### Scenario: A dialog opens over the form

- **WHEN** a modal dialog with a field that asks opens over a form the service was told of
- **THEN** the form is not committed, and the service is told of the dialog's field alone, and fills no other

#### Scenario: The keyboard lifts the screen

- **WHEN** the field being edited moves over two frames and then rests
- **THEN** it is left and entered once, with the bounds it rests at

#### Scenario: A field that refuses

- **WHEN** a field of kind `Email` names `None`
- **THEN** the service is not told of it
