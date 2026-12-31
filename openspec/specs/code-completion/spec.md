# code-completion Specification

## Purpose
The completion of a code editor, written once in the code engine: when it asks its providers, how
it filters and ranks what they answered, what its keys do and what accepting writes, the same on .NET
and on the web.

## Requirements

### Requirement: A list asks once when a word starts, and filters after that

An editor's completion SHALL ask its providers when a word starts (a word character typed where no
list is open, a provider's trigger character, ⌃Space), and SHALL filter and rank what they answered
on every keystroke after that without asking again, unless a provider called its answer incomplete,
which SHALL be asked again whenever the word changes. A complete answer SHALL cover the words that extend
the word it was asked for and no other: once the word typed no longer extends it, its provider SHALL be
asked again for the word as it stands, with the trigger the list opened with (invoked for a list a trigger
character opened), and the providers whose answers the word still extends SHALL NOT be asked.

#### Scenario: A word typed letter by letter

- **WHEN** a provider offers `Column`, `ColorToken`, `Row` and `Collection` and `Col` is typed, then `u`
- **THEN** the provider was asked once, with the trigger `Typing` and the character `C`, the list
  showed `Collection`, `ColorToken`, `Column`, and then `Column` alone

#### Scenario: An incomplete answer

- **WHEN** one provider answers incomplete and another complete, and `Co` is typed
- **THEN** the first is asked again with the trigger `Incomplete`, and the second is not

#### Scenario: Back past the word a complete answer was asked for

- **WHEN** ⌃Space is pressed at the end of `Col`, a provider answers complete by prefix, and Backspace is
  pressed
- **THEN** the provider is asked again for `Co` with the trigger `Invoked`, the entry it offers for `Co`
  shows, and a letter typed after that asks nothing

### Requirement: A trigger character asks its provider alone, from after it

A character a provider declares in `TriggerCharacters` SHALL open a list that asks that provider only,
for the word that starts after the character. Where every answer to it is empty, a word typed
meanwhile SHALL open its own list, as it does when it is typed after the answer.

#### Scenario: A dot after a name

- **WHEN** a provider declaring `.` offers `Theme` and `Route`, another declaring nothing is also
  given, and `context.` is typed
- **THEN** only the first is asked for the dot, at the column after it, and the list shows `Route`,
  `Theme`

#### Scenario: A word typed before an empty answer

- **WHEN** a space declared by a provider is typed, `va` is typed before it answers, and it answers
  with nothing
- **THEN** the providers are asked for `va`

### Requirement: No list opens unasked where a word is prose

A word started in a comment or a string, or a number, SHALL open no list, and ⌃Space SHALL open one
anywhere.

#### Scenario: A comment, then ⌃Space

- **WHEN** `// Co` is typed in a C# editor, then ⌃Space is pressed
- **THEN** no provider was asked for the typing, and the list opens on ⌃Space

### Requirement: The list's keys are its own while it shows

While a list shows, ↓ and ↑ SHALL move its selection round from the last entry to the first, the page
keys SHALL move it a page and stop at either end, Tab SHALL accept the selected entry, Enter SHALL
accept it only when accepting changes the text, and Escape SHALL close the list and nothing else. In a
list a space opened, Enter SHALL accept only an entry that was asked for, with a word typed, by moving
to it or by its provider, which preselected it, and otherwise end the line. With
one entry showing, an arrow SHALL move the caret. Every key but Tab and Escape, the list's own and
⌃Space among them, SHALL arm the trap on Tab again.

#### Scenario: A word typed out in full

- **WHEN** `int` is typed and the list shows `int` and `interface`, and Enter is pressed
- **THEN** the line ends, and the list closes

#### Scenario: A line broken after a space

- **WHEN** a space opens a list, and Enter is pressed with no word typed
- **THEN** the line ends and the list closes, and Tab in its place accepts the entry selected

#### Scenario: Escape twice

- **WHEN** a list shows and Escape is pressed twice
- **THEN** the first closes the list and is claimed, and only the second releases the trap on Tab

#### Scenario: A list asked for after Escape

- **WHEN** Escape is pressed with no list, ⌃Space opens one, Escape closes it, and Tab is pressed
- **THEN** Tab indents, since a key was pressed after the Escape that released the trap

### Requirement: Accepting writes over the word typed, as one step

Accepting SHALL replace the word typed since the list opened, or the provider's own range, carried through
every edit made since the provider was asked, at the caret and at every other caret, what is typed at its
start or end being in it, leave the caret after the text, and be one undo step. An entry that holds a
snippet SHALL insert it there, and start its session (see `code-snippets`).

#### Scenario: Roslyn's answer after a dot

- **WHEN** the playground's recorded Roslyn answer for `context.` is the provider, `Th` is typed and
  Enter pressed
- **THEN** the line reads `Text(context.Theme);` with the caret after `Theme`

#### Scenario: Undoing an accepted entry

- **WHEN** `Co` is typed, `Column` accepted, and the edit undone
- **THEN** the text reads `Co` again

#### Scenario: A provider's range after an arrow

- **WHEN** a provider asked in `Fo|bar()` replaces the whole word with `FooBaz`, the caret moves left
  one character, and Enter is pressed
- **THEN** the line reads `FooBaz()`

#### Scenario: An entry that inserts a snippet

- **WHEN** a provider offers `Console.WriteLine` with the snippet `Console.WriteLine($1);$0`, `Con` is typed
  and Enter pressed
- **THEN** the line reads `Console.WriteLine();` with the caret between the parentheses, and Tab takes it
  after the semicolon

### Requirement: A commit character accepts first

A character the selected entry commits on SHALL accept it and then be typed after it, where the entry was asked for or the word
typed is short for it. An entry is asked for by moving to it, with a key or the pointer, or by its provider, which preselected it.
A word of two characters or more, one of them a letter or a digit, is short for an entry when it begins it and goes on character by
character, or at the start of another of its parts, in the entry's own case where the word has a capital. Any other character SHALL
be typed alone, and the word left as it is: the list may have nothing of it. An input method's composition SHALL come out of the
document before the entry is accepted.

#### Scenario: A dot after a class

- **WHEN** `Con` is typed, the list selects `Console`, which commits on `.`, and `.` is typed
- **THEN** the text reads `Console.`

#### Scenario: A dot an input method commits

- **WHEN** `Con` is typed, an input method composes `s` after it and commits `.`
- **THEN** the text reads `Console.`

#### Scenario: A word the list has nothing of

- **WHEN** `Detail` is typed, the list's nearest entry is `DefaultHandler`, which commits on `.`, and `.` is typed
- **THEN** the text reads `Detail.`, where Tab in place of the dot accepts the entry

#### Scenario: The start of its parts

- **WHEN** `bc` is typed, the list selects `BarChart`, which commits on `.`, and `.` is typed
- **THEN** the text reads `BarChart.`

#### Scenario: Another case

- **WHEN** `Named` is typed over a list whose `named` commits on `(`, and `(` is typed
- **THEN** the text reads `Named(`

#### Scenario: A discard

- **WHEN** `_` is typed over a list whose `_known` commits on a space, and a space is typed
- **THEN** the text reads `_ `

#### Scenario: A range

- **WHEN** `a.` opens a list whose entries commit on `.`, and `.` is typed
- **THEN** the text reads `a..`

#### Scenario: What the place expects

- **WHEN** a list opens with no word typed on an entry its provider preselected, which commits on `.`, and `.` is typed
- **THEN** the entry is accepted, with the dot after it

#### Scenario: An entry the pointer selected

- **WHEN** `a.` opens a list, the pointer selects an entry that commits on `.`, and `.` is typed
- **THEN** that entry is accepted, with the dot after it, as it is when an arrow selected it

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

### Requirement: An answer nobody waits for is dropped

An answer SHALL be applied only while its list is open and its request is the newest made of its own
provider; an older one SHALL be dropped however late it arrives, and its request SHALL be cancelled.
Asking a provider again SHALL cancel that provider's request alone: the answer another provider still owes
SHALL still be applied.

#### Scenario: A list closed before its answer

- **WHEN** a word is started, Escape pressed, and then the provider answers
- **THEN** no list opens, and the request's token was cancelled

#### Scenario: Two requests answered out of order

- **WHEN** `a` and then `.` start two requests, and the second is answered before the first
- **THEN** the list shows the second's answer only

#### Scenario: An incomplete answer asked again beside a slow provider

- **WHEN** one provider answers incomplete at once and another has not answered, and a letter is typed
- **THEN** the first is asked again, the second's request is not cancelled, and its answer, when it comes,
  is listed

### Requirement: A provider's failure is its own

A provider that throws, whose answer faults, or whose callback on its request's token throws when the
request is cancelled, SHALL be reported through `Failed`, the list going on with what the others
offered; no keystroke SHALL fail for it. An `OperationCanceledException` SHALL be taken as the
request's own cancellation only when the request's token, or the list's for a resolve, was cancelled,
and as the provider's failure otherwise.

#### Scenario: A cancellation that throws

- **WHEN** a provider registers on its request's token a callback that throws, `Co` is typed, and a
  space ends the word
- **THEN** the space is typed, the list closes, and the failure is reported as the
  `AggregateException` cancelling gathered it in

#### Scenario: A provider that gives up by itself

- **WHEN** a provider's answer faults with an `OperationCanceledException` while its request is still
  wanted, or its resolve throws one while the list is open
- **THEN** it is reported through `Failed`, and the list shows what the others offered

### Requirement: The list closes when the word is left

The list SHALL close when the caret leaves the line or goes before the word's start, when a
selection is made, when a character that ends a word is typed, when the editor loses the keyboard,
and when its document is replaced. A word typed away to nothing SHALL close it unless the list opened
with nothing typed.

#### Scenario: Backspace to the start

- **WHEN** `Co` is typed and Backspace pressed twice, and, in another editor, `context.Th` is typed and
  Backspace pressed twice
- **THEN** the first list is closed and the second still shows `Theme`

### Requirement: An editor offers nothing until it is given a provider

An editor's completion SHALL start with no provider, and SHALL open no list and claim no key until one
is added.

#### Scenario: A new editor

- **WHEN** `ret` is typed and ⌃Space pressed in a new editor
- **THEN** no list opens and ⌃Space is not claimed

### Requirement: The filter matches parts in order

The filter SHALL match a pattern's characters in order, case aside, the first where a part of the
word starts, and SHALL score the best way to lay one over the other by the rule its documentation
states, a run of characters above the same characters apart. A word typed whole SHALL score above every
longer one, and of two that differ in case alone, the one in the case typed SHALL score above the other.

#### Scenario: Parts and runs

- **WHEN** `col` is matched against `Column` and `CopyLine`, `lum` against `Column`, and `cou` against
  `ConsoleOutput`
- **THEN** `Column` scores above `CopyLine`, `lum` matches nothing, and `cou` marks the `C`, the `O`
  and the `u` of `ConsoleOutput`

#### Scenario: A keyword a type's capitals spell too

- **WHEN** `if` is typed over a list with `if` and `IFormattable`
- **THEN** `if` is the entry selected

### Requirement: An editor with no language service still completes

The built-in providers SHALL offer the language's own words (`ICodeLanguage.Keywords`) wherever a word
starts and never right after a dot, and the document's words, each once, leaving out the word being
typed and numbers. The document's words SHALL be read from the lines nearest the caret outward, the
caret's own line around the caret, no more than 50,000 characters for one answer, since the answer is
given before the keystroke returns.

#### Scenario: A C# editor with both

- **WHEN** both are given to a C# editor holding `result = compute();` and `re` is typed on a new line
- **THEN** the list holds `readonly`, `record`, `ref`, `required`, `result` and `return`

#### Scenario: A long file

- **WHEN** the words of 2,000 lines of 100 characters are asked for from the middle line
- **THEN** the words of the lines nearest the caret are offered, and those of the first and the last
  line are not

#### Scenario: A minified line

- **WHEN** the words of one line of 40,000 words are asked for with the caret in its middle
- **THEN** the words beside the caret are offered, and the line's first and last are not

#### Scenario: A word longer than one answer reads

- **WHEN** the caret is inside a word of a million letters that two short words follow
- **THEN** nothing is offered: the window holds part of the word being typed, and the skip past it
  stops at the window's end

### Requirement: The web completes as .NET does

The engine's twin SHALL score, rank, select and accept exactly as the engine does.

#### Scenario: Seeded sessions over a real file

- **WHEN** 60 seeded sessions of keystrokes run over a real source file on .NET and in the embedded Bun
- **THEN** after every keystroke both show the same list, the same selection, the same line and the
  same caret

#### Scenario: The document's words past what one answer reads

- **WHEN** the document's words are asked for at 24 seeded carets in a document four times longer
  than one answer reads, on .NET and in the embedded Bun
- **THEN** both offer the same words in the same order

### Requirement: The editor draws the list at the word it completes

While its completion shows a list, `CodeEditor` SHALL draw it one line below the word being
completed, in the code's own coordinate space, with its labels lined up with the word and its rows the
editor's line height. When a page of rows does not fit below the line inside the editor's viewport and
fits above it, the list SHALL be drawn above the line; when neither side fits, on the larger side with
as many rows as fit, never fewer than one. The list's right edge SHALL stay inside the viewport, and its
left edge too when the code scrolls sideways. It SHALL show at most a page of rows, and the selected row
SHALL stay among them as the selection moves. An answer that arrives after the keystroke SHALL be drawn
without waiting for another key. The selected entry's documentation, drawn on the list's side away from
the line, SHALL take the room the rows leave on that side and no more, as many of its lines as fit or
none, and the rows SHALL NOT yield to it.

#### Scenario: A word typed near the top

- **WHEN** `Co` is typed, indented, on the second line of an editor 20 lines tall
- **THEN** the list's top is the bottom of the caret's line, and it stands as far left of the word as
  its labels stand inside it

#### Scenario: A word typed on the last visible line

- **WHEN** `Co` is typed on the last line the editor shows
- **THEN** the list's rows end at the top of the caret's line

#### Scenario: A short file in a tall pane

- **WHEN** `I` is typed on the second line of a two-line file in an editor that fills a pane 400 tall,
  with thirty entries to offer
- **THEN** a page of twelve rows shows under the line, and every one of them can be pressed

#### Scenario: A word near the right edge

- **WHEN** `Co` is typed where a list standing at the word would run past the viewport's right edge
- **THEN** the list's right edge is the viewport's

#### Scenario: Code scrolled sideways

- **WHEN** a list is open on a short line and the code is scrolled 200 sideways
- **THEN** the list stands inside the viewport, at its left edge

#### Scenario: An answer after the key

- **WHEN** `Co` is typed and the provider answers only afterwards
- **THEN** the answer asks for a frame, and the list shows in it

#### Scenario: Walking past the page

- **WHEN** a list of 30 entries shows a page of 12 and ↓ is pressed 14 times
- **THEN** the fifteenth entry is selected and shown, the first is not shown, and PageDown steps by 12

#### Scenario: A documented row that just fits under its line

- **WHEN** `Col` is typed on the lowest line with room for one row under it, and `Column` has four
  lines of documentation
- **THEN** the row stands under the line, and none of its documentation shows

#### Scenario: A documented page above its line

- **WHEN** `I` is typed on the last visible line of an editor 300 tall, with twelve entries that each
  have four lines of documentation
- **THEN** all twelve rows show above the line, and the documentation shows the lines that fit between
  them and the view's top, cut

### Requirement: A row shows what the word matched

A row SHALL show the entry's kind, its label with the characters the word matched marked, and its
detail, and SHALL be named by its label and its detail. A row longer than the list SHALL cut its
detail before its label, each with an ellipsis, by the cells the code's grid gives its text elements
(a wide character or an emoji takes two) and between two of them, and its name SHALL keep both whole. The selected entry's documentation, once its provider resolved it, SHALL show with the list,
laid out only as far as it shows.

#### Scenario: Three letters of Column

- **WHEN** `Col` is typed and `Column` is listed
- **THEN** its row marks the first three characters of the label, in the code's face

#### Scenario: A row's name

- **WHEN** `Column`, a class with the detail `class Column`, is listed
- **THEN** its row is named `Column, class Column`

#### Scenario: A row longer than the list

- **WHEN** a 72-character label with the detail `string`, and `Column` with a detail longer than the
  list, are listed
- **THEN** the long label is cut with an ellipsis and its detail is not drawn, `Column`'s detail is cut
  with an ellipsis, and the long row's name still reads `<label>, string`

#### Scenario: An emoji at the cut, and wide characters

- **WHEN** a label whose sixtieth cell falls inside an emoji, and a label of forty wide characters, are
  listed
- **THEN** each is cut with an ellipsis before the text element that does not fit, no half of a
  surrogate pair is drawn, and neither takes more than the list's sixty columns

#### Scenario: The selected entry's documentation

- **WHEN** the list shows `ColorToken`, which has no documentation, and `Column`, which has, and ↓
  selects `Column`
- **THEN** `Column`'s documentation shows with the list, and none showed while `ColorToken` was
  selected

### Requirement: A press on a row accepts it, and the keyboard stays in the code

A press on a row SHALL select that entry and accept it, and SHALL leave the keyboard in the code: the
editor keeps the focus, and no list closes because the editor lost it. The app SHALL hear of the edit
as it does of a key's. A row SHALL be no Tab stop, and a press on the list that no row takes SHALL
move no caret.

#### Scenario: Pointing at the second entry

- **WHEN** `Co` is typed, the list shows `ColorToken`, `Column` and `Count`, and the second row is
  pressed
- **THEN** the line reads `Column`, the caret is after it, and the editor still has the keyboard

#### Scenario: A press between the rows

- **WHEN** the list's frame is pressed where no row is
- **THEN** the caret stays where the word left it, and the list stays open

### Requirement: The list is the code input's listbox

On the web, while a list shows, the code input SHALL say it completes from it, name it and point at
the selected option; the rows SHALL be options, the selected one selected. On Photon the rows SHALL
announce as options after the code field, the selected one selected.

#### Scenario: The second entry selected, on the web

- **WHEN** the list shows two entries and ↓ is pressed
- **THEN** the input's active descendant is the second option, and the input names the list it
  completes from

#### Scenario: The second entry selected, on Photon

- **WHEN** the list shows three entries and ↓ is pressed
- **THEN** the three rows announce as options after the code field, the second one selected

### Requirement: An editable editor completes the language's words and the document's

`CodeEditor.Completions` SHALL say what the editor completes from: null, the default, the language's
words and the document's; an empty list, nothing. A read-only editor SHALL complete nothing, and an
editor turned read-only SHALL close the list it shows and drop an answer still on its way. The editor
SHALL hand a list of the same providers to its completion only once, comparing the providers rather than
the list, so a list changed in place hands what it gained, and SHALL take out of it only the very
providers it put in, by reference.

#### Scenario: A new C# editor

- **WHEN** a `CodeEditor` holding `result = 1;` gets `re` typed on a new line
- **THEN** the list starts `readonly`, `record`, `ref`, `required`, `result` and `return`

#### Scenario: Completion turned off

- **WHEN** the same editor has `Completions = []` and `re` is typed
- **THEN** no list shows

#### Scenario: A provider the app added itself

- **WHEN** an app adds a provider to `Editor.Completion.Providers` before the editor's first build, and
  `Co` is typed
- **THEN** the list shows that provider's entries beside the document's words

#### Scenario: A parent that rebuilds

- **WHEN** a list is open and the parent rebuilds the editor with a new list around the same provider
- **THEN** the list stays open, and the completion's providers are the ones it already had

#### Scenario: A list changed in place

- **WHEN** a parent adds a provider to the list it handed the editor, and rebuilds it with that list
- **THEN** the completion's providers are the list's, the one it gained included

#### Scenario: A provider that equals the editor's

- **WHEN** an app adds a provider to `Editor.Completion.Providers` that equals the one the editor was
  given, and the parent rebuilds the editor with no providers
- **THEN** the app's provider stays, and the editor's is the one taken out

#### Scenario: Turned read-only while the list shows

- **WHEN** a list is open, or an answer is on its way, and the editor is turned read-only
- **THEN** the list closes, and the answer opens nothing when it arrives

### Requirement: Each answer shows as it arrives

The completion SHALL apply each provider's answer as it arrives, and SHALL list the offers in the order
of `Providers` whatever the order the answers land in. When an answer lands, the selected entry SHALL stay
selected if it is still listed. The list SHALL close for want of offers only once every provider asked has
answered and none offered anything, and `IsLoading` SHALL be true while a provider asked is still out. A
list opening SHALL raise `Changed` once its requests are out and before any answer lands, so `IsLoading`
says so to whoever hears it. An answer that withdraws every entry its provider offered SHALL take them away
as it lands, while another provider is still out too. Each incomplete answer SHALL be asked for again once
the word is not the one its provider was asked for last, the word of its answer or of a request of its
still out, so a request out for another word is replaced even when the answer in hand is for the word
typed.

#### Scenario: A provider that never answers

- **WHEN** one provider never answers and another answers `Column` at once, and `Co` is typed
- **THEN** the list shows `Column`, and `IsLoading` is true

#### Scenario: A later answer

- **WHEN** a list shows a first provider's `Column`, `Column` is selected, and a second provider then
  answers `Color` and `Count`
- **THEN** the list shows all three, ranked as one answer would rank them, and `Column` is still selected

#### Scenario: An answer withdrawing every entry

- **WHEN** a list shows a first provider's `Column` for `C`, a second provider has not answered, `o` is
  typed, and the first provider, asked again, answers nothing
- **THEN** the list closes at once, `IsLoading` is true, and the second provider's answer still shows when
  it lands

#### Scenario: A slow incomplete answer for a word left behind

- **WHEN** a quick provider and a slow one are asked for `C`, both incomplete, `o` is typed and the quick one
  is asked again, and the slow one then answers for `C`
- **THEN** the slow provider is asked again for `Co`, once

#### Scenario: A letter typed, then backspaced

- **WHEN** a provider answers `Cat` and `Column` for `C`, incomplete, `o` is typed and the provider is
  asked for `Co`, and Backspace is pressed before it answers
- **THEN** the provider is asked again for `C`, its request for `Co` is cancelled, and that request's
  answer, if it lands, is dropped

#### Scenario: A list heard of as loading

- **WHEN** ⌃Space asks a provider that has not answered
- **THEN** `Changed` is raised once, with `IsLoading` true, and again with it false when the provider
  answers

### Requirement: An entry whose text its provider says late is written whole

An item that says it is written once resolved SHALL NOT be written before its provider resolved it. Accepted before that, it
SHALL be written when the answer arrives, as one step, and the session SHALL say so to the view, whose app hears of the edit. A
text typed, another entry selected or the list closed meanwhile SHALL leave it unwritten. A failed answer SHALL write nothing,
and accepting the entry again SHALL ask again. No character SHALL accept such an entry before it is resolved.

#### Scenario: Enter before the answer

- **WHEN** Enter is pressed on an entry still being resolved, and its provider then answers with the text it writes
- **THEN** the word is replaced by that text once, and one undo gives the word back

#### Scenario: The person goes on

- **WHEN** Enter is pressed on an entry still being resolved, and a letter is typed, an arrow or the pointer selects another, or
  Escape closes the list before the answer arrives
- **THEN** the answer writes nothing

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
