## MODIFIED Requirements

### Requirement: A money input writes an amount as the culture writes it

A `MoneyInput` SHALL take an amount in minor units and a `Currency`, and SHALL show it as the culture
writes a number with the currency's minor digits, grouped (`N`). What is typed SHALL stay as typed
until the field is left, and taking the focus SHALL rewrite nothing, so the caret stays where it was put. The currency's symbol SHALL be the field's prefix where the culture's
`CurrencyPositivePattern` puts the symbol first (0 and 2) and its suffix where it puts it last (1 and 3).
The entry SHALL be of kind `Decimal` when `Min` is zero or more, and of kind `SignedDecimal` otherwise, a `Min`
below zero or none, since such a field hands on a negative amount.

#### Scenario: Euros in Portugal and in English

- **WHEN** a `MoneyInput` holding 123450 cents of `Currency.Euro` rests, in pt-PT and in en
- **THEN** pt-PT shows `1 234,50` with the suffix `€`, and en shows `1,234.50` with the prefix `€`

#### Scenario: Taking the focus

- **WHEN** the same field takes the keyboard in pt-PT, `1234,5` is typed, and the field is left
- **THEN** it shows `1 234,50` on focus, `1234,5` while typed, and `1 234,50` again

#### Scenario: A currency with no minor unit

- **WHEN** a `MoneyInput` holds 1235 of `Currency.Yen` in en
- **THEN** it shows `1,235`

#### Scenario: An adjustment below zero

- **WHEN** a euro field whose `Min` is -100000 takes the keyboard in pt-PT and `-0,5` is typed
- **THEN** its entry is of kind `SignedDecimal`, the web opens `inputmode="text"`, and it hands on -50; a field whose
  `Min` is 0 or 500 keeps `Decimal`

#### Scenario: A balance with no minimum

- **WHEN** a euro field with no `Min`, and one whose only bound is a `Max` of -1, take the keyboard in pt-PT, and
  `-12,5` is typed into the first
- **THEN** both entries are of kind `SignedDecimal`, and the first hands on -1250


### Requirement: A number input takes a whole number with its unit

A `NumberInput` SHALL take a whole number and a unit, show the number as the culture writes it with
the unit as its suffix, grouped, read what is typed in the culture with a
sign and no group separator, open the digits keypad (kind `Number`) when `Min` is zero or more, and a keyboard with
the minus (kind `SignedNumber`) otherwise, a `Min` below zero or none, hand
`OnChanged` a number inside `Min` and `Max` and null for an emptied field, and say when what is typed is
no whole number or is outside the range.

#### Scenario: Days

- **WHEN** a `NumberInput` with the unit `dias`, `Min` 1 and `Max` 30 is typed `45`, then `3`
- **THEN** `45` is not handed on and the field is invalid, then 3 is handed on

#### Scenario: No group separator

- **WHEN** `2,5` is typed into a `NumberInput` in en
- **THEN** nothing is handed on, and the field is invalid; in .NET's `AllowThousands` it was twenty-five

#### Scenario: A temperature below zero

- **WHEN** a `NumberInput` with the unit `°C`, `Min` -10 and `Max` 40 is typed `-5`, then `-15`
- **THEN** its entry is of kind `SignedNumber`, -5 is handed on, and `-15` is not handed on and the field is invalid;
  a `NumberInput` whose `Min` is 0, and one whose `Min` is 1, keep `Number`

#### Scenario: A number with no minimum

- **WHEN** a `NumberInput` with no `Min`, and one whose only bound is a `Max` of -1, take the keyboard, and `-3` is
  typed into the first
- **THEN** both entries are of kind `SignedNumber`, and the first hands on -3
