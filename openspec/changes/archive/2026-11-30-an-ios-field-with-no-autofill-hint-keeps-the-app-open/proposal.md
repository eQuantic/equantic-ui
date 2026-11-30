## Why

Closes #2047, a sub-issue of #1587.

On iOS the phone's keyboard closed the app the first time a caret landed in a field that asks no autofill. `PhotonKeyboard.Configure` set `UITextView.TextContentType` to `null!` for a plain, number or decimal field, for an obscured field of any kind, and for a code surface. UIKit's property is nullable and nil is its default, but the .NET binding declares it non-null and its setter checks the handle, so the setter threw `ArgumentNullException` before reaching UIKit, and the exception left the frame callback uncaught. The Wallet's Detail screen, whose sheet puts the caret in its amount field on the first frames, closed at launch. The line came with #1768.

`Configure` runs only when the caret lands somewhere (`Began` or `Retargeted`), so a screen with no focused field was spared, and `check-ios-launch.sh`, which launched only the Wallet's first screen, passed.

## What Changes

- `TextInputSession` says the autofill the field asks for, `TextAutofill.None`, `Email`, `Phone` or `Url`: the one its kind names, and `None` for an obscured field, a kind with none and a code surface. A shell reads an answer, never a missing value, and a test reads the decision without the iOS runtime.
- The iOS shell sets the three real hints through the binding and, for `None`, sends nil to the Objective-C setter (`setTextContentType:`) through the shell's own `objc_msgSend` wrapper, so UIKit goes back to its default and a plain field after an e-mail one does not offer the e-mail again.
- `check-ios-launch.sh` launches the Wallet's Detail screen after its first one, reads the log of the process it launched by its id, and fails when the line only a surviving process prints is missing.

Parts reached: the native components (`TextInputSession`, the new `TextAutofill`) and the iOS shell (`PhotonKeyboard`). The experimental surface gains `TextAutofill` and `TextInputSession.Autofill`; nothing is removed and nothing breaks. The Android shell describes its input type from the kind and never handed a null, so it does not move.

## Principles

- 9, the structural fix: the decision is a value of its own in the session, so no shell can hand its platform a missing value, rather than a guard at the one call that threw.
- 7, a guard that fails: the launch check now reaches the screen where the keyboard is configured, and fails on main's code.
