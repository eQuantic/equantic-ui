## Why

Closes #3088, #3089 and #2799, the last of the languages the code editor ships (#3082).

A query, a deploy script and a file of settings are what an admin screen edits, and all of them are plain text today. So is what a
README and an issue show most after C#: a command for a terminal, a pipeline in YAML, an `appsettings` in TOML.

## What Changes

- `CodeLanguages` gains `Sql`, `Shell`, `PowerShell`, `Dockerfile`, `Toml`, `Ini`, `Properties` and `Yaml`, found by name and by
  extension.
- What a string and a here-document hold in a shell and in PowerShell is coloured: `$name`, `${name:-a}`, `$(command)`.
- What a `RUN` of a Dockerfile holds is the shell's, over the lines it goes on, and the list of a `CMD ["a"]` is JSON's.
- Enter follows the words that open and close a block, `then` and `fi`, `BEGIN` and `END`, and what a list of YAML goes on with.
- A section of a file of settings folds, and so does a list of YAML that stands right under its key.
- The front matter of a Markdown document is coloured as the YAML it is.
- `ICodeLanguage` gains `EndsBlock` and `BlocksOf`, `OpensBlock` is told the state its line starts in, and `CodeStringStop` says a name in a string beside an expression.

**BREAKING**: `CodeStringStop.Opens`, a `bool`, is `CodeStringStop.Kind`, a `CodeStringStopKind`: `false` is `Closes` and `true` is
`Opens`. `ICodeLanguage.OpensBlock` takes the state the line starts in as a second argument.
