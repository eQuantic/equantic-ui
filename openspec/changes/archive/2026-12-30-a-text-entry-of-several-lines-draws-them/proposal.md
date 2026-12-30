## Why

Closes #2925, a sub-issue of #190 (Flutter parity: the gaps that are work).

`TextEntry` takes `lines`, and Photon measures that many: the field is as tall as they are and holds one. Its text is drawn on a
single line, a break and all, sliding left as the caret goes. Enter submits it, a paste loses its breaks, a press looks for a
column and not for a line, and an input method opens at the first line. In a browser the same node is a `<textarea>`, which does
all of it, so the same page takes a message in one target and not in the other.

On the web an entry of several lines with an `onSubmit` has a defect of its own: Enter calls it and the browser writes the line
as well.

The general capability: **a text entry of several lines is edited by its lines, the same way on every target**.

## What Changes

- **The text is drawn on its lines on Photon**, wrapped to the width of the field and broken where it has a break. What goes
  past the field's height scrolls inside it, by the wheel, by a finger, and to keep the caret in view.
- **Enter writes a line, and Ctrl+Enter, ⌘Enter on a Mac, submits**, on the web and on Photon. A paste keeps its breaks. A field
  of one line is as it was: Enter submits it, and a paste in it is one line.
- **The keys and the pointer read the lines.** The arrows go up and down a line and keep their column, Home and End go to the ends
  of the line, and a press puts the caret on the line and the column under it.
- **The selection and a composition's underline are drawn on each line they cover**, and an input method opens at the line of
  the caret. A page taller than what a phone's keyboard leaves shows the line being typed.
- **A finger on such a field may scroll it**, so the keyboard opens when the finger lifts without having moved.
- **A measured line says which stretch of the text it holds** (`MeasuredLine.Start`, `End`), which is what all of it reads.

**BREAKING**: `onSubmit` of an entry of several lines is no longer called by Enter alone, on either target. `MeasuredLine` takes the
two ends, so a text measurer of an app's own states them.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `text-entry`: what an entry of several lines draws, and what its keys, a press and a submit do.
- `text-measurement`: the stretch of the text a measured line holds.
- `phone-keyboard`: a finger on it, the action key, an attached keyboard's arrows, and the line being typed above the keyboard.

## Impact

- **Photon** (`eQuantic.UI.Native.Framework`, `eQuantic.UI.Native.Components`): the entry's paint, the host's keys, press, paste
  and caret rectangle, and `PhotonRealizer.Realize`, which takes two facts more of the caret.
- **Shells**: CoreText, Android's `StaticLayout` and DirectWrite each say the stretch of a line. The keyboards read it through the
  host: an iPhone's hands over the keys that walk the lines, and Android's changes nothing.
- **Runtime**: the entry's `keydown`.
- **eqc, the SDKs, the templates**: nothing.
- **An app that upgrades** and sends a message by Enter from a field of several lines sends it by Ctrl+Enter, or by a button.
- docs/PRINCIPLES.md: one behaviour for one node on every target, held by one table of keys.
