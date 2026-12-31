## Why

Closes #3432, a sub-issue of #195 (one text-editing protocol across hosts).

On a phone with no keyboard attached nobody can paste into a `TextEntry`, nor select, copy or cut what it holds. Photon draws the
field itself, so nothing of the platform's own text view is there to answer a finger. A press puts the caret, a drag on one line
selects with nothing to do with the selection, and a finger held on the text opens nothing. Copy and paste are reached by the
chords of an attached keyboard alone. A code sent by message, an address and a password from a password manager all have to be
typed by hand.

The general capability: **the text of a field is selected, copied, cut and pasted with a finger, as in the platform's own field**.

## What Changes

- **A finger held on a field takes the word under it**, and so do two quick touches. Three take the whole text. When the finger lifts, the
  platform's own menu opens over the selection with Cut, Copy, Paste and Select all, each only when it has something to do. An
  empty field offers Paste when the clipboard holds text. A touch on the caret opens the menu too.
- **The ends of a selection are moved with the finger**, by a handle at each, and so is the caret. A field of several lines, and a line
  longer than its field, scroll when the finger goes past their edge.
- **A finger on a field may be there to scroll**, whatever its lines: the caret goes there, and the keyboard opens, when the finger
  lifts without having moved. It was so for a field of several lines alone.
- **What is pasted goes the way typed text goes**, and so does a cut: `OnChanged` is called once, and a field of one line keeps one line.
- **An obscured field offers Paste and Select all alone**, and a hold, a double touch or a double click takes all of it, so nobody
  reads where its words end. **A field that is only read offers Copy and Select all alone**, and opens no keyboard.
- **A line longer than its field stands still** while the caret moves inside what is shown, and a press on it finds the character
  that is drawn there. It found the one that would be there with the line unscrolled.

An app writes nothing for any of it.

## Capabilities

### New Capabilities

- `touch-selection`: what a finger does to the text of a field on Photon, the handles, and the menu.

### Modified Capabilities

- `phone-keyboard`: a finger on any field may be there to scroll, and a field that is only read opens no keyboard.
- `text-entry`: where a line longer than its field stands, and a double click on an obscured entry.

## Impact

- **Photon** (`eQuantic.UI.Native.Components`, `eQuantic.UI.Native.Framework`): the host's presses, the entry's paint, and what the
  host says of the menu. The API is new members of `PhotonHost` and the types they answer with, all of the experimental track.
- **Shells**: iOS and Android open the menu, say how many touches came one after the other, and answer whether the clipboard holds
  text without reading it. On Windows a finger selects and has the handles, and its shell opens no menu.
- **`eQuantic.UI.Sdk.Native`**: every iOS app's `Info.plist` gets `CFBundleAllowMixedLocalizations`, so what the system writes in the app
  is in the language of the phone. An app whose own `Info.plist` holds the key keeps its answer.
- **eqc, the runtime, the web realizer, the web's SDK, the templates**: nothing. A browser's field does it already.
- **No break**: no member goes. A person who dragged a finger along a field of one line to select in it now scrolls the page there.
- docs/PRINCIPLES.md: no artifact of a platform for the developer, and no realizer that knows a component of the catalog.
