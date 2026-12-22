## 1. The session says the autofill

- [x] 1.1 `TextAutofill` (`None`, `Email`, `Phone`, `Url`) and `TextInputSession.Autofill`: the kind's own, `None` when the field is obscured, for a kind with none and for a code surface (whose kind the session already reads as `Text`)
- [x] 1.2 Check: `PhoneKeyboardTests.TheSession_SaysTheAutofillAFieldAsks_AndNoneIsAnAnswer` walks a plain, e-mail, phone, URL, number, decimal, obscured e-mail and password field with Tab, and fails with an `Autofill` that ignores `Obscure`

## 2. The iOS shell hands UIKit an answer

- [x] 2.1 `PhotonKeyboard` sets `EmailAddress`, `TelephoneNumber` and `Url` through the binding, and sends nil to `setTextContentType:` for `None`, with a comment saying why the binding cannot
- [x] 2.2 Check: on an iPhone simulator with iOS 27.0, `SIMCTL_CHILD_screen=Detail` launches the Wallet: main's code prints the uncaught `ArgumentNullException` from `UITextView.set_TextContentType` and the app is gone; with 2.1 the process stays up, and its screenshot shows the sheet with the caret in the amount field and the keyboard open

## 3. The launch check reaches the keyboard

- [x] 3.1 `check-ios-launch.sh` launches the Detail screen after the first one, reads the log of the launched process by its id, and fails when its last-frame line is missing
- [x] 3.2 Check: the script exits 1 on main's build and 0 with the fix; CI's `samples` job runs it on the branch, both launches presenting 60 frames

## 4. Documentation

- [x] 4.1 A ledger entry under `docs/ledger/`, citing #2047
