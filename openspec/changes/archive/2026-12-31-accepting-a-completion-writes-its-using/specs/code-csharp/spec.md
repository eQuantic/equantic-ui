## MODIFIED Requirements

### Requirement: An entry says what it is, and writes what it means

An entry SHALL carry the kind of what it names, and once selected its signature and its documentation, where the reference has
any. An entry whose change is more than its name SHALL write that change whole, as one step, with the caret where the change puts it:
what stands at the caret is the entry's text, and the rest is written away from it, once, whatever the carets, on the caret's own line
too when what stands at the caret takes the place of the word alone. A member written whole SHALL be indented as its
file is, with tabs or with spaces, and the `using`s its types need SHALL be written with it. Roslyn's own snippets SHALL NOT be
offered.

An entry whose change does not reach the caret SHALL NOT be offered, and one found to be so once it is resolved SHALL raise the
session's failure and write nothing.

What an entry writes SHALL be worked out where its own list was asked, whatever was asked since, in its file, in another or by another
person's editor.

A type or an extension method of a namespace the file does not import SHALL be offered with its namespace beside it, after the
entries the file can see that match the word as well, and accepting it SHALL write its `using` where the file keeps them. No character
typed SHALL take it, nor another entry that its name begins, unless the place expects that one. Its namespace SHALL stay beside it once
it is resolved.

An entry inside a string, of a regular expression or of a date's format, SHALL write what the string must hold, its escapes
included, and be found by it. An entry Roslyn suggests and no more SHALL be taken by no character. The lines an entry writes SHALL
end as the editor's do, on every system.

#### Scenario: An override

- **WHEN** `override ` is typed in a class, `ToString()` is selected and Enter is pressed
- **THEN** the line holds `public override string ToString()` over the keyword typed, its body is indented as the class is, and
  one undo gives back what was typed

#### Scenario: An override accepted at once

- **WHEN** Enter is pressed on `ToString()` before what it writes is known
- **THEN** the whole method is written when it is

#### Scenario: An override in a file indented with tabs

- **WHEN** `override ToString()` is accepted under one tab
- **THEN** the method's braces go under one tab and its body under two

#### Scenario: An `await` after a call

- **WHEN** `await` is accepted after `client.GetAsync("").`, and where the call starts on the line above
- **THEN** the first writes `await client.GetAsync("")`, and the second writes `await ` where the call starts, the dot and the word gone
  from the line below

#### Scenario: An `await` in a method written on one line

- **WHEN** `await` is accepted in `void M() { aw }`
- **THEN** the line reads `async Task M() { await }`, and one undo gives back what was typed

#### Scenario: An `await` in two methods at once

- **WHEN** it is accepted with a caret in each of two methods, each written on one line
- **THEN** both read `await` where the caret is, the first is `async`, and the second is as it was but for the word

#### Scenario: A type typed whole before a list holds it

- **WHEN** `XmlWriter.` is typed, `System.Xml` not imported, with a list that holds `XmlWriterTraceListener` and was cut before `XmlWriter`
- **THEN** the line reads as it was typed

#### Scenario: A conversion after a chain

- **WHEN** `(byte)` is accepted after `a.Length.`, and where the chain starts on a line above
- **THEN** the first writes `((byte)a.Length)`, and the second opens the conversion where the chain starts and closes it at the dot

#### Scenario: An escape of a regular expression

- **WHEN** a list is asked for after the backslashes of `new Regex("\\")`, and `\A` is accepted
- **THEN** the string holds `\\A`, which C# reads as the escape

#### Scenario: A date's format

- **WHEN** `DateTime.Now.ToString("` opens the list of formats on `G`, and `%d` is typed
- **THEN** the string holds `%d` alone

#### Scenario: A type that is not imported

- **WHEN** `JsonSer` is typed in a file with no `using System.Text.Json;` and `JsonSerializer` is accepted with Enter
- **THEN** the word reads `JsonSerializer`, the `using` stands among the file's in its order, and one undo takes both back

#### Scenario: Two people's editors on one server

- **WHEN** one editor lists `JsonSerializer`, another lists it further down a longer file, and the first accepts it
- **THEN** the name and its `using` are written in the first one's file where it was typed, and both go on being offered it

#### Scenario: A type that is not imported, typed whole

- **WHEN** `Socket ` is typed in a file with no `using System.Net.Sockets;`, whose list has `SocketsHttpHandler`
- **THEN** the line reads `Socket `

#### Scenario: Roslyn has no change for an entry

- **WHEN** the change of the entry accepted stands nowhere near the caret
- **THEN** the session raises the failure, naming the entry, and the text is as it was

#### Scenario: An operator in a documentation comment

- **WHEN** a list is asked for inside `cref=""` in a file whose type declares `operator +`
- **THEN** it offers the operator by its signature, beside the types

#### Scenario: A member of an interface that is not imported

- **WHEN** a list is asked for after `numbers.` in a file with no `using System.Linq;`
- **THEN** it offers `Select` with `System.Linq` beside it, after the array's own members

#### Scenario: An override that names types not imported

- **WHEN** `override SendAsync` is accepted in a file that imports no `System.Net.Http`
- **THEN** the method is written with the short names, and the usings they need are written with it

#### Scenario: A name of the file and one that is not imported

- **WHEN** `Reg` is typed in a file that declares `Registry` and does not import `Regex`
- **THEN** `Registry` is listed first
