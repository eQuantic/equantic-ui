## ADDED Requirements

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
