## Why

Closes #3085, #3086 and #3090, a part of the languages the code editor ships (#3082).

A README, a style sheet and a page are among the first files a person opens, and none of them reads as what it is. `md` and `css`
answer plain text, and `html` answers XML, so a style or a script inside a page has no colours of its own.

They come together because a page and a README each hold another language, which nothing here can say today: the state a line hands
the next one is a number, and it belongs to one language.

## What Changes

- `CodeLanguages` gains `Markdown`, `Css` and `Html`, found by name and by extension.
- The state a line hands the next is a `CodeState`: a number, and the language held inside with its own state, as deep as the page goes.
- What a fence of Markdown holds is coloured in the language the fence names, and what a `<style>` and a `<script>` hold as CSS and
  JavaScript.
- An expression inside a string (`${…}`, `$"{…}"`, `\(…)`) is coloured as the code it is, over lines too.
- Enter, the pairs and the comment command follow the language the caret is in, so ⌘/ in a `<script>` writes `//`.
- The comment command works in a language that has a block comment alone: it wraps the lines of the selection in one, and takes it off.
- A heading of Markdown folds what is under it, and Enter in a list goes on with the list.
- Three kinds of token, `Heading`, `Strong` and `Emphasis`, which a theme colours and the code draws with a weight and a slant.

**BREAKING**: `ICodeLanguage.Tokenize` takes and answers a `CodeState` in place of an `int`. A number converts to one, so a language
that keeps none changes its signature alone. A theme that answers every `CodeTokenKind` by hand has three more.
