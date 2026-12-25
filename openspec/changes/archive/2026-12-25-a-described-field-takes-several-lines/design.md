## Prior art

**Flutter** (`material/text_field.dart`, `material/input_decorator.dart`). `TextField` has `maxLines` and `minLines`: one line by
default, a field that grows between the two when both are given, and one of a fixed height when they are equal. It refuses a
field that hides its text and has more than one line (`Obscured fields cannot be multiline.`). A field of several lines asks
the keyboard for a newline, so Enter writes one and `onSubmitted` is not called. Its decorator lays the text, the hint, the
prefix's and the suffix's text on one baseline, the first line's, and centres `prefixIcon` and `suffixIcon` in the whole
height of the container.

**Blazor** (`Web/src/Forms/InputTextArea.cs`). A component apart from `InputText`: a `<textarea>` whose rows are the DOM's
attribute, passed through. It draws nothing around it.

**.NET MAUI** (`Core/Editor/Editor.cs`). A control apart from `Entry`: `Editor`, as tall as its layout makes it, or as its text
with `AutoSize`. It has no icon and no affix.

**What we take and what we do differently.** Flutter's: one field, whose lines are a parameter, and its refusal. One number and
not two, because `TextEntry.Lines` is already the field's height, on both targets. And the icons stand on the first line with
the affixes, where Flutter centres them in the box: beside eight lines, a glyph half-way down names no line, and a clear
button moves away from the text it clears as the field grows.

## Goals / Non-Goals

**Goals:** a described field of a given number of lines, on the web and on Photon, that is the same field in everything else.

**Non-Goals:** a field that grows with what is typed. What is typed in several lines on Photon: the text wrapped, the caret by
line, Enter (#2925). A field of an editor's kind, which is `CodeEditor`.

## Decisions

### One line is the field as it was

With `lines: 1` the tree the field builds is the one it built: a row as tall as the box, which centres what it holds. Every pin
of a field, on both targets, is the proof. With more, the box hugs a row that aligns its children to the top, and has the field
of one line's height as its least.
Alternative: one tree for both, the row always aligned to the top. Rejected: every field of every page would be written again,
with one box more around each part, to draw what it draws today.

### The first line is a field of one line

A field of one line centres its text in the height the ladder gives it, inside its border. A field of several starts its text at
that same place, by a padding above of half of what the line leaves, and the same below its last line. So a form's fields share
one line of text across a row, a page that changes a field's lines moves nothing above it, and the box is exactly the lines
after the first taller.
The border of the focus is thicker, and takes its extra from the horizontal padding today. It takes it from this one too, since
both are measured from the inside of the border. Where a large text size leaves the line no room inside the thicker border, the box
at rest keeps that border's extra as padding, so the focus still moves nothing.
Alternative: a padding of the theme's own, `InputTheme.PaddingY`. Rejected: it would be a second number for what the height
already says, and the two would disagree when a theme changes one.
A theme whose body type follows the window has a line that is known only where it is drawn. The padding is measured from the
line the style says, so in such a theme the first line stands off the centre by half of the difference.

### What stands beside the text has a cell of that height

The leading node, the affixes and the trailing node are each put in a row as tall as a field of one line is inside its border,
centred. It is the box they have in a field of one line, so a node taller than the text, a 40dp button, stands beside the first
line as it does there, and pushes nothing.
Alternative: align each to the top. Rejected: a glyph of 20dp and a line of 24dp would share an edge and not a middle.

### The focus is the node's when the field becomes another control

An app that gives a field more lines as its text grows swaps an `<input>` for a `<textarea>` under the hands of the person
typing, and the browser drops the focus with the element. On Photon the entry stands under one box more, which is another
position. In Flutter a `TextField` whose `maxLines` changes keeps the focus and the caret, because its `FocusNode` and its
controller hold them and not what is drawn. So the `Focus` stands around that box and its node stays, and the focus manager, the
one both targets run, answers a move onto the field now under the node, which the realizer lands on with the caret and the
selection it had. No node hears that the focus left: a form that checks a field as it is left would show an error in the
middle of a word.
It applies to a field that takes the place of a field, each its node's only stop. A button in the place of a button may be
another action, and a press meant for the first one would run it.
Alternative: the browser's reconciler hands the focus from the element it replaces to the new one. Rejected: it holds for the web
alone, and the element that comes in is a box around the new field, not the field.

### The renderer writes the line break, not the entry

The HTML parser drops a line break that comes right after `<textarea>` or `<pre>`. The value of a field that quotes a message
starts with one: the server's page showed the field without it, the browser's twin wrote it, and an edit before the page was
taken over would have lost it. `HtmlRenderer` is the one writer of HTML text, so it writes one more when the content of either
element starts with one. The browser builds its elements with no parser, and needs nothing.
Alternative: the entry's lowering writes it. Rejected: the tree would hold a value that is not the field's, and the twin would
have to write the same wrong one.

## Risks / Trade-offs

- [Firefox drew a `<textarea>` taller than its rows where its scrollbar takes room] → the browser spec measures the box in
  Firefox and in Chromium. Firefox 146 draws the rows and nothing more, and gives the element a margin of 1px above and
  below, which the entry of several lines takes away.
- [A person drags the corner of a `<textarea>`] → the box hugs the entry, so it grows with it, and is never less tall than a
  field of one line.
