## Prior art

**Flutter** (`widgets/editable_text.dart`, `rendering/editable.dart`, `widgets/default_text_editing_shortcuts.dart`). One
`EditableText` for one line and for many. A single paragraph is laid out at the width of the field, and the caret, a press and
the selection ask it for boxes. A position in the text carries a `TextAffinity`, since a soft wrap gives one index two places.
The arrows walk a `VerticalCaretMovementRun`, which keeps the column until the selection changes by another way, and past the
first or the last line the caret goes to the end of the text on every platform. `_getOffsetToRevealCaret` scrolls a field of
several lines by the least that shows the caret's line. In a field of several lines the newline action does nothing but write
the line: `onSubmitted` is not called, and an app that wants a chord binds it with `Shortcuts`. A tap moves the caret and opens
the keyboard when the finger lifts, and a drag scrolls.

**Blazor** (`Web/src/Forms/InputTextArea.cs`). A `<textarea>`: the browser does all of it, and Enter is a line. It has no submit.

**.NET MAUI** (`Core/Editor/Editor.cs`). `Editor` is the platform's own control on each target. Its `Completed` is raised when
the editing ends, and Enter is a line.

**What we take and what we do differently.** Flutter's behaviour: the affinity, the column kept while the arrows walk, the ends
of the text past the first and the last line, the least scroll that shows the caret, and the tap on the lift. Two things
differ. The lines are kept as lines, and not as one paragraph, since `ITextMeasurer` already answers them and a raster of a
long text would be drawn again at every key. And the chord submits, because `onSubmit` is a parameter of the same node and an
app that gives it to a field of several lines means something by it: here it says the same thing on every target.

## Goals / Non-Goals

**Goals:** a `TextEntry` of several lines on Photon is edited as a browser's `<textarea>` is, and one that has an `onSubmit` says
the same on both.

**Non-Goals:** a field that grows with what is typed (`minLines`). The keys of one line that are the same in several: a word at a
time, and a step over a character of two code units. Page Up and Page Down in a field.

## Decisions

### The measurer says where each line starts and ends

`MeasuredLine` had a width and nothing that says which words it holds, so nobody but the measurer could tell the line of a
character. It takes `Start` and `End`: the break is on neither line, the spaces a wrap falls on belong to the line they end,
and a text that ends in a break has one empty line more, which is where the caret stands after Enter. Each platform answers it
from its own layout, so what is drawn, pressed and walked is what the platform broke, and one contract asks every measurer.
Alternative: break the text in the framework, by asking the measurer for one width after another. Rejected: it would be a second
breaking of lines, which disagrees with the platform's on the scripts that have no spaces.

### The field keeps the lines it drew

A key may arrive before the frame that shows the one before it. So the lines are kept on the field's position with the width and
the type they were broken at, and the host breaks the text it holds by then the same way. A frame that draws the same text
measures nothing.

### Each line is a raster of its own

The one-line path has a raster, a selection band and a caret. A field of several draws the same for each line in view, from one
hand (`EntryPaint`). A key changes one line and draws one again, and a text of a thousand lines draws the ones in sight.
Alternative: the text as one raster, as a `Text` is. Rejected: each key would raster the whole, and a long one passes the
largest texture a phone takes.

### The field is a scroll view

Its text state is a scroll state, and a field that overflows gives the frame a scroll region. The wheel, a finger, a fling and a
page around it that takes what it leaves are then the ones of every scroll view. The caret is brought into view only on the
frame after it moved, so a person who scrolls away to read stays there until the next key.

### A caret at a wrap has two places

The end of a wrapped line and the start of the next are one index. The host keeps which one, as Flutter's affinity: End and a
press past the end of the line stand at its end, and every other move stands at the start of the next.

### Enter writes and the chord submits

An entry of several lines that has an `onSubmit` called it on Enter in both targets, and on the web the line was written as well.
Enter is a line in every multiline field of the prior art, and on a phone there is no other key for it. The chord with Ctrl, or
⌘, submits, as in the message boxes that have one. A phone's action key, on the few keyboards that show one beside Enter,
submits too.
Alternative: `onSubmit` is never called in several lines, as in Flutter. Rejected: the app would have a parameter that is
silently nothing, and no other way to hear the chord of the entry.
Alternative: Enter submits where there is an `onSubmit`, and Shift+Enter writes. Rejected: a phone has no Shift+Enter, so the
field would have several lines and no way to write the second.

### A finger opens the keyboard when it lifts

A field of one line takes the caret as the finger goes down. One that scrolls can't: every scroll that began on the text would
open the keyboard. A finger on a field of several lines waits for the lift, and one that moved scrolls the field, or the page
where the field has nowhere to go. A mouse and a pen are as they were, and select as they drag.

### What the two targets are held by

One table, `tests/e2e/fixtures/field-keys.json`: a sequence of keys and what they leave. The browser types it in Chromium and in
Firefox, and Photon in the same screen compiled from the same file. It leaves out what the browsers do not agree on, which is
what an arrow does past the first and the last line.

## Risks / Trade-offs

- [An app that submits a field of several lines by Enter stops submitting] → it is in the migration notes, and it wrote a line
  into the field on the web each time.
- [Home and End differ on a Mac, where they scroll a browser's page] → on Photon they go to the ends of the line on every
  system, and with ⌘ to the ends of the text.
- [A field that hides what is typed and has several lines] → `TextInput` refuses it. A bare `TextEntry` draws its dots on one line.
