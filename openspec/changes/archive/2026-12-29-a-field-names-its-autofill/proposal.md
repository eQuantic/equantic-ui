## Why

Closes #1762, a sub-issue of #190 (Flutter parity: the gaps that are work).

A field's kind implies an autofill: an e-mail field is offered the e-mail address, a telephone field the telephone. What a kind
does not say, a field cannot ask for: a name, a postal code, a password that is saved, the code a message just brought. A form of
those is typed by hand on every target, and a sign-in is offered no password, where the browser and the phone have them saved.
A field cannot refuse one either: the e-mail address of a guest is offered the person's own.

The general capability: **a field says what it is to be filled with, and each target asks for it in its own words**.

## What Changes

- **A new `Autofill`** in the vocabulary: a name and its parts, an organization, a title, an address and its parts, a username, a
  saved and a new password, a one-time code, a payment card, a birthday, and `None`.
- **`TextEntry`, `TextInput` and `FormInput` take `autofill:`**, null when nobody says so, which is what the kind implies.
  `TextInput(name, SetName, "Name", autofill: Autofill.Name)`. What is named wins over the kind's, and stands where a kind
  implies none: in a field that hides what is typed, and in one of several lines.
- **On the web** the field says HTML's own word for it, `autocomplete`, and `off` for `None`.
- **On an iPhone** the keyboard is told UIKit's `textContentType` for it.
- **On Android** the system's autofill sees the fields of a Photon screen, which it never did, those a kind implies included. It
  offers what it has for the one being edited, fills every field of the form it knows at one touch, and offers to save what was
  typed when the form leaves the screen.

- **A line being edited is drawn whole on every Android.** Found by the proof above, on the runner's x64 emulator: every field drew
  three dots in the place of what was typed. The realizer asked for the widest float where the contract writes infinity, and an
  x64 processor makes no width of it.

**A break, in the experimental track:** `eQuantic.UI.Native.Components.TextAutofill` goes, and `TextInputSession.Autofill` is an
`eQuantic.UI.Primitives.Autofill`. A shell of an app's own writes `Autofill.Email` where it wrote `TextAutofill.Email`. An app
meets nothing.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `text-entry`: the autofill a field names, the word each has in HTML, and the width a line being edited is asked for at.
- `phone-keyboard`: what the keyboard is told, and the fields Android's autofill sees.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `Autofill`, `TextEntry.Autofill`. The constructor widens.
- **Components**: `TextInput`, `FormInput` and the factories of the three.
- **Web and runtime**: the lowering of an entry and its twin.
- **Photon**: `TextInputSession`, the new `AutofillSession` that both phone shells may translate, the iOS keyboard, the Android
  view.
- **eqc, the SDKs, the templates**: nothing.
- docs/PRINCIPLES.md: the vocabulary speaks no target's language (`City` and `Region`, never `address-level2`), one platform-free
  session a shell only translates, and a switch with no default arm where a member with no answer would pass quietly.
