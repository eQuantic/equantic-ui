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
