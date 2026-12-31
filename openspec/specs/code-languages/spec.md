# code-languages Specification

## Purpose
What the code editor's lexers read in each language it ships, the same on the web and on Photon, beginning with the white space a language skips between two tokens.

## Requirements

### Requirement: A language skips its own white space alone

A lexer of the code editor SHALL skip, between two tokens, the white space its own language has and no other character,
the same on the web and on Photon: space, tab, line feed and carriage return in JSON (RFC 8259, section 2) and in XML
(1.0, production S); those and form feed in Python, whose line feed and carriage return end the line; and in C# and
TypeScript what `char.IsWhiteSpace` accepts, which is C#'s white space and its new lines. Any other character SHALL be
read as a character of the line, so a name separated from what follows it by one is not a key, an attribute or a call.

#### Scenario: Every code unit between two numbers

- **WHEN** each UTF-16 code unit is put between `1` and `2` and the line is read by each language, in C# and in the
  browser's twin
- **THEN** the units no token covers are exactly that language's white space

#### Scenario: A no-break space after a JSON string

- **WHEN** a JSON line holds `"name"`, U+00A0 or U+0085, and a colon
- **THEN** `"name"` is coloured as a string and not as a key, and with a space or a tab in their place it is a key

#### Scenario: A no-break space after an XML or a Python name

- **WHEN** an XML line holds a name, U+00A0 and `=`, and a Python line holds a name, U+00A0 and `(`
- **THEN** neither name is coloured as an attribute or as a call

#### Scenario: A no-break space after a C# name

- **WHEN** a C# line holds a name, U+00A0 and `(`
- **THEN** the name is coloured as a call, since C# reads U+00A0 as white space

### Requirement: The code editor ships the languages written with braces

`CodeLanguages.For` SHALL answer a language of its own for Java, Kotlin, Go, Rust, C, C++, Swift and PHP, by name and by the
extensions their files have. Each SHALL colour its own words, strings, numbers, comments and attributes, the same on the web and on
Photon, and SHALL carry what closes a construct over the lines the construct takes. Each SHALL declare its comments, its brackets and
its indentation, which the editor's commands follow.

#### Scenario: A comment inside a comment

- **WHEN** a line of Kotlin, Rust or Swift opens a block comment inside another, and the next line closes one
- **THEN** what follows is still a comment, and after the second close it is code
- **AND** in Java, Go, C and C++ the first close ends it

#### Scenario: A raw string with a delimiter of its own

- **WHEN** a raw string of Rust, C++ or Swift holds a quote, or a close with another delimiter
- **THEN** it goes on, over as many lines as it takes, to the close its own delimiter makes

#### Scenario: A quote in an expression of a string

- **WHEN** a string of Swift, Kotlin, PHP or a template of TypeScript holds an expression, and the expression a string of its own
- **THEN** the string around it goes on to its own closing quote
- **AND** a line that nests them past what is read is coloured as text, with no failure

#### Scenario: An expression that closes nowhere on its line

- **WHEN** a template of TypeScript holds an expression that goes on over lines, or one with a regular expression a quote is written in
- **THEN** the lines of the expression are code, the quote in the regular expression ends nothing, and the template goes on after the
  bracket that closes it
- **AND** a string that ends with its line ends there with what it holds, and the next line is code
- **AND** a line of any number of them is read a fixed number of times

#### Scenario: A lifetime

- **WHEN** a line of Rust holds `&'a str` and `'a'`
- **THEN** the first is a word and the second a character

#### Scenario: A page of PHP

- **WHEN** a file opens with markup and holds `<?php … ?>`
- **THEN** the markup is coloured as markup, the tags as marks and what is between them as PHP
- **AND** a snippet that starts with code and has no tag is coloured as PHP

### Requirement: An app's own language over the shared scan says only its shapes

A language that derives from `CurlyBraceLanguage` SHALL give its tables of words, and MAY say how a string opens and ends, what a word
and an attribute are, whether block comments nest and what separates digits. The scan SHALL ask for the end of a string in one place,
for the line it opens on and for the ones it goes on over. A language that says no rules SHALL comment with `//` and `/* … */`, and
one that says no constants SHALL have `true`, `false` and `null`.

#### Scenario: A language that says only its words

- **WHEN** an app's language gives its reserved words and its types, and an editor in it toggles the comment of a line
- **THEN** the line starts with `//`, and `null` is coloured as a constant

#### Scenario: An attribute of C# whose string holds a bracket

- **WHEN** a line holds `[Page("/a]b")]`
- **THEN** the whole of it is one attribute

#### Scenario: Marks that open and never close

- **WHEN** a line holds any number of `[[` in C, of `#[` in Rust or PHP, of `<<<` in PHP or of `#` in Swift, and none of them closes
- **THEN** the line is read a fixed number of times, and is not copied at each

#### Scenario: Marks that never close in many tags of PHP

- **WHEN** a line holds any number of `<?=#[?>`
- **THEN** the line is read a fixed number of times, because what one tag looked for to the end of the line no other one does

#### Scenario: A list of C# at the start of a line

- **WHEN** a line starts with `[new Row(1), rows[0]]` or `[.. rows]`
- **THEN** none of it is an attribute, and `[return: NotNull]` is one

#### Scenario: A quote in a template of TypeScript

- **WHEN** a template literal goes on over lines and one of them holds `class="card"`
- **THEN** the line is a string to its end, and the template ends at its closing backtick

### Requirement: A language may hold another

The state a line hands the next SHALL say, beside what its own language keeps, which language is held inside and the state that one is
in, as deep as they are held. The highlighter SHALL stop reading a document again at the first line that ends in the state it ended in
before, whatever it holds. A state that holds nothing SHALL be a number, and a number SHALL convert to one.

#### Scenario: An edit in what is held

- **WHEN** a `/*` is typed in the script of a page, and the script has a comment further down
- **THEN** the lines from the edit to the end of that comment are read again, and the markup after the script is not

#### Scenario: A language of an app's own

- **WHEN** an app's language answers a number for the state of each line
- **THEN** it needs nothing else, and its lines are coloured as they were

### Requirement: The code editor ships Markdown, CSS and HTML

`CodeLanguages.For` SHALL answer a language of its own for Markdown (`md`, `markdown`), CSS (`css`) and HTML (`html`, `htm`), the same
on the web and on Photon. `xml`, `csproj` and `plist` SHALL stay XML.

#### Scenario: A fence of Markdown

- **WHEN** a fence says `csharp` after its marks
- **THEN** the lines in it are coloured as C#, over a comment that goes on, and the fence's close ends it whatever C# had open
- **AND** a fence that names no language, or one nobody registered, is plain
- **AND** a fence may open on the line of a list's item, after `1. `, and what follows its close is the document's again

#### Scenario: A style and a script

- **WHEN** a page of HTML holds a `<style>` and a `<script>`
- **THEN** the first is coloured as CSS and the second as JavaScript, up to the tag that closes it
- **AND** a script whose `type` is `application/json` is coloured as JSON, with quotes around it or without

#### Scenario: A page of PHP

- **WHEN** a page of PHP holds a `<script>` with a `<?= $id ?>` in it
- **THEN** what is around the tag is coloured as JavaScript, and what is in it as PHP

#### Scenario: A line that closes nothing

- **WHEN** a line of Markdown, CSS or HTML holds any number of `*`, `[`, `` ` ``, `(`, `<` or `{` and none of them closes
- **THEN** the line is read a fixed number of times

### Requirement: An expression in a string is coloured as code

An expression a string holds (`${…}` in TypeScript and Kotlin, `{…}` in an interpolated string of C#, `\(…)` in Swift, `{$…}` in PHP)
SHALL be coloured as the code it is, over as many lines as it takes, and the string around it SHALL go on after the bracket that closes
it. It SHALL be read sixteen deep at most, and what is deeper SHALL be text.

#### Scenario: A template of TypeScript over lines

- **WHEN** a template holds `${items.map(item => {` on one line and `}).join("`")}` on a later one
- **THEN** the lines between are code, the quote in the expression ends nothing, and the template goes on after it

#### Scenario: Braces that are text

- **WHEN** an interpolated string of C# holds `{{` and `}}`
- **THEN** they are the string's, and open no expression

### Requirement: The editor's commands follow the language at the caret

The language of a place SHALL be the innermost one held there (`CodeHighlighter.LanguageAt`). The pairs that close and the words a
completion offers SHALL follow the rules of the language where each caret stands. Enter, the comment command and the colours of the
brackets SHALL follow the language of the line, which is the page's where the line starts with what opens or closes the one held. How
wide a tab is SHALL stay the document's.

#### Scenario: A comment in a script

- **WHEN** ⌘/ is pressed on a line of a `<script>`, on one of a `<style>` and on one of the markup
- **THEN** the first gets `//`, the second is wrapped in `/* … */` and the third in `<!-- … -->`

#### Scenario: A place inside a word

- **WHEN** the caret stands in the middle of `color` in a `<style>`, or in the middle of the `</style>` that closes it
- **THEN** the language there is the word's, CSS in the first and HTML in the second

#### Scenario: Enter in a fence

- **WHEN** Enter is pressed after `{` in a fence of C#
- **THEN** the new line is indented one step of C#, four spaces, and not one of Markdown

#### Scenario: Enter between two tags

- **WHEN** Enter is pressed between `<div>` and `</div>`
- **THEN** a line opens between them, one step deeper, and the closing tag goes under the opening one
- **AND** after `<br>` the new line is no deeper

#### Scenario: Enter in a list

- **WHEN** Enter is pressed after `- one`, after `2. two` and after `- [x] done` in Markdown
- **THEN** the new lines start with `- `, with `3. ` and with `- [ ] `
- **AND** pressed again, on a mark with nothing after it, it takes the mark off
- **AND** after a rule, `* * *`, the new line starts with nothing

#### Scenario: Three backticks

- **WHEN** three backticks are typed one after another on an empty line of Markdown
- **THEN** the line holds three, and what is typed next names the fence's language

#### Scenario: A block around the markup

- **WHEN** a page of PHP opens a brace in one `<?php … ?>` and closes it in another, with markup between them
- **THEN** both have the colour of one pair

### Requirement: What a text stresses is drawn by weight and slant

A heading and strong text SHALL be drawn in the code's face, bold, and emphasised text slanted, at the size and on the columns of the
rest. Where the bold or the slanted letters of the face are not as wide as the regular ones, they SHALL be drawn in the regular.
Bold or slanted text beside other text SHALL be a run of the line's one text that says its weight or its slant with its colour.

#### Scenario: A heading

- **WHEN** a block draws `# One` in Markdown
- **THEN** it is bold, in the theme's colour for a heading, and a letter in it is as wide as one under it

#### Scenario: Strong text inside a line

- **WHEN** a block draws `plain **two** *three*` in Markdown
- **THEN** the line is one text of three runs, of which `**two**` says that it is bold and `*three*` that it is slanted

#### Scenario: A face whose bold is wider

- **WHEN** the letters of the face's bold are wider than its regular ones
- **THEN** a heading is drawn in the regular, and the caret stands beside the letter it is at

### Requirement: The code editor ships SQL, the shells and the files of settings

`CodeLanguages.For` SHALL answer a language of its own for SQL (`sql`, `pgsql`, `tsql`, `mysql`), for the shell (`sh`, `bash`, `zsh`),
for PowerShell (`powershell`, `ps1`), for a Dockerfile, for TOML, for INI (`ini`, `cfg`), for the files whose comment is a hash
(`properties`, `env`, `editorconfig`, `gitconfig`) and for YAML (`yaml`, `yml`), the same on the web and on Photon. The words of SQL and
of PowerShell SHALL be read in any case.

#### Scenario: A query

- **WHEN** a line reads `SELECT t."order", [when] FROM t WHERE id = @id AND name = :name`
- **THEN** `SELECT`, `FROM`, `WHERE` and `AND` are words of the language, the quoted names are names, and `@id` and `:name` parameters
- **AND** `t.order` with no quotes is a name too, whatever it is called

#### Scenario: The body of a function of PostgreSQL

- **WHEN** a function's body stands between `$$` over lines
- **THEN** it is coloured as the code it is
- **AND** `$tag$it's$tag$` on one line is one string

#### Scenario: What a shell runs

- **WHEN** a line reads `LANG=C sort -u "$file" | tee out.txt > done`
- **THEN** `sort` and `tee` are commands, `LANG` and `$file` names, `-u` an option, and `out.txt` and `done` are neither

#### Scenario: A here-document

- **WHEN** a command ends with `<<EOF`, the lines after it hold `$name` and `$(date)`, and one of them is `EOF`
- **THEN** the lines are a string up to that one, the name and the command in them coloured as code
- **AND** after `<<'EOF'` nothing in them is

#### Scenario: A Dockerfile's instruction over lines

- **WHEN** a `RUN` goes on over lines that end with a backslash, and a line between them starts with a hash
- **THEN** each is coloured as the shell's, and the one with the hash is a comment that ends nothing
- **AND** the list of `CMD ["a", "b"]` is coloured as JSON, and `RUN [ "$a" = "b" ] && c` as the shell's

#### Scenario: Where a Dockerfile's instruction ends

- **WHEN** a line leaves a quote open and ends with no backslash, `MAINTAINER John O'Brien`
- **THEN** the next line is an instruction
- **AND** a backslash with a space after it carries the instruction on

#### Scenario: A block of text in YAML

- **WHEN** a key ends with `|` or `>` and the lines under it are deeper
- **THEN** they are text, whatever they hold, and the first line that is not deeper is a key again

#### Scenario: What nobody closes

- **WHEN** a quote or a bracket is left open in YAML or in TOML and the next line starts with a key at its edge
- **THEN** that key is coloured as a key

#### Scenario: The front matter of a README

- **WHEN** a document of Markdown starts with `---`, holds `title: a` and closes with `---`
- **THEN** what is between the two is coloured as YAML

### Requirement: Enter follows the words that open and close a block

After a line that opens a block by a word (`then`, `do`, `else` and `in` in a shell, `BEGIN`, `THEN` and the word of a clause alone in
SQL, a key with nothing after it in YAML), Enter SHALL put the next line one step in. A line that starts with a word that closes one
SHALL go to the column of the line that opened it when Enter leaves it, SHALL stay where it is when it stands there already or no line
opens its block, and one undo SHALL take the line and the step. A language SHALL say that a line ends the block it is in by
`ICodeLanguage.EndsBlock`, and how many of the blocks a word closes a line opens by `ICodeLanguage.BlocksOf`, and none does by default.
Enter SHALL tell a language the state the line starts in, so a bracket opened on a line above is known where it closes.

#### Scenario: An if of a shell

- **WHEN** `if a; then`, `b` and `fi` are typed with Enter after each
- **THEN** `b` stands one step in, `fi` under `if`, and what follows at the column of `fi`
- **AND** `file=1` typed in place of `fi` moves nowhere, and neither does `done=1` in a loop

#### Scenario: A closing word that is in place

- **WHEN** Enter leaves `  fi` under `  if a; then b`, or `  where` under `  from t`
- **THEN** the word stays in its column

#### Scenario: A bracket of a shell over lines

- **WHEN** Enter is pressed after the `)` that closes `names=(` or `$(` of a line above
- **THEN** the next line stands at the column of the `)`
- **AND** the commands before that `)` are coloured as commands

#### Scenario: A branch of a case

- **WHEN** Enter is pressed after `;;`
- **THEN** the next line stands where the pattern of the branch does, on the line of the pattern too: `(start) run ;;`

#### Scenario: A list of YAML

- **WHEN** Enter is pressed after `- a`, and after `- uses: x`
- **THEN** the first new line starts with `- `, and the second stands under `uses`
- **AND** pressed again on an item with nothing in it, it takes the mark off
- **AND** pressed inside the brackets or the quotes of an item, `- [a, b]`, it starts no other one
