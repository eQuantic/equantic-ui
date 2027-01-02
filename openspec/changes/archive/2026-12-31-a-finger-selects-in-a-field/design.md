## Prior art

**Flutter** (`widgets/text_selection.dart`, `widgets/editable_text.dart`, `widgets/system_context_menu.dart`,
`cupertino/text_selection.dart`, `material/text_selection.dart`, and the iOS embedder's `FlutterTextInputPlugin.mm`). Flutter draws its
fields too, so it met the same problem. A tap is answered when the finger lifts. A long press takes the word under it, grows by words
while the finger moves, and opens the toolbar when it lifts. A double tap takes the word, a triple one the paragraph. The handles are
drawn by the framework in an overlay, in two shapes, Cupertino's bar with a ball and Material's drop, with a hit area of 48 however
small the drawing. A dragged handle keeps the finger's distance to its line, and one end never crosses the other on Android. The
toolbar was drawn by the framework as well. From iOS 16 a paste chosen in it asked the person "Allow Paste" each time, since the
system could not know that a person chose it, so Flutter added `SystemContextMenu`: the engine presents UIKit's
`UIEditMenuInteraction` over the rectangle of the selection, with the actions UIKit suggests, and the system runs them. It needs
a text input connection, so a field that is only read falls back to the drawn toolbar. Cut and Copy are left out of an obscured
field, and Cut and Paste out of one that is only read. A paste replaces the selection and leaves the caret after it.

**.NET MAUI** (`Core/src/Platform/iOS/MauiTextField.cs`, `Core/src/Platform/Android/MauiAppCompatEditText.cs`). `Entry` and `Editor` are
the platform's own controls, so the handles and the menu are the platform's and MAUI writes nothing for them. It costs what a
platform's control costs: one look per platform, and none of the framework's own drawing inside it.

**Blazor** (`Web/src/Forms/InputText.cs`). An `<input>`, and the browser does it.

**What we take and what we do differently.** Flutter's gestures, its hit area, the distance the finger keeps to the line and which
command goes with which field. The menu is the system's on both phones and never one of ours, where Flutter draws Android's and
falls back to a drawn one on iOS: a system menu is in the phone's language, looks as the phone's version of it does, reads to a
screen reader, and on iOS is the one that pastes without asking. So there is one path and no second look to keep. A field that is
only read has it too, since the menu hangs from the view that draws the app and not from the keyboard's connection. And the
keyboard waits for the finger, so a field near the bottom of a screen is not lifted from under the finger that holds it.

## Goals / Non-Goals

**Goals:** the text of a `TextEntry` is selected, copied, cut and pasted with a finger on iOS and on Android, by the gestures and the menu
each platform's own field has.

**Non-Goals:** a loupe over the finger. Selecting the text of a `Text`, of a code surface or of a sheet with a finger. A menu on
Windows, whose shell has the gestures and the handles from the host and opens nothing. Commands of an app's own in the menu. The
⌘V of a keyboard attached to an iPhone, which asks (#832).

## Decisions

### The host selects and draws, and the platform opens the menu

The text is Photon's, so the caret, the selection and where a character stands are known to the host alone. It answers the finger
and draws the handles. The menu is one thing the host says after a frame, `PhotonHost.TextMenu`: the rectangle it stands over and the
commands that have something to do. A shell reads it as it reads whether back has somewhere to go, opens, moves or closes what the
platform has, and hands a chosen command back. So the rules of which command goes with which field are written once, and tests ask
them with no phone.
Alternative: a transparent text view of the platform over the field, which would bring its own handles and menu. Rejected: it would
need the platform to break the lines exactly as Photon draws them, and to move with every transform, scroll and lift of the page.
Alternative: a menu drawn by Photon. Rejected: on iOS it asks "Allow Paste" at every paste, and it would be a second menu to
translate, theme and read aloud.

### Every touch on a field waits for the lift

A field of one line took the caret as the finger went down, and a finger moved along it selected. In a page that scrolls, every
scroll that began on a field opened the keyboard. A field of several lines waits for the lift already, and now every field does. A
mouse and a pen are as they were: they have a wheel, and a press of theirs is no scroll.

### A hold competes as the other gestures do

After 500 ms still, the finger asks the gesture arena for the pointer, as the hold of a `ContextTarget` does. Winning ends the scroll, the
drag and the sort the press had armed, and a scroll that began first ends the hold. A control drawn over the field is asked first, as
it is for a tap. The word is taken at once, so the person sees that the hold was heard, and moving on takes more words. The menu
waits for the lift, or it would open under the hand.

### The keyboard waits for the finger

A hold begins an edit, and an edit opens the keyboard, which lifts a screen whose field it covers. With the finger still there, the
text would leave from under it and the next move would select what came in its place. So the session says `Began` when the finger lifts.
A keyboard that is already open stays, with its room already made.
Alternative: keep the distance between the finger and the text while the screen lifts. Rejected: the person would be dragging over text
they no longer see under the finger.

### The second touch belongs to the field of the first

The first of two quick touches opens the keyboard, and the field may be lifted before the second lands. That one finds whatever stands
under the finger by then. So a touch the platform counts as the second at the same place is the first one's field's.

### What a finger left is remembered, and nothing resets it

The handles and the menu belong to a selection a finger made. The host keeps the text, the anchor and the caret as the finger
left them, and draws the handles while they are still those. A key, a letter, the app's own new value or another field makes them different,
and the handles are gone. Nothing has to remember to put them away.

### Two shapes of handle, from the convention of the system

`KeyboardConvention` says already which tradition a window's people live in. On Apple's, an end is a bar with a ball, above the start and
under the end, and the caret has none and is moved by the finger that lands on it. On the other, an end is a drop hanging under the line
that points at it, and the caret has one after a touch. They are painted in the colour of the theme's focus ring, which the
selection's own band comes from, over the page and never over what covers the field. The hit area is 44 wide, and past
the drawing itself a control next to it goes first.

### A line longer than its field has a place it stands at

It was slid by as much as the caret's place asked, so moving the caret back moved the text and left the caret at the edge. An end
dragged with the finger there ran away from it. The line now keeps where it stands, in the same state a field of several lines scrolls
by, and moves by the least that shows the caret. The press reads the same place, where it read none.

### One implementation of each command

⌘C, ⌘X, ⌘V and ⌘A were written in the host's keys. They are now four commands, which the keys and the menu both run, so a paste from the
menu is a paste from the keyboard: it goes through what typed text goes through, and `OnChanged` hears it once.

### Whether there is something to paste is asked without reading it

Reading the clipboard asks the person on iOS and shows a notice on Android 12. Both answer whether there is text without either. A shell
gives the host that question, and a paste reads the text when the person chose it.

### iOS: the system's menu, with the actions it suggests

A `UIEditMenuInteraction` on the view that draws the app, from iOS 16. UIKit asks the view which of cut, copy, paste and select all it can do,
builds them with its own names, and runs the one chosen, so a paste is authenticated by the system and asks nothing. On iOS 15, which has
no such interaction, `UIMenuController` shows the same four.

### The bundle says that the system may write in the phone's language

UIKit writes its own words in a language the bundle says it has. A Photon app's strings are in .NET's catalogs, so its bundle says none, and
the menu read "Cut" on a phone in Portuguese. The SDK writes `CFBundleAllowMixedLocalizations` in the file of what an app says until it
says otherwise, which an app's own `Info.plist` overrides.
Alternative: `CFBundleLocalizations`, derived from the app's catalogs. Rejected here: it is also what the App Store lists as the app's languages
and what iOS chooses the app's language from, and an app with one catalog would keep the menu in that language alone.

### Android: a floating action mode

What `TextView` shows its own menu with. Its items carry the system's ids and strings, so they are in the language of the phone. It
places itself around the rectangle it is given, and hides while that moves.

### A field that is only read opens no keyboard

A hold on it has to begin an edit, for the selection. The keyboard would then rise over a field nobody can type in. The session tells
the shells that nothing is being typed there, as Flutter opens no connection for one. On iOS the keys of an attached keyboard, and the menu of iOS 15,
reach the app through the first responder, so the proxy stays it there, empty and with a view of its own in the keyboard's place.

## Risks / Trade-offs

- [A formatter does not run on Photon yet (#1977), so a paste passes it as typed text does] → The paste goes through the one door typed text goes
  through, and has the formatter the day that door does.
- [A person who drags a finger along a field of one line to select in it scrolls instead] → It is what every phone does, and a hold
  or the handles select.
- [`UIMenuController` on iOS 15 is not proved on that version, whose simulator this change could not run on] → The pull request says so. The four
  commands and the view that answers them are the same ones.
