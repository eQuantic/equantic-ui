# phone-keyboard Specification

## Purpose
How a phone's on-screen keyboard edits a field in a Photon app: the host speaks Flutter's editing
protocol, the layout makes room for the keyboard, and a keyboard attached to the phone edits, copies
and pastes through the system clipboard as it does on a desktop.

## Requirements

### Requirement: A phone's keyboard edits a field as a document

The host SHALL expose the field being edited as a `TextEditingValue` (its text, its selection and the
composition in it) and SHALL take the keyboard's edit as the field's whole new state. A new text SHALL
reach the app through `TextEntry.OnChanged` exactly once per edit; the selection and the composition
SHALL be the host's to keep. A single-line field SHALL flatten a line break into a space. With no
field holding the caret, or a disabled one, the host SHALL have no editing value and SHALL refuse the
edit.

#### Scenario: An edit reaches the app once

- **WHEN** a field holding "hello" takes the keyboard's state "hello world" with the caret at 11
- **THEN** `OnChanged` is called once with "hello world", and the editing value has the caret at 11

#### Scenario: A line break in a single line

- **WHEN** a single-line field takes "one\ntwo"
- **THEN** the app is handed "one two"

#### Scenario: Two edits between frames

- **WHEN** the keyboard sends two edits before a frame is drawn
- **THEN** the second starts from the first, and the app is handed both in order

### Requirement: A composition is part of the value and drawn marked

A composition SHALL be part of the field's text, and its range SHALL be drawn underlined. It SHALL
end when the host moves the caret, and when the app's value is no longer the text it was marked in.

#### Scenario: Composing a word

- **WHEN** the keyboard sends "hel" composing from 0 to 3
- **THEN** the app is handed "hel", and the next frame draws an underline under those three characters

#### Scenario: The app rewrites the text

- **WHEN** the app answers a composing edit by setting the value to something else
- **THEN** the next frame draws no underline, and the editing value has no composition

### Requirement: The keyboard opens, moves and closes with the edit

A shell SHALL learn from a `TextInputSession`, after each frame, whether the keyboard has to open
(an edit began), start over (the caret moved to another field or surface), close (the edit ended) or
take a new value (the app changed it). An edit the keyboard made and the app took as it came SHALL
not be reported back to it. A field SHALL be edited as a document (`TextInputTarget.Text`); a code
surface and a sheet SHALL be edited through keys and committed text (`TextInputTarget.Keys`), and
SHALL stay so while the keyboard clips them. A field the app takes away or disables while it is
edited SHALL close the keyboard (`TextInputTarget.None`).

#### Scenario: Focus opens it and leaving closes it

- **WHEN** a field takes the caret, and later the edit ends
- **THEN** the session reports `Began` after the first frame and `Ended` after the edit ends

#### Scenario: Another field

- **WHEN** the caret moves from one field to another
- **THEN** the session reports `Retargeted`

#### Scenario: No echo

- **WHEN** the keyboard's edit is taken by the app as it came
- **THEN** the next poll reports `None`

#### Scenario: A read-only field

- **WHEN** the keyboard edits a field that has no `OnChanged`
- **THEN** the next poll reports `ValueChanged` with the field's own value

#### Scenario: A code surface

- **WHEN** a code surface holds the caret
- **THEN** the session's target is `Keys` and the host has no editing value

#### Scenario: A code surface under the keyboard

- **WHEN** the keyboard rises over the code surface being edited, and the frame clips it
- **THEN** the next poll reports `None` and the target stays `Keys`

#### Scenario: A field the app takes away

- **WHEN** the field being edited leaves the frame, or is disabled
- **THEN** the next poll reports `Ended` and the target is `None`

#### Scenario: Done

- **WHEN** the keyboard's action key is pressed on a single-line field
- **THEN** the field submits, and the session reports `Ended` after the next frame

### Requirement: The layout makes room for the keyboard

The host's `ViewInsets` SHALL be the part of the window the keyboard covers. The tree SHALL lay out in
the height above it, with the safe area it covers counted once, and a frame laid out in less height
than the one before SHALL scroll the field being edited into view. Where no scroll view holds the field
and the edit has less height than the screen had before it began, the host SHALL draw the screen
lifted by the least that brings the field above the keyboard, SHALL take a press where the screen is
drawn and report the caret and the semantics there, and SHALL draw it in place again when the keyboard
goes down or the edit ends. A field the keyboard covered SHALL stay the one being edited.

#### Scenario: The keyboard rises over a field near the bottom

- **WHEN** a field at the bottom of a scrolled form is being edited and `ViewInsets` gains a bottom
  that covers it
- **THEN** the next frame lays out above the inset with the field inside it, and typing still reaches
  that field

#### Scenario: A field nothing scrolls

- **WHEN** a field laid out at 368 on a screen 600 tall that does not scroll is being edited, and the
  keyboard covers the bottom 300
- **THEN** the caret is drawn above 300, a press where the field is drawn moves its caret, and the
  field is drawn at 368 again once the keyboard goes down

#### Scenario: A window shortened for the keyboard

- **WHEN** the same field is being edited and the window is shortened to 300 instead, with no inset, as
  Android before 15 does for an app not drawn edge to edge
- **THEN** the caret is drawn above 300, and the field is drawn in place again once the window is 600
  tall again

#### Scenario: A field a scroll view brought into view

- **WHEN** a field low in a scrolling form is being edited and the keyboard rises
- **THEN** the form scrolls it into view, and the screen is not lifted

#### Scenario: A field the person scrolls under the keyboard

- **WHEN** a field in a scrolling form is being edited with the keyboard up, and the person scrolls it
  down under the keyboard
- **THEN** the field stays where it was scrolled, and the screen is not lifted

#### Scenario: A window that was always too short

- **WHEN** a field laid out below the bottom of a window that does not scroll is focused, with no
  keyboard and no change in the window's height
- **THEN** the screen is not lifted

#### Scenario: The safe area under the keyboard

- **WHEN** a window 600 tall has a safe area with a bottom of 34, and the keyboard covers its bottom 300
- **THEN** a `SafeArea`'s content ends at 300, where the keyboard begins, not 34 above it

### Requirement: The phone shells open the platform's keyboard

The Android and iOS shells SHALL open the platform's on-screen keyboard while a field, a code surface
or a sheet is being edited, SHALL describe the field to it (a password is not learned or suggested, a
single line ends on the keyboard's action key), SHALL report the keyboard's area to the host, and SHALL
close the keyboard when the edit ends. Autocorrection, suggestions, dictation and composition SHALL
reach the field. A key from a hardware keyboard SHALL reach the host as it does on a desktop.

#### Scenario: Typing into the Wallet's PIX key field on Android

- **WHEN** the PIX key field of the Wallet sample is tapped on the Android emulator and "teh " is typed
  on the on-screen keys
- **THEN** the keyboard opens with the field and the Continue button above it, each letter reaches the
  field as it is typed, and the field ends with what the keyboard's autocorrection chose

#### Scenario: Composing on Android

- **WHEN** "ka" is typed into the PIX key field on the Android emulator with Gboard's Japanese layout,
  and a candidate is picked
- **THEN** the field shows "か" underlined while it is composed, and the candidate replaces it without
  the underline

#### Scenario: Back on Android

- **WHEN** back is pressed once with the keyboard open, the field is tapped, and back is pressed twice
- **THEN** the first back hides the keyboard and the field keeps its caret, the tap shows it again, the
  next back hides it, and the last one leaves the app, as it does from a native field (`system-back`)

#### Scenario: An attached keyboard on Android

- **WHEN** a key is pressed on a keyboard attached to the phone, which takes Android out of touch mode,
  and the app is opened again
- **THEN** the screen is drawn as the app draws it, with no system focus highlight over it

#### Scenario: Typing on iOS

- **WHEN** the PIX key field of the Wallet sample is tapped on the iOS simulator, "teh " is typed on the
  on-screen keys, and the keyboard's Done key is pressed
- **THEN** the keyboard opens with the field and the Continue button above it, each letter reaches the
  field as it is typed, the field ends with what the keyboard's autocorrection chose, and Done puts the
  keyboard away and ends the edit

#### Scenario: Composing on iOS

- **WHEN** "ka" is typed into the PIX key field on the iOS simulator with the Japanese Romaji keyboard,
  and a candidate is picked
- **THEN** the field shows "か" underlined while it is composed, and the candidate replaces it without
  the underline

### Requirement: A phone's clipboard serves its fields and its pages

The Android and iOS shells SHALL give the host the platform's clipboard (Android's `ClipboardManager`,
iOS's general `UIPasteboard`), so the copy, cut and paste chords of a keyboard attached to the phone
reach the system clipboard as they do on a desktop. The shells SHALL register the same clipboard as the
`ITextClipboard` service, so a page's own Copy button finds it, from a constructor or from
`context.GetService`; the Android activity SHALL run the app as every other entry point does, which is
what arms the scope `GetService` reads.

#### Scenario: Cut and paste with an attached keyboard

- **WHEN** the text of a field is selected from a keyboard attached to the phone (Ctrl+A on Android,
  ⌘A on iOS), cut (Ctrl+X, ⌘X), and pasted back (Ctrl+V, ⌘V)
- **THEN** the cut empties the field and leaves its text on the system clipboard, and the paste puts it
  back

#### Scenario: A Copy button on a phone

- **WHEN** a component on Android or iOS asks for `ITextClipboard` with `context.GetService`
- **THEN** it gets the platform's clipboard, and what it writes is on the system clipboard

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

### Requirement: A finger on a field of several lines may be there to scroll

On Photon a finger that presses a field of several lines SHALL put the caret under it and open the keyboard when it lifts, and
only if it did not go past the slop in any direction. One that did SHALL scroll the field, or the scroll view around it where
the field has nowhere to go that way, and SHALL be no tap, whether anything scrolled under it or not. A keyboard that repeats
the state it was told, as one does to end its composition when a finger lifts, SHALL move neither the field nor its caret.

#### Scenario: A scroll that begins on the text

- **WHEN** a finger goes down on a field that holds more than its lines, moves up and lifts
- **THEN** the field scrolled, and the keyboard is not open

#### Scenario: The keyboard speaks after the finger

- **WHEN** a finger scrolled the field away from its caret, and the keyboard then ends its composition with the text and the
  selection the field holds
- **THEN** the field stays where the finger left it

#### Scenario: A tap

- **WHEN** a finger goes down on the second line and lifts there
- **THEN** the caret stands on the second line under it, and the keyboard opens

### Requirement: The line being typed stays above the keyboard

When the caret of a field of several lines moves, or the room above the keyboard shrinks, what scrolls around the field SHALL
bring the caret's line into view, and a screen the host lifts SHALL be lifted enough to show it, where the whole field does not
fit above the keyboard.

#### Scenario: A field taller than what is left

- **WHEN** a field of ten lines is edited on a page with room for four, and the caret goes to its last line
- **THEN** the last line is drawn in the room there is

### Requirement: An action key submits a field of several lines

The action key of a phone's keyboard, where it shows one beside Enter, SHALL submit a field of several lines and end the edit, as
it does a field of one, and SHALL write nothing.

#### Scenario: A keyboard with both keys

- **WHEN** the action key is pressed in a field of three lines that holds "One"
- **THEN** `onSubmit` is called once, the field still holds "One", and the session reports `Ended` after the next frame

### Requirement: An attached keyboard walks the lines Photon drew

With a keyboard attached to a phone, the up and the down arrow, Home and End in a field of several lines SHALL be the host's,
which knows where its lines are, and SHALL NOT be read by the platform's own text view. In a composition, and with ⌥ on an
iPhone, they SHALL stay the platform's.

#### Scenario: Two lines up on an iPhone

- **WHEN** the caret stands at the end of the twelfth line and the up arrow of an attached keyboard is pressed twice
- **THEN** the caret stands on the tenth line, at the column it had

### Requirement: The keyboard hears that a field took more lines

A field that grows from one line to several, or back, while it is edited SHALL start the keyboard over, whose key for one line
submits and for several writes a line.

#### Scenario: A summary that takes three lines once it is long

- **WHEN** a field of one line is given three while its keyboard is open
- **THEN** the session reports `Retargeted` after the next frame, and nothing after it

### Requirement: What is typed quickly on iOS stays typed

The iOS shell SHALL refuse a correction that would only take back words typed after the one it corrects: an edit that ends at the
caret, with nothing selected and no composition, whose replacement is what the text it replaces already begins with, followed there
by a space and more words. Every other edit up to the caret SHALL stay the keyboard's. When a touch moves the caret to a field, the
shell SHALL move the keyboard to that field without waiting for the next frame, and SHALL leave the closing of the keyboard to the
frame. The letters the keyboard still held when the caret left a field SHALL reach that field, before the next frame is drawn and,
when a finger lifts first, before what the touch does. What the keyboard types while the shell writes a field's state into its
text view SHALL reach that field, at its caret.

#### Scenario: A sentence typed as the keyboard opens

- **WHEN** a field is tapped and "One line and then some more. " is typed at once, and iOS, having corrected "One" to "one", asks to
  put "one" over "one line"
- **THEN** the edit is refused, and the field ends with every word that was typed

#### Scenario: A correction of the word being typed

- **WHEN** iOS asks to put "the" over "teh", or "someone" over "some one"
- **THEN** the correction is made

#### Scenario: A selection replaced

- **WHEN** "one line" is selected and "one" is put in its place
- **THEN** the field holds "one"

#### Scenario: Another field tapped while the app is slow to draw

- **WHEN** a second field is tapped and letters are typed before the next frame
- **THEN** the second field holds them, and the first holds what it held

#### Scenario: Letters typed just before the tap

- **WHEN** "abcdef" is typed in a field while the app is slow to draw, and another field is tapped before iOS handed over "def"
- **THEN** the first field holds "abcdef", and the second holds none of it

#### Scenario: A finger that stays down while a frame is drawn

- **WHEN** the same is typed, and a frame is drawn after the finger landed on a field of one line and before it lifts
- **THEN** the first field holds "abcdef", and the second holds none of it

#### Scenario: The app rewrites what is typed

- **WHEN** the app answers "abc" with "ABC", and "de" is typed while the shell shows it
- **THEN** the app is handed "ABCde"

### Requirement: What is typed around a tap on Android reaches its field

While a keyboard is connected to something being edited, the Android shell SHALL answer a finger that lands or lifts after every
edit the keyboard sent before that moment, and before every edit it sent after it. When a touch moves the caret to a field, what the
keyboard types until it hears of that field SHALL be typed there, at its caret, and a change the keyboard makes to what it typed
since the touch SHALL be made there too. When that typing rewrote a composition the touch cut, the characters that stand where the
composition stood SHALL be the first field's, and what follows them the other's. An edit that changes what the keyboard had before
the touch SHALL change neither field, and SHALL start the keyboard over.

The shell SHALL start the keyboard over on the field pressed without waiting for a frame. When the touch was answered more than 50 ms
after it was made, or the keyboard typed since, and the field takes ordinary text of the same kind and hides none of it, the shell
SHALL wait until nothing was typed for 400 ms. The closing of the keyboard SHALL stay with the frame.

#### Scenario: Letters typed just before the tap

- **WHEN** "abcdef" is typed in a field while the app is slow to draw, and another field is tapped before the app read "bcdef"
- **THEN** the first field holds "abcdef", and the second holds none of it

#### Scenario: Letters typed just after the tap

- **WHEN** the other field is tapped and "second" is typed at once, the app still drawing
- **THEN** the second field holds "second", and the first holds what it held

#### Scenario: Typing that goes on while the keyboard would start over

- **WHEN** a tap on another field is answered 600 ms late, and the letters of "second" go on arriving after that
- **THEN** the second field holds "second", and the keyboard starts over on it once the typing pauses

#### Scenario: A password field pressed late

- **WHEN** a tap on a field that hides what is typed is answered 600 ms late
- **THEN** the keyboard starts over on it as soon as what it had typed is read

#### Scenario: A finger that stays down while a frame is drawn

- **WHEN** the same is typed, and a frame is drawn after the finger landed on a field of one line and before it lifts
- **THEN** each field holds what was typed in it

#### Scenario: A composition cut by the tap

- **WHEN** "かｎ" is being composed in a field, another field is tapped, and the keyboard's composition becomes "かなか"
- **THEN** the first field holds "かな" and the second "か"

#### Scenario: Two fields tapped while a frame is drawn

- **WHEN** a second field is tapped and "ab" is typed, and a third is tapped and "cd" is typed, all in one frame
- **THEN** the second field holds "ab" and the third holds "cd"

#### Scenario: Another place in the same field

- **WHEN** "abcdef" is typed in a field, the start of it is tapped and "xy" is typed, all in one frame
- **THEN** the field holds "xyabcdef"

#### Scenario: A button that sends what was typed

- **WHEN** "abcdef" is typed in a field while the app is slow to draw, and a button that sends the field's text is tapped
- **THEN** the button's handler reads "abcdef"

#### Scenario: The field that was left, tapped again

- **WHEN** another field is tapped and "ab" is typed, and the first is tapped and "cd" is typed, all in one frame
- **THEN** the other field holds "ab", and the first holds what it held with "cd" typed at its caret
