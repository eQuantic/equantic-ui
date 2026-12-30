# hydration-contract

## ADDED Requirements

### Requirement: What a person did before the page was live is told to the page

Once a page it hydrated is mounted, the runtime SHALL tell it of each field a person used before that, in the order of the document, with the
events the browser sends for the same change: `input`, and `change` for a field the person is done with. A field that is typed in and still has
the focus SHALL be told by `input` alone, as a browser says nothing else of it until the focus leaves. A range, a date and a colour SHALL say both
with the focus too, as the browser did at each step. Of a group of radios only the picked one SHALL be told. The
handlers SHALL run after the page's `OnMount` and before its next render, which SHALL then draw what the person did.

A field was used when what it holds, its tick or its picks are not what its markup alone makes. A field whose value the browser writes by
itself, and one nobody touched, SHALL tell nothing.

Where the client draws a part of the page in the server's place, a field of it SHALL take what a person did with the one it replaces, and the
focus with its caret and selection. A field SHALL be taken for another's successor by its tag, its type and what names it, the value of a box
or a radio included, and one that is not told apart SHALL take nothing. An option SHALL be picked by its value, and a list without an option
that was picked SHALL take nothing.

#### Scenario: A form filled in on a slow connection

- **WHEN** a person types "Ada Lovelace" in a served field, the page's module arrives, and a press on another control renders the page
- **THEN** the field's `onChanged` was called once with "Ada Lovelace", and the field still shows it

#### Scenario: A box and a list of the browser's own

- **WHEN** a person ticks a served `input` of type `checkbox` and picks an option of a served `select` before the page is live
- **THEN** each says `input` and `change` once the page is mounted, and holds what the person chose

#### Scenario: A page that fills the field as it mounts

- **WHEN** a person typed "Ada" in a field and the page's `OnMount` writes "Grace" in the state behind it
- **THEN** the page holds "Ada"

#### Scenario: A range nobody moved

- **WHEN** the server wrote a range from 0 to 10 with no value, which the browser draws at 5
- **THEN** the page is told nothing of it

#### Scenario: A range that was moved and still has the focus

- **WHEN** a person moved a served range to 8 and did nothing after it before the page was live
- **THEN** it says `input` and `change` once the page is mounted

#### Scenario: A field in a part the server could not measure

- **WHEN** a person is typing "Ring" in a field of a part built on the width of its words, and the client draws that part again
- **THEN** the field drawn there holds "Ring" and the focus, what is typed next follows it, and `onChanged` was called with "Ring"

#### Scenario: A list whose options moved

- **WHEN** a person picked Brazil in a list of Portugal and Brazil, and the client draws the list with France first
- **THEN** Brazil is picked in the list drawn, and the page is told of it

#### Scenario: Fields that cannot be told apart

- **WHEN** a part held two fields labelled "Quantity", the second with "12" typed in it, and the client draws three
- **THEN** none of the three takes the "12"
