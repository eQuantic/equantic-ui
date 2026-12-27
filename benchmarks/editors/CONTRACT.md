# What the three pages implement

One route, `/`, with the document and the setup in the query: `/?doc=1000`, `/?doc=20000&setup=defaults`. The harness finds
everything by element `id`, as in [the frameworks' contract](../apps/CONTRACT.md), and types into whatever holds the
keyboard.

## The documents

`shared-data` generates them from the seed, so every page and every run holds the same bytes.

| `doc` | what it is |
|---|---|
| `1000`, `20000`, `100000` | Python with that many lines: classes, methods, comments and strings, 34 characters a line on average. The middle line is blank, and what is typed goes there |
| `long-line` | 200 lines of the same, whose middle line is a list of 9,900 characters. Monaco as it ships stops drawing a line at 10,000 |
| `chinese` | 1,000 lines with Chinese in the names, the comments and the strings, and the same blank middle line |

## The page

| id | what it is |
|---|---|
| `editor` | the editor, 960 by 600, holding the keyboard as soon as it can take a key |
| `state` | what `read` last wrote |

## The gestures

A button each, so that no editor is driven by another's shortcut. Each does it through its own editor's API.

| id | what it does |
|---|---|
| `middle` | the caret at the end of the middle line, which is brought into view, and the keyboard in the editor |
| `end` | the same for the last line |
| `carets` | 100 carets, one at the start of each line from the middle one on, the last the main one |
| `replace` | every whole word `value` becomes `amount` |
| `undo` | one step back |
| `close` | the editor leaves the page, and everything of it is let go |
| `read` | writes `lines=… length=… hash=… caret=line:column carets=…` to `state` |

`hash` is FNV-1a over the text's UTF-16 units, with `\n` between lines. The line and the column of the caret count from 0,
the column in UTF-16 units, and they are the main caret's.
