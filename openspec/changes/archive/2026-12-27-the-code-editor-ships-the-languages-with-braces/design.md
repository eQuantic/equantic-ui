## Context

A language reads one line and answers the state the next one starts in, a number. `CurlyBraceLanguage` holds that scan for C# and
TypeScript, with a flag for each shape one of them has: `HasVerbatimStrings`, `HasTemplateStrings`, `HasRawStrings`.

## Prior art

- **Flutter** ships no code editor and no grammar. Its samples are coloured by packages.
- **.NET MAUI and Blazor** ship none either.
- **CodeMirror's** legacy C-like mode is one tokenizer with a table for each language and a `hooks` object of functions keyed by the
  character a shape starts with. Its state is an object, so a raw string of C++ keeps its delimiter in it as text, and a nested
  comment is a function that closes over its depth. Its C++ mode asks for a delimiter of at most sixteen characters.
- **VS Code** reads TextMate grammars, one file of regular expressions for each language, and keeps the rules of editing apart in
  `language-configuration.json`. Rust's there closes no single quote by itself, because a lifetime opens with one.

What is ours: one scan and a table for each language, as CodeMirror has, with the shapes as virtual methods in place of flags, so a
ninth language adds a class and changes nothing in the scan. The rules of editing stay beside the words, in the class.

## Decisions

**A string is a start and a state.** `StringAt` answers where the text of a string starts and the state of what is inside it, and
`StringEnd` where a string in that state ends. The scan asks the same `StringEnd` for the line a string opens on and for the ones it
goes on over, so a language says each shape once. A flag for each shape would have been five more, and each one read in two places.

**An expression in a string is skipped whole.** `ExpressionEnd` says where Kotlin's `${…}`, PHP's `{$…}` and a template's end, and the
strings inside are read by the same scan, so `"${names.joinToString(", ")}"` is one string. The scan goes sixteen strings deep and
reads what is deeper as text. A line that nests thousands of them would otherwise take the stack of the server that draws it. An
expression may close nowhere on its line: it goes on over the next ones, or a regular expression in it holds a quote,
`${text.replace(/"/g, "")}`. The string around it is then read again as text alone, which finds its closing mark, and so is every
string after it on the line. Leaving it open coloured the rest of the file as a string, and reading each one again would take the
square of the line's length. Only the outermost string is read again, so the ones nested in it do not double the time.

**A mark that opens nothing is asked about once, or for a fixed count.** An attribute that does not close on its line was read to the
line's end to know it, so `AttributeEnd` answers -1 and the scan looks for no other there. The depth says both, the attribute's and the expression's, and a
scan answers it, since PHP leaves the code and comes back to it at every tag of a line. A run of Swift's hashes or C#'s dollars is
asked for a string at each, and no more than 255 of them are counted, which is Rust's own limit. A page draws what a visitor sent, and
a line of 32,000 `[[` took half a minute of the server that drew it.

**What the family shares is the base's.** The comments, the pairs and the three constants were written in each language, and an app's
own language that left them out had no comment command. They are the default now, and `SharedRules with { … }` changes one of them.

**The state stays a number.** `CodeHighlighter` compares it to know when an edit's colours stop moving. Rust and Swift count hashes
in it. A delimiter of C++ and the word of a PHP here-document are text, and go in as a number made from the text.
The other way was a table of the words seen, one number for each. A language is one object for every document of a process, so that
table would keep every word anyone typed, on a server for as long as it runs. Two words of one number would close each other's
strings: one pair in 268 million has one, and what it costs is a colour.

**Nested comments go down from zero.** One comment deep is `StateBlockComment` in every language, and each one more is the negative of
the depth, so no depth meets the numbers of the strings.

**A quote in Rust is a lifetime unless a character closes it.** `'a'` is a character and `'a` a word. The quote does not close itself
when typed, as in VS Code.

**PHP is a page.** What stands outside `<?php … ?>` is markup, coloured by `CodeLanguages.Xml`. A file starts outside and a snippet of
an article starts inside, with no tag. The first line says which: one that starts with a tag is a page's, since code never starts so.
A page whose first line is plain text is read as code until its first `?>`. A here-document closes on a line that starts with its
word. The script and the style of a page wait for HTML (#3090).

## Risks

- A shape a language has and this does not read (Swift's regular expressions, a here-document in the middle of a line) is coloured as
  operators and names, and never stops the scan of the next line.
- The served runtime grows by the eight classes in the code editor's own module. A page with no code editor fetches none of it.
