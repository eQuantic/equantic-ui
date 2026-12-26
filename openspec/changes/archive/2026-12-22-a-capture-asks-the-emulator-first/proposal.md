## Why

Closes #2654.

`scripts/capture-readme.sh android` sometimes took the README's pictures with the emulator's real clock, and said
nothing. It allowed the status bar's demo mode and commanded it on the next line. The bar notices the setting a moment
later and drops a command that comes before, so the clock's command was lost and a later one still put the bar in demo
mode: a bar in demo mode, with the real time. Two more pictures nobody asked for came out of the same runs, on an
emulator just booted: the splash screen, whose icon has colours enough to pass for a drawn screen, and the icon of a
notification, which Android 16 no longer hides when the demo mode is told to.

## What Changes

- The script asks the status bar whether it allows its demo mode before it commands it, and reads back that it is in it.
- It takes no picture while the system's splash screen is up, or before the app's own window is.
- It hides the notifications' icons with the status bar's own flag, and puts them back.
- Each question is asked for up to a minute, and one that is never answered fails the target by name, with the
  emulator's settings put back.
- It refuses an emulator older than Android 12, whose status bar cannot be asked, before it builds anything.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `working-agreement`: what an Android capture reads back before it is taken.

## Impact

- **`scripts/capture-readme.sh`** and its check in CI, `scripts/check-capture-readme.sh`. Nothing an app gets changes.
