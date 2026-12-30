## Why

Closes #3374, a sub-issue of #3142.

With an app slow to draw, a tap on another field lost the letters typed just before it, and the first ones typed after it:
"abcdef" in one field, a tap on the other and "second" ended as "a" and "econd".

Android hands a view its touch ahead of everything that waits for the main thread, and what a keyboard types waits there, each
letter with the moment it came. So the tap moved the caret past letters typed before it, and the shell refused them as edits of a
field that was not being edited. The keyboard then heard of the field pressed after the next frame, and Android drops what the
connection it replaces still had to say, the letters typed after the tap included.

The general capability: **what a person types on Android is in the field that had the caret when they typed it**, as on iOS (#3371).

## What Changes

- **A touch takes its turn among the letters.** While a keyboard is on something being edited, a finger that lands or lifts waits in
  the main thread's queue at the moment it did, so what was typed before it is typed first. With nothing waiting its turn is at once.
- **The keyboard follows a touch without waiting for the frame**, when the touch moved the caret to another field.
- **What the keyboard types before it hears of that goes to the field pressed.** A composition the touch cut is shared: what stands
  where it stood is the first field's.
- **An app that is slow does not start the keyboard over in the middle of a word.** Starting it over costs what is typed until the
  keyboard hears, some tens of milliseconds, because Android drops what comes on a connection that was replaced. A person whose tap
  was answered late may be typing by then, so the connection they are typing through goes on, into the field pressed, until they
  pause for 400 ms. A field that hides what is typed, or that asks for another keyboard, does not wait. An app that answers in time
  starts the keyboard over at once, as before.

What stays out of reach: a key pressed in those tens of milliseconds when the keyboard does start over at once. The system drops it
before the app sees it ("on inactive InputConnection" in the log).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `phone-keyboard`: what the Android shell does with what is typed around a touch that moves the caret.
