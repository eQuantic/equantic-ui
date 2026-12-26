# Design

## Prior art

- **Flutter** has no link of its own: a link is a tap recognizer, on a `GestureDetector` around a widget or on a
  `TextSpan.recognizer` for a run. It is in the arena because every tap is, so a drag around it that wins leaves it
  nothing. That is the answer taken here: a link's tap is a member.
- **Blazor** and **MAUI** leave it to the platform. In Blazor a link is an anchor and its click is the
  browser's, with no arena above it. In MAUI a link in a sentence is a `Span` with a `TapGestureRecognizer`, which the
  platform's own recognizers decide.

## Decisions

### On Photon the link is held as the press is

`PressDown` keeps the link under the press when no control inside it took the press, as it keeps the control. A field
inside a link takes the caret and leaves the link its press, which is what Chromium and Firefox do with one. The link then
joins the arena as a press does, and is dropped where a press is dropped. The release asks which link is under it and
follows it when it is the one it kept.

It is kept by its position and its id: a paragraph's links share the paragraph's position, and the id is what tells them
apart, in whatever frame is current at the release (#255).

*Considered:* telling the host that a recognizer won whatever the press had armed, and following no link then. It leaves
the link out of the arena, so a tap goes to a recognizer that waits, where a button's tap goes to the button.

### In a browser a press is a `Pressable` or an anchor with an `href`

The arena reads the nearest of the two around the element pressed, so a button inside a link keeps its own press. An
anchor of the app's own markup is a link too, which is why the selector names the `href` and not the `Link`'s class. A
disabled `Pressable` inside a link keeps the tap from it, as on Photon, so the link is no member then. Its click is
stopped all the same: Chromium and Firefox click an `aria-disabled` control as any other, and click the link when the
release is beside a `disabled` one. A drawing's input shape is a press too, which it was not, so a recognizer that won
over one left it pressed.

A secondary button's down is no press, of a link or of a `Pressable`, as on Photon: its release is no click, so the press
would have taken a secondary tap from the recognizer and done nothing with it. A middle button's is one, since the
browser opens a link in a new tab at its release. That release sends an `auxclick` and no `click`, so the guard of a
press that lost listens for the one its button sends.

The guard takes a click of the pointer alone: Enter on a focused card while a link inside it is held is a person's own.
The keyboard's click counts none (`detail` is 0) in Chromium, and in Firefox on a button. On a link Firefox counts one,
and says that no pointer sent it (`pointerId` is -1), so the guard reads both.

The browser fires the click of a release beside the press on the nearest element that holds both ends. With a link as
the press, that can be a card with a press of its own, so the guard stops a click on what holds the press as well as one
inside it.

### The guard listens on the window

The router listens on the document, in the capture phase, from the page's boot. A listener added later to the same
target hears the event after it. The window comes before the document in the capture phase, whatever was added first.
The change is in `clickGuards`, the one place that arms a guard, so a drag's and a hold's have it too.

*Considered:* the router asking whether the click was stopped. It hears the click first, so nothing had stopped it yet.

### The browser's own drag of a link is not this change's

A browser starts a drag of its own when a mouse travels on a link, and cancels the pointer with it. Keeping it from
starting while a recognizer competes for the pointer is #2757, which holds it for a picture and a link alike.

### A disabled field inside a link stays as it is

On Photon a disabled field registers nothing under the pointer, so the link around it is pressed and followed. A browser
sends no click from a disabled field, and follows nothing. The targets differed before this change, with a detector and
without one, and what a control inside another does is #2747's.
