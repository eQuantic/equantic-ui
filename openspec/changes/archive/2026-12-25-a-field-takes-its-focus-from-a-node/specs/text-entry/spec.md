## MODIFIED Requirements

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

## ADDED Requirements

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
