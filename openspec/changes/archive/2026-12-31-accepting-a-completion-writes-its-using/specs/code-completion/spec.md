## ADDED Requirements

### Requirement: An entry writes away from the caret as well

An entry SHALL carry any number of edits away from the caret, handed with the list or when it is resolved, each in the document as
it stood when its provider was asked and carried through what was typed since, what is typed right at one not being in it. An
insertion that stood at the caret, with no word before it when the provider was asked, SHALL go before what is typed there since.
Accepting the entry SHALL write them and what it writes at the caret as one undo step, once however many carets there are, and SHALL
leave every caret where the entry leaves it. The caret's line SHALL stay at its height in the view, and what is folded SHALL stay
folded. Edits that overlap each other or what the entry replaces, or that stand outside the document, SHALL be said to be the
provider's failure, and nothing of the entry SHALL be written. A document of one line SHALL take them without their line breaks, and
none of them with an entry whose own text breaks a line, which it refuses.

#### Scenario: An import at the top of the file

- **WHEN** `Regex`, with an insertion of `using System.Text.RegularExpressions;` on the second line, is accepted on the tenth
- **THEN** the eleventh line holds `Regex` with the caret after it, the second holds the `using`, and one undo gives back the word
  typed and takes the `using` away

#### Scenario: Two carets

- **WHEN** it is accepted with a caret at each of two words
- **THEN** both words are replaced and the `using` is written once

#### Scenario: Two carets in what one entry replaces

- **WHEN** it is accepted at two carets so near that the entry at one takes the text of the other
- **THEN** each caret stands where it does for an entry that writes nothing above, a line below

#### Scenario: A snippet with an import

- **WHEN** the entry holds a snippet with two stops
- **THEN** its session starts at the first stop, below the line written above it, and Tab goes to the second

#### Scenario: Letters typed before it is accepted

- **WHEN** a list is asked for after `R` on the first line, with an insertion at that line's start, and `egex` is typed before Enter
- **THEN** the insertion goes before the word, whole

#### Scenario: A list opened before the name

- **WHEN** a list is asked for on the empty line after the `using`s, with an insertion at that line's start, and `Regex` is typed before
  Enter
- **THEN** the insertion goes before the word, whole

#### Scenario: An empty file

- **WHEN** the entry is accepted with nothing before the caret, and its insertion stands at the caret too
- **THEN** the insertion goes before what the entry writes, with the caret after both

#### Scenario: Imports folded away

- **WHEN** the `using` goes among usings that are folded
- **THEN** they stay folded, and unfolded they show it

#### Scenario: A view scrolled down

- **WHEN** a line is written above a caret whose line is in the middle of the view
- **THEN** the caret's line is where it was on the screen

#### Scenario: An edit over the word itself

- **WHEN** a provider answers an additional edit over the word the entry replaces
- **THEN** the session raises the failure, and the text is as it was

## MODIFIED Requirements

### Requirement: One entry is listed once

Offers of one label and one inserted text SHALL be listed once, as the first provider's copy that
matches the word, so that a copy that does not match hides none that does. An offer is the entry it was
answered as, whatever its provider resolves it to. An offer that inserts a
snippet SHALL be another entry than one that inserts text, whatever the text reads. Two offers of one answer
SHALL be two entries, whatever they are called and insert: a provider that offers a name twice means two things
by it, and what tells them apart is what it says beside each. The one selected SHALL stay selected when its provider
answers again, and SHALL NOT become the other of its name.

#### Scenario: Two providers offering Column

- **WHEN** the first provider's `Column` filters by `zzz`, the second's by its label, and `Col` is typed
- **THEN** `Column` is listed once, the second provider's

#### Scenario: A snippet named like a keyword

- **WHEN** an editor is given the keywords and a snippet named `for`, and `for` is typed
- **THEN** the keyword `for` and the snippet `for` are both listed

#### Scenario: A copy that lands after a resolve

- **WHEN** an arrow moves to `Total`, its provider resolves it to write `Total()`, and another provider
  then answers with `Total`
- **THEN** `Total` is listed once, still selected, and accepting it writes `Total()`

#### Scenario: One name in two namespaces

- **WHEN** a provider offers `Timer` twice, with `System.Threading` and with `System.Timers` beside it, and another
  provider offers the word `Timer` of the document
- **THEN** `Timer` is listed twice, each with its namespace, and the document's word is not listed again

#### Scenario: The second of two, when the next answer lands

- **WHEN** an arrow moves to the `Timer` of `System.Timers` while the answer for the letter just typed is on its way, and it lands
- **THEN** the `Timer` of `System.Timers` is still selected, and Enter writes its `using`
