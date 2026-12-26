# Proposal

Closes #3035, a Bug under #419 (the code editor).

## Why

The lexers of the code editor's JSON, XML and Python skip whatever `char.IsWhiteSpace` accepts, which is Unicode's
White_Space property. That is C#'s set. JSON (RFC 8259, section 2) and XML (1.0, production S) allow space, tab, line
feed and carriage return, and Python allows space, tab and form feed between the tokens of a line. So the editor
coloured as right a file its own parser refuses: a JSON string followed by a no-break space and a colon was a key, an
XML name followed by one and `=` was an attribute, and a Python name followed by one and `(` was a call. A no-break
space is what code pasted from a web page brings.

## What Changes

- **The engine** (`eQuantic.UI.Code`, and its twin in the runtime). `JsonLanguage`, `XmlLanguage` and `PythonLanguage`
  each skip their own language's white space. A character they do not skip is read as any other character with no meaning
  there.
- **C# and TypeScript keep `char.IsWhiteSpace`.** Measured over every UTF-16 code unit, it is C#'s white space and new
  lines exactly. Roslyn adds U+001A and U+FEFF to it, and tsc adds U+200B and U+FEFF: characters with no width, for
  which a hook on the public `CurlyBraceLanguage` would buy no difference a reader sees. U+0085, which a JavaScript
  engine refuses, is white space to tsc.

For a developer using the SDK: nothing to write. A `CodeEditor` or a `CodeBlock` stops colouring such a name as a key, an
attribute or a call, the same on the web and on Photon. No public or developer surface moves.

It follows `docs/PROVING.md`: the sets are measured against a parser of each language, and both targets are asked for
every code unit.

## Capabilities

### New Capabilities

- `code-languages`: what the code editor's lexers read, beginning with the white space each language skips.
