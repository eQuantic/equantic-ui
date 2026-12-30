## MODIFIED Requirements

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

## ADDED Requirements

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
