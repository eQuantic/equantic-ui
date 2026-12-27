# A class of the Mac's shell stands under AppKit's, for whichever thread asks first

## Why

`PhotonContentView.Register()` took `NSView` from the Objective-C runtime, which knows it only once AppKit is loaded.
Asked before that, the parent is nil, so the class it registers is a root one that answers no message, and the first
message sent to it spins a core for good (#2843). An app's window loads AppKit first, so no app meets it. The native test
suite does: `TheContentIsAGroup_WhoseFocusedElementHoldsTheKeyboard` run alone never ends, and on 2026-12-26 one such run
held this machine's build lock for 3 h 40 min.

The same member, and `PhotonAccessibility.ElementClass()`, kept the class in a static field before registering it, so a
second thread that asked meanwhile was handed a class with no methods yet (#3109).

## What Changes

- `AppKit.Subclass(superclass, name)` makes a class under one of AppKit's: it loads AppKit first, and it throws, naming the
  class, where there is no parent to stand under or the name is taken.
- The view's class and the accessibility element's are made by it, once in a process, and handed out registered, whichever
  thread asks first.

## Capabilities

### Modified Capabilities

- `native-callbacks`: a class the macOS shell registers is whole before anything is sent to it.

## Impact

- `eQuantic.UI.Native.Shell.MacOS`, internal members only. No public surface moves, and an app draws and behaves as it did.
- Principles (`docs/PRINCIPLES.md`): an instrument that fails beats one that hangs.
