## Why

Closes #3371, a sub-issue of #3142.

On iOS, words typed quickly were lost, in two ways.

A sentence typed as the keyboard opened ended as its first word. Having corrected "One" to "one", UIKit asked at every later
space to put "one" over everything up to the caret, so each word went as it was finished. An ordinary `UITextView` given the
focus by code, as Photon's hidden one is, loses them the same way, and one focused by a tap does not.

With an app slow to draw, a tap on another field moved the caret at once and the keyboard heard of it at the next frame. What was
typed in between was sent for the field the caret had left, and what UIKit still held was typed while the shell wrote the new
field's state, which the shell ignored.

The general capability: **what a person types on an iPhone is in the field that had the caret when they typed it**.

## What Changes

- **A correction that only takes back the words typed after it is refused.** The words stay, and so does every other correction.
- **The keyboard follows a touch without waiting for the frame**, when the touch moved the caret to a field.
- **The field the caret left takes the letters typed before the touch** that UIKit had not handed over yet, before a button's
  handler runs, for one that sends them.
- **What UIKit types while the shell writes a state is read back**, and typed at the caret.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `phone-keyboard`: what the iOS shell does with a correction that takes words back, and with what is typed around a touch that
  moves the caret.
