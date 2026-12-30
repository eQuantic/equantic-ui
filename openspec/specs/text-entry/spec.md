# text-entry Specification

## Purpose
How a text entry behaves as it takes the keyboard: an autofocused entry puts its caret at the end of the text it holds, on the web as on Photon.

## Requirements

### Requirement: An autofocused entry puts its caret at the end

A text field that takes the keyboard by its `autofocus`, or by a `RequestFocus()` before the person was ever in it, SHALL
have its caret at the end of the text it holds, on the web as on Photon, as Flutter's `TextField` does. A field the
person was in SHALL get the keyboard back in the browser with the caret and the selection it had.

#### Scenario: A field that opens holding a prefix

- **WHEN** a `Focus(autofocus: true)` around an entry holding `:` is mounted and `12` typed
- **THEN** it holds `:12`

#### Scenario: A field asked for by name

- **WHEN** a button's press calls `RequestFocus()` on the node of a field holding `ab`, never focused before, and `c` is
  typed
- **THEN** the field holds `abc`, on the web and on Photon

#### Scenario: A field the server's page focused

- **WHEN** a page rendered by the server holds a `TextInput` with `autofocus` holding `ab`, and its scripts have run
- **THEN** the field had the focus as the page was parsed, and its caret is at the end of `ab`

#### Scenario: A field left and asked for again

- **WHEN** a person leaves a field holding `abcd` with the caret after `ab`, and a press calls `RequestFocus()` on its
  node in a browser
- **THEN** the caret is after `ab`

### Requirement: A field with a page behind it shows what the page holds

On the web, after a render, a `TextEntry` with an `onChanged` SHALL show the value the page holds,
whatever the person typed and whether or not the value the page holds changed since the last render, on
a single-line field and on a multiline one. A `TextEntry` with no `onChanged` SHALL keep what the person
typed.

#### Scenario: A reset in the same render as the typing

- **WHEN** a field's text is typed and the page resets its value to `""` before the next frame
- **THEN** the field shows nothing after the render

#### Scenario: A multiline reset

- **WHEN** a field of three lines is typed in, a frame passes, and the page resets its value to `""`
- **THEN** the field shows nothing after the render

#### Scenario: A field with no page behind it

- **WHEN** a field with no `onChanged` is typed in and its page renders again
- **THEN** the field keeps what was typed

### Requirement: A Photon field keeps what was typed until the page builds it

On Photon, a `TextEntry` SHALL show what was typed into it until the page builds it again, and then
SHALL show the value the page hands it, whether or not that value changed since the page last built
it. Its measure, its paint, what it tells assistive technology, its caret and selection, and the
editing value a phone's keyboard reads SHALL all read that one text. A field drawn at another field's
place SHALL start from its own value.

#### Scenario: A handler that ignores the key

- **WHEN** a field's handler neither keeps the key nor calls `SetState`, and `a` is typed into it
- **THEN** the field shows `a`, and no component builds in the frame after the key

#### Scenario: A handler that keeps the value without saying so

- **WHEN** a form keeps its field's value without `SetState`, `a` and then `b` are typed, and the form
  later builds for another reason
- **THEN** the field shows `ab` after the keys and after the form builds

#### Scenario: A field component's own rebuild

- **WHEN** a form keeps its field's value without `SetState` through a `TextInput`, `ab` is typed, and the
  focus leaves the field, so the `TextInput` builds again on its own
- **THEN** the field shows `ab`

#### Scenario: A handler that rejects the key

- **WHEN** a field holding `ab` is typed `!` into, and its handler calls `SetState` keeping `ab`
- **THEN** the field shows `ab` after the frame

#### Scenario: A formatter

- **WHEN** `abc` is typed into a field whose handler calls `SetState` with the text upper-cased
- **THEN** the field shows `ABC`

#### Scenario: A reset in the same frame as the typing

- **WHEN** `123` is typed into a field whose page held `""`, and before the next frame the page calls
  `SetState` to hold `""` again
- **THEN** the field shows nothing after the frame

#### Scenario: Everything that reads the field reads what was typed

- **WHEN** `ab` is typed into a field whose handler calls no `SetState`
- **THEN** the frame draws `ab`, assistive technology reads `ab`, the caret sits after `b`, and a
  phone's keyboard reads `ab` as the field's editing value

#### Scenario: Another field at the same place

- **WHEN** a field holding typed text leaves the tree and another field is drawn at its place
- **THEN** the new field shows its own value

### Requirement: An entry may select its text as it takes the keyboard

A `TextEntry` with `SelectOnFocus` SHALL select all of its text whenever it takes the keyboard, autofocused or
not, on the web as on Photon, so that what is typed first replaces it. In a browser, a single-line entry SHALL select
all of its text when Tab or Shift+Tab lands on it, whether it says so or not, as the browser's own Tab does, and a
multi-line one SHALL keep its caret.

#### Scenario: A rename field

- **WHEN** a `Focus(autofocus: true)` around an entry with `SelectOnFocus` holding `App.cs` is mounted and `Main.cs` typed
- **THEN** it holds `Main.cs`

#### Scenario: Tab onto a field in a browser

- **WHEN** a page holds a button and a `TextInput` holding `ab`, the button has the focus, and Tab and then `c` are
  pressed in Chromium and in Firefox
- **THEN** the field holds `c`

### Requirement: A text entry says what kind of value it takes

A `TextEntry` SHALL take a `Kind`, a `TextEntryKind` of `Text` (the default), `Email`, `Phone`, `Url`,
`Number`, `Decimal`, `SignedNumber` or `SignedDecimal`. On the web, a single-line entry SHALL lower to the input
that opens each kind's keyboard and offers its autofill: `Email` to `type="text"`, `inputmode="email"` and
`autocomplete="email"`; `Phone` to `type="tel"`, `inputmode="tel"` and `autocomplete="tel"`; `Url` to `type="text"`,
`inputmode="url"` and `autocomplete="url"`; `Number` to `type="text"` and `inputmode="numeric"`;
`Decimal` to `type="text"` and `inputmode="decimal"`; `SignedNumber` and `SignedDecimal` to `type="text"` and
`inputmode="text"`, the text keyboard, whose numbers page has the minus, since neither the digits pad nor the
decimal pad an iPhone opens for `numeric` and `decimal` has one. Every kind but `Text` SHALL say
`spellcheck="false"`, `autocapitalize="none"` and `autocorrect="off"`, since Safari autocorrects, and offers words
over the keyboard, until it reads `off`. An obscured entry SHALL stay `type="password"`, with
its kind's `inputmode`, and its kind SHALL imply no `autocomplete`. The server's lowering and the browser's SHALL be the
same element. A multi-line entry SHALL take no kind's attributes. An entry that names its own autofill SHALL say that one
in place of its kind's.

#### Scenario: An e-mail field

- **WHEN** an entry of kind `Email` is lowered on the server and in the browser
- **THEN** both are an `input` with `type="text"`, `inputmode="email"`, `autocomplete="email"`,
  `spellcheck="false"`, `autocapitalize="none"` and `autocorrect="off"`

#### Scenario: A PIN

- **WHEN** an obscured entry of kind `Number` is lowered
- **THEN** it is `type="password"` with `inputmode="numeric"`

#### Scenario: A signed decimal

- **WHEN** an entry of kind `SignedDecimal` is lowered on the server and in the browser
- **THEN** both are an `input` with `type="text"`, `inputmode="text"`, no `autocomplete`, `spellcheck="false"`,
  `autocapitalize="none"` and `autocorrect="off"`

#### Scenario: Every kind says its keyboard

- **WHEN** an entry of each kind of the enum but `Text` is lowered
- **THEN** each carries an `inputmode`

#### Scenario: The caret of an autofocused e-mail field

- **WHEN** an autofocused entry of kind `Email` holding `a@b` is mounted in a browser
- **THEN** its caret is at the end of `a@b` and nothing throws

#### Scenario: No word suggestions over a signed field

- **WHEN** a signed field takes the keyboard in Safari on an iPhone
- **THEN** the text keyboard opens with no word suggestions over it

### Requirement: A field may leave its label out of the drawing

A `TextInput`, a `DatePicker` or a `DateTimePicker` (its date's field) with `LabelHidden` SHALL draw no
label above its field, and the field SHALL still be named by the label for assistive technology. A page
that draws it again with `LabelHidden` changed SHALL see the change.

#### Scenario: A form that draws its own label

- **WHEN** a form draws `Text("Delivery day")` above a `DatePicker` labelled "Delivery day" with
  `LabelHidden`
- **THEN** one static text named "Delivery day" is drawn, and the field is named "Delivery day"

#### Scenario: Hidden on a redraw

- **WHEN** the form starts drawing its own label and hands the picker `LabelHidden` on the next drawing
- **THEN** the picker's label leaves the drawing

### Requirement: A text entry carries a formatter, and the input family hands it on

A `TextEntry` SHALL carry a `Formatter`, an `ITextInputFormatter` that answers each `TextEdit` (the range it
replaces, the text, and whether it was typed, pasted, or deleted backward or forward) and each `TextCommand` (undo,
redo, the overwrite toggle) with a `TextEditingValue`, and says whether the field takes prose, whether it
overwrites, and which characters are its own. `TextInput` and `FormInput` SHALL take a `formatter` and hand it to
their entry, across a parent's rebuilds.

#### Scenario: A rebuild keeps the formatter

- **WHEN** a parent builds a `TextInput` with a formatter, then builds it again with a second formatter
- **THEN** the entry carries the first one after the first build and the second one after the second

### Requirement: An entry forgets a press when the keyboard leaves it

An entry that selects its text as it takes the keyboard SHALL forget a press when the focus leaves it, so the keyboard
bringing the focus back selects all, whatever was pressed while it held the focus. It SHALL tell the page the focus left
only when the page asked to hear it.

#### Scenario: Tab returns after a press made while focused

- **WHEN** an entry that selects on focus is pressed while it holds the focus, the focus leaves, and Tab brings it back
- **THEN** the entry selects all its text

### Requirement: An entry takes its ink, its type and its caret from the box it is in

A `TextEntry` that states no role SHALL be drawn in the foreground and the type the nearest box around it hands
down, as a `Text` is, and in `TypeRole.BodyL` when none is handed down. Its caret SHALL be drawn in the
`ContentStyle.Caret` handed down, and in the colour it had when none is. A state's diff that changes the foreground
or the type SHALL change the entry's as it changes a text's.

#### Scenario: An entry in a part

- **WHEN** a `TextEntry("Ada")` sits in a box with `Foreground = ink` and
  `Content = new ContentStyle { Type = new TypeStyle(16f, 24f, FontWeight.Regular), Caret = accent }`
- **THEN** both targets draw "Ada" in `ink` at 16 on 24, and the caret in `accent`

#### Scenario: An entry that states its role

- **WHEN** the entry is `TextEntry("Ada", role: TypeRole.BodyM)` in the same box
- **THEN** it is drawn in `BodyM`

### Requirement: A field of the catalog says its ink and its type

A component of the catalog that draws an entry on a surface of its own SHALL state the ink of that surface and the role
of the entry, so the text typed in it is drawn in the theme's `TextPrimary` and at the field's own size wherever the app
puts the component, on the web and on Photon.

#### Scenario: A field in a section of another ink and another type

- **WHEN** a `TextInput`, a `SearchField`, a field built on one of them, a node being renamed in a `TreeView`, or the
  find bar or the go-to of a `CodeEditor` sits in a box with a `Foreground` and a `Content.Type` of its own
- **THEN** the text typed in it is drawn as it is outside that box, in `TextPrimary` and in the field's role

### Requirement: A field may draw its entry's placeholder itself

A `TextEntry` whose `DrawsPlaceholder` is false SHALL draw no placeholder and SHALL still announce its `Placeholder`
to assistive technology as its placeholder, on the web and on Photon.

#### Scenario: A placeholder drawn as a part

- **WHEN** a field holds `TextEntry("", placeholder: "name@example.com", drawsPlaceholder: false)` and draws the same
  words in a box of its own over the entry
- **THEN** the words are drawn once, and the entry's accessible placeholder is "name@example.com" on both targets

### Requirement: A field says its placeholder beside its name

A field with a label SHALL be named by the label and SHALL say its placeholder as a placeholder, in its platform's own
property. A field with no label SHALL be named by its placeholder, and the words SHALL be said once.

#### Scenario: A labelled field with a placeholder

- **WHEN** a Photon field is `TextEntry("", label: "Email", placeholder: "name@example.com")`
- **THEN** its node is named "Email" and carries "name@example.com" as its placeholder

#### Scenario: A field with no label

- **WHEN** a Photon field is `TextEntry("", placeholder: "Search")`
- **THEN** its node is named "Search" and carries no placeholder

### Requirement: An entry may be read and not changed

A `TextEntry` whose `ReadOnly` is true SHALL keep its text selectable and reachable by the keyboard, SHALL refuse
every edit, and SHALL say it is read-only to assistive technology on the web, on Windows and on Android. macOS and
iOS have no property for it.

#### Scenario: Typing into a read-only entry

- **WHEN** a person focuses `TextEntry("Ada", readOnly: true)`, selects its text and types a letter
- **THEN** the text is selected, the entry still holds "Ada", and its handler is not called

### Requirement: A text field takes its focus from a node

`TextInput`, `FormInput`, `NumberInput`, `MoneyInput`, `DatePicker` and `SearchField` SHALL take a `focusNode` and an
`autofocus`, and SHALL have a node of their own when given none. The node SHALL ask for the field, answer whether it has
the keyboard and tell when that changes, on the web and on Photon alike. A `DateTimePicker` SHALL take the same two for
its date and its time together: a request lands in the date. A disabled field SHALL be no stop: Tab goes past
it, a `RequestFocus()` on its node moves nothing, and enabling it makes it one again. `TextEntry` SHALL say nothing about
the focus: a `Focus` around it does.

#### Scenario: From one field to the next by name

- **WHEN** a form holds the nodes of two fields, and submitting the first calls `RequestFocus()` on the second's
- **THEN** the second field has the keyboard, its node answers `HasFocus` and the first's does not, on the web and on
  Photon

#### Scenario: A disabled field

- **WHEN** a disabled `TextInput` stands between two buttons, and Tab is pressed on the first
- **THEN** the second button has the focus, on the web and on Photon

#### Scenario: A field that is enabled again

- **WHEN** that field is enabled and `RequestFocus()` is called on its node
- **THEN** the field has the keyboard

### Requirement: A described field takes its lines

`TextInput` and `FormInput` SHALL take `lines`, 1 by default, and hand it to their entry. With more than one, the field's box
SHALL be as tall as a field of one line of the same size and the lines after its first, whatever it holds and whether or not it
has the focus, and what goes past its lines SHALL scroll. Its first line SHALL stand at the height a field of one line has its
text, and `leading`, `prefix`, `suffix` and `trailing` SHALL each be centred on it. A field of one line SHALL be written as it
was before it could take several.

#### Scenario: A message of four lines

- **WHEN** `TextInput(message, SetMessage, "Message", lines: 4)` is drawn beside a field of one line of the same size
- **THEN** its box is three lines of its text taller, on the web and on Photon

#### Scenario: What stands beside the text

- **WHEN** a field of four lines has a leading glyph, a prefix and a trailing button
- **THEN** the middle of each is the middle of the first line, which is where the middle of a field of one line is

#### Scenario: Typing past its lines

- **WHEN** nine lines are typed, with Enter between them, in a field of four, in a browser and on Photon
- **THEN** it holds the nine, its box has not moved nor grown, and its last line is in view

### Requirement: A field of several lines is refused where it cannot be drawn

`TextInput` SHALL throw when it is made with fewer than one line, and when it is made with several and `obscure`, since no target
hides what is typed in several.

#### Scenario: A password of two lines

- **WHEN** `TextInput(password, SetPassword, "Password", obscure: true, lines: 2)` is made
- **THEN** it throws an `ArgumentException` that names `lines` and says why

### Requirement: The server's page keeps the first line break of a text

The server's HTML of a `textarea` or a `pre` whose content starts with a line break SHALL hold one more, the one a parser drops,
so that what the page shows before any script runs is what the node holds.

#### Scenario: A reply above a quotation

- **WHEN** a field of three lines holds an empty line and then the quoted text, and the page is read with no script
- **THEN** the field's value starts with the empty line

### Requirement: An entry of several lines draws its text on them

A `TextEntry` whose `lines` is more than one SHALL draw its text wrapped to its width, with its line breaks, on the web and on
Photon, and a text that ends in a break SHALL have an empty line after it. Its height SHALL be its `lines`, whatever it holds.
What goes past it SHALL scroll inside it and be drawn nowhere else, and SHALL scroll by the least that shows the caret's line
when the caret or the text moves, and not otherwise. On Photon an entry that hides what is typed SHALL draw one line.

#### Scenario: A text with a break

- **WHEN** a field of four lines holds "One", an empty line and a text longer than its width
- **THEN** the text's lines are drawn one under the other, the third and the fourth holding the long one

#### Scenario: Typing past the lines

- **WHEN** six lines are typed in a field of four
- **THEN** the last four are drawn, the caret on the last one

#### Scenario: Reading away from the caret

- **WHEN** a person scrolls the field away from the caret with the wheel, and nothing is typed
- **THEN** the field stays where it was scrolled, and the next letter typed brings the caret's line back

#### Scenario: A screen reader

- **WHEN** a field holds "One", an empty line and "two"
- **THEN** assistive technology is told the value with its two breaks

### Requirement: Enter writes a line where there are several, and the chord submits

In an entry of several lines Enter SHALL write a line break in place of the selection and SHALL NOT call `onSubmit`. Enter with
Ctrl, or ⌘ on a Mac, SHALL call `onSubmit` where there is one, and SHALL change nothing in the text either way. A paste, a phone's
own included, SHALL keep its line breaks, each as one line feed. In an entry of one line Enter SHALL call `onSubmit`, and a paste SHALL be one line. The same keys on the same entry
SHALL leave the same value on the web and on Photon.

#### Scenario: A message with an onSubmit

- **WHEN** "One", Enter and "two" are typed in a field of several lines with an `onSubmit`, and then Ctrl+Enter
- **THEN** it holds "One\ntwo", and `onSubmit` was called once, on the web and on Photon

#### Scenario: A paste of three lines

- **WHEN** a text of three lines that ends each with a carriage return and a line feed is pasted in a field of several lines on
  Photon
- **THEN** the field holds three lines, each ended by one line feed

### Requirement: The caret moves by the lines of its entry

In an entry of several lines the up and the down arrow SHALL move the caret to the line above or below, at the column the walk
began in, whatever the length of the lines between. Home and End SHALL go to the ends of the line the caret is on, whether a
break or the width ends it. With Shift each SHALL extend the selection. On Photon the up arrow on the first line SHALL lead to
the start of the text and the down arrow on the last to its end, and Home and End with Ctrl, or ⌘ on a Mac, to the ends of the
text. End on a line the width ended SHALL leave the caret drawn on that line.

#### Scenario: A short line between two long ones

- **WHEN** the caret stands after the third letter of the third line, the second line has one letter, and the up arrow is pressed
  twice
- **THEN** the caret stands after the third letter of the first line

#### Scenario: The end of a wrapped line

- **WHEN** End is pressed on Photon on a line that the width ended
- **THEN** the caret is drawn at the end of that line, and a second End leaves it there

### Requirement: A press in an entry of several lines finds its line

A press in an entry of several lines SHALL put the caret on the line under it, at the boundary between two characters nearest to
it, wherever the entry is scrolled. Under the last line it SHALL be on the last line. A drag of a mouse or a pen SHALL select
from the press to where it goes, over the lines between.

#### Scenario: A press on a scrolled field

- **WHEN** a field of four lines is scrolled down by two, and its second visible line is pressed past its end
- **THEN** the caret stands at the end of the text's fourth line, and the field does not scroll

### Requirement: The marks of an entry stand on the lines they cover

On Photon the selection and the underline of a composition SHALL be drawn on each line they cover, a selected line break as a
short mark after the end of its line, and the caret SHALL be drawn on its own line. The rectangle an input method reads for the
caret SHALL be that line's, where the entry is scrolled.

#### Scenario: A selection over an empty line

- **WHEN** the selection goes from the first line, over an empty one, into the third
- **THEN** each of the three has a band, and the empty line's is not empty

#### Scenario: A composition that wraps

- **WHEN** a composition is too long for what is left of its line
- **THEN** it is drawn on two lines, underlined on both, and the candidates open at the second

### Requirement: A field names what it is to be filled with

A `TextEntry`, a `TextInput` and a `FormInput` SHALL take an `Autofill`: a name and its parts, an organization, a job title, an
e-mail address, a telephone, a web address, a username, a saved and a new password, a one-time code, a street address, its two
lines, a city, a region, a postal code, a country, a payment card's name, number, expiry and security code, a birthday, or
`None`. The entry SHALL hold what it was given, or what its kind implies when it was given nothing (`Email`, `Phone` and
`Url`), and null when neither says. A kind SHALL imply nothing in an entry that is obscured or of several lines, and what
is named SHALL stand in both.

On the web an entry that holds one SHALL say `autocomplete` with HTML's word for it, on a `<textarea>` too, and `None` SHALL be
`off`. An entry that holds none SHALL say no `autocomplete`. It SHALL change nothing else of the element: the keyboard and the
spelling stay the kind's. The server's lowering and the browser's SHALL be the same.

#### Scenario: A name

- **WHEN** `TextInput(name, onName, "Name", autofill: Autofill.Name)` is lowered on the server and in the browser
- **THEN** both inputs say `autocomplete="name"`

#### Scenario: Every value has a word

- **WHEN** an entry is lowered with each value of the enum
- **THEN** each says its own `autocomplete`, and every other attribute is the one it has with none

#### Scenario: What is named wins over the kind

- **WHEN** an entry of kind `Email` names `Username`, and another names `None`
- **THEN** the first says `autocomplete="username"` with `inputmode="email"`, and the second `autocomplete="off"`

#### Scenario: A saved password

- **WHEN** an obscured entry names `CurrentPassword`
- **THEN** it is `type="password"` with `autocomplete="current-password"`

#### Scenario: An address of several lines

- **WHEN** an entry of three lines names `StreetAddress`
- **THEN** its `<textarea>` says `autocomplete="street-address"`, and no `inputmode`

### Requirement: The line being edited is drawn whole on Photon

While an entry of one line holds the caret, the realizer SHALL ask the platform's text service for its text with no width to
wrap at, `float.PositiveInfinity`, the contract's own word for it, and the field SHALL be a window onto it that follows the
caret. So SHALL each line of an entry of several, which is broken before it is drawn. The text SHALL never be cut with an ellipsis while it is edited, on any target and any processor. An entry at rest SHALL
be cut at its own width.

#### Scenario: Typing on an x64 Android

- **WHEN** a person types `ada` in a field on an emulator whose processor is an x64
- **THEN** the field draws `ada`, as it does on an ARM one

#### Scenario: The same field at rest

- **WHEN** the keyboard leaves a field whose text is wider than its box
- **THEN** the text is cut at the box's width
