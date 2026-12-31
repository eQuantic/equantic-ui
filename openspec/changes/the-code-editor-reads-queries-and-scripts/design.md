## Context

The languages written with braces share one scan, `CurlyBraceLanguage`, whose words are letters and digits and whose strings hold
expressions. A shell has another idea of a word: `deploy-all.sh`, `10.0.0.1` and `--name` are one each, and what a word means depends
on where it stands. YAML and TOML have no words to look up at all: what stands before a colon or a sign is a key.

## Prior art

- **Flutter**, **.NET MAUI** and **Blazor** ship no code editor and no grammar.
- **CodeMirror 5** has a mode for each of the seven, the shell's with the state of its here-documents, and `sql` with a table of words
  for each dialect.
- **VS Code** gives each a grammar and a configuration. The shell's and SQL's have no rule for indentation, so Enter after `then`
  stays where it was. YAML's and Dockerfile's step in after a line that ends with a colon or a hyphen, and YAML's and SQL's fold by
  indentation with `offSide`, which leaves the blank lines after a region out of it.

What is ours: Enter follows the words of a shell and of SQL, both ways, and one definition of a Dockerfile holds the shell itself and
not a second list of its words.

## Decisions

**One SQL and not one for each dialect.** The words are the standard's with what PostgreSQL, SQL Server, MySQL and SQLite add most, and
each one's marks are read where they can only be its own: `$tag$`, `E'…'`, `[name]`, `` `name` ``, `@name`, `:name`. A dialect for each
is a table to pick from in every app that shows a query, and what would differ is a few words coloured. `pgsql`, `tsql` and `mysql`
answer the same one.

**A word between dollars is a string on one line and code over lines.** PostgreSQL writes a function's body between `$$`, and nobody
wants forty lines of code in the colour of a string.

**The shell says what a word is after the line is read.** The scan finds the marks, the strings, the variables and the words. One pass
over the tokens then says which word is a command, which an option and which a name that is set, from what stands before it: after `|`,
`&&`, `then` or `$(` a command starts, and after `>` a file. Told while scanning, each of those would be a state more.

**A here-document's state is its word.** The state holds a key of the word that closes it, whether it is read (`<<'EOF'` is not) and
whether tabs may stand before the close (`<<-`), as a raw string's does. Two documents opened in one line are read as the last one.

**A Dockerfile holds the shell and JSON.** The instruction is the Dockerfile's and what follows it is held, by the same mechanism a page
holds a script. A comment between two lines of a `RUN` is the Dockerfile's, as Docker reads it.

**A line that says it ends a block.** A shell's `;;` ends its branch and stays in it, so neither the line it is on nor the one after says
where to go. `ICodeLanguage.EndsBlock` does, false by default, asked by Enter for the line it leaves.

**A closing word steps back when Enter leaves it.** A bracket steps its line back as it is typed. `fi` may be the start of `file`, so a
word waits for Enter, and the step is a part of the same undo. It goes to the column of the line that opened its block, looked for
upwards past the blocks that closed on the way (`ICodeLanguage.BlocksOf`), and not one step back from the line above: under
`  if a; then b` a `  fi` is in place. A word whose block no line opens stays.

**What a shell leaves open is in its state.** The brackets and the `case`s open where a line ends are `CodeState.Open`. A `)` closes the
last bracket, on whatever line that is, and ends the pattern of a branch only where none is open. So `OpensBlock` and `EndsBlock` are
told the state their line starts in: the text of a lone `)` does not say which of the two it is.

**A Dockerfile's instruction ends at its line.** Docker carries it on after a backslash, which white space may follow, and in a
here-document. So a quote nobody closed ends there too, and does not colour the instructions under it.

**A name in a string is not an expression.** `"$name"` opens nothing, so what stops a string has three kinds in place of two: what
closes it, what opens an expression and a name. The name is coloured as the language colours the word.

**What nobody closes ends at the next key.** A quote or a bracket left open in YAML or in TOML would colour the rest of the file while a
person types. In both a key at the edge of its line starts clean.

**YAML's lists are deeper than their key.** A list may stand at its key's own column. The indentation's folds take it as deeper by half
a step, so `on:` folds its items and the next key does not fall into them.

## Risks

- A shell is not parsed. A `case` whose pattern spans lines and a function named like a word of the shell read as what they look like.
- `;` opens a comment in INI only after a space, and a password with ` ;` in it is cut, in colour alone.
