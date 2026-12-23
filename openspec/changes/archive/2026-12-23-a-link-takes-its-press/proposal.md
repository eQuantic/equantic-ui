# Proposal

Closes #2756 and #2825, two Bugs.

## Why

An app's own gesture recognizer (`RawGestureDetector`, #1563) that takes a pointer takes it from the button under it, and
the release presses nothing. It did not take it from a link. On Photon and in both browsers, holding a card until it
lifted and letting it go opened the page of the link it was held by.

- On Photon the press of a control joins the pointer's arena, and a link's never did, so the host was not told that the
  recognizer won. The release then followed whatever link was under it, even one the press had not begun on.
- In a browser the arena knew a press by the class of a `Pressable`. A link carries another. Naming it was not enough: the
  guard on the click of a lost press listened on the document, and the app's router had listened there since the page's
  boot, so it opened the page before the guard heard the click.

Measuring it in a browser showed a second defect: a run of text that links could not be clicked at all where its
paragraph stands straight in a `Row` or a `Column` with no background. Such a box takes no pointer, what is inside it
inherits that, and the run never said otherwise, as a `Link` does.

## What Changes

- **A link's tap is a press like a control's.** It joins the arena, for a `Link` and for a run that links, so it is
  followed when the recognizer lets go and not when the recognizer won.
- **On Photon a release follows only the link its press began on**, as in a browser.
- **The guard on a click hears it before the app's router**, for every gesture that arms one: a lost press, a drag, a hold
  that opened a menu.
- **A run that links takes the pointer** wherever its paragraph stands.

## Impact

- `PhotonHost`, `LinkRegion` (it says the position it was drawn in, as the other regions do), `gesture-arena.ts`,
  `click-guard.ts`, and the two lowerings of a run that links.
- `openspec/specs/gesture-recognizers`, `openspec/specs/links`
- A card of the dashboard's gestures screen has a title that links, which the browser suite holds and clicks.
