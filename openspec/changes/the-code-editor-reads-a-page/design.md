## Context

`ICodeLanguage.Tokenize(line, state, into)` reads one line and answers the state the next one starts in. `CodeHighlighter` keeps that
number for each line and stops re-reading a file where it stops changing. PHP already holds a page in it, by packing the markup's
state in the high bits, and it reads the script and the style of that page as text.

## Prior art

- **Flutter**, **.NET MAUI** and **Blazor** ship no code editor and no grammar.
- **CodeMirror 5** keeps an object for a state. Its `htmlmixed` mode holds the inner mode and that mode's own state in it
  (`localMode`, `localState`), and its `markdown` mode does the same for a fence.
- **VS Code** (TextMate) keeps a stack of rules, and an embedded language is a rule on it that names the language, which the editor
  asks for the comment and the pairs at the caret. Its CSS, HTML and Markdown configurations have a block comment alone, and ⌘/ then
  wraps the selected lines in one.

What is ours: a state that is a value, so the highlighter compares two of them as it compared two numbers, and nothing about a
document is kept outside it.

## Decisions

**A state is a value that may hold another.** `CodeState` is a record: the language's own `Value`, the language held (`Inside`) with its
own state (`Inner`), and the string an expression stands in (`Around`) with the brackets open in it (`Open`). The other way was a table with a number for each combination seen. A raw string of C++ has its delimiter in its state, so that table would
keep an entry for each delimiter anyone typed, on a server for as long as it runs. A number converts to a state and the small ones are
kept, so a language that holds nothing allocates nothing.

**An expression in a string is code.** A string that meets one puts itself around it, and the bracket that closes the expression takes
it back. `Open` holds the brackets open in the expression by their characters, since the colon of `{(a ? b : c):N2}` ends the C#
expression only where none is open. This replaces the reading that skipped an expression whole, and the second
reading of a string whose expression closed nowhere on its line. It stops at sixteen deep, where what is deeper is text, so a line
cannot take the stack or the memory of the server that draws it.

**The language of a place is the innermost one there.** The highlighter answers it, from the state the line starts in and, where the
line holds a change of language, from the line read to the column. What is typed, the pairs and the words to complete follow the caret's
language. Enter and the comment follow the line's, which is the one its first character is in, or the page's where that character
opens or closes what it holds: a comment put before `</script>` is the page's. The size of a tab and the guides stay the document's.

**A language says where a block opens.** `OpensBlock`, `ClosesBlock` and `Continues` are asked by Enter, and answer from
`CodeLanguageRules` unless the language says otherwise. A list of characters could not say that `<br>` opens nothing and `<div>` does,
or that the line after `2. b` starts with `3. `.

**The brackets are counted in the language of the line.** What is held starts with none open, and the document's own go on after it,
so the brace a page of PHP opens before its markup pairs with the one that closes it after.

**One comment for the lines selected.** In a language with a block comment alone, ⌘/ wraps from the first character of the first line
that is no space to the end of the last, and takes the marks off when they are there. A comment for each line would be the other way,
and a paragraph of Markdown would come out as six.

**A language may say its folds.** `ICodeLanguage.Folds`, null by default, asked where the editor asked the indentation and the app gave
no provider of its own. A heading's body is not indented, so nothing else can find it.

**A heading has a weight, not a size.** Every line of the editor has one height and every column one width, so `Strong` and `Heading`
are bold and `Emphasis` is slanted, in the same face at the same size. Both are measured where the column is, and a face whose bold or
whose slant is not as wide draws the regular one.

**HTML is not XML.** `br`, `img` and the other void elements close by themselves, so a line that ends with one indents nothing. Enter
between `<div>` and `</div>` opens a line inside, as VS Code does. `xml`, `csproj` and `svg` stay XML.

## Risks

- A fence names a language by a word, and a word nobody knows is plain text. That is what the registry answers already.
- A bold face whose advance differs from the regular one would move the columns, so it is not drawn. A server measures nothing and
  writes the weight, and a browser whose face is one of those takes it off when it draws.
- The language at the caret is read from the start of its line, once for each place asked about. A key in a very long line of a page
  reads that line once more.
