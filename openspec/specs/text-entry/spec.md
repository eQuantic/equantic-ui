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
its kind's `inputmode` and no `autocomplete`. The server's lowering and the browser's SHALL be the same element. A
multi-line entry SHALL take no kind's attributes.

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
was before it could take several. On the web Enter SHALL write a line in a field of several.

#### Scenario: A message of four lines

- **WHEN** `TextInput(message, SetMessage, "Message", lines: 4)` is drawn beside a field of one line of the same size
- **THEN** its box is three lines of its text taller, on the web and on Photon

#### Scenario: What stands beside the text

- **WHEN** a field of four lines has a leading glyph, a prefix and a trailing button
- **THEN** the middle of each is the middle of the first line, which is where the middle of a field of one line is

#### Scenario: Typing past its lines

- **WHEN** nine lines are typed, with Enter between them, in a field of four in a browser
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
