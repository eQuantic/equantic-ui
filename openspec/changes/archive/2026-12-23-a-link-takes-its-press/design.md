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

`PressDown` keeps the link under the press when nothing inside it took the press, as it keeps the control. The link then
joins the arena as a press does, and is dropped where a press is dropped. The release asks which link is under it and
follows it when it is the one it kept.

It is kept by its position and its id: a paragraph's links share the paragraph's position, and the id is what tells them
apart, in whatever frame is current at the release (#255).

*Considered:* telling the host that a recognizer won whatever the press had armed, and following no link then. It leaves
the link out of the arena, so a tap goes to a recognizer that waits, where a button's tap goes to the button.

### In a browser a press is a `Pressable` or an anchor with an `href`

The arena reads the nearest of the two around the element pressed, so a button inside a link keeps its own press. An
anchor of the app's own markup is a link too, which is why the selector names the `href` and not the `Link`'s class.

### The guard listens on the window

The router listens on the document, in the capture phase, from the page's boot. A listener added later to the same
target hears the event after it. The window comes before the document in the capture phase, whatever was added first.
The change is in `clickGuards`, the one place that arms a guard, so a drag's and a hold's have it too.

*Considered:* the router asking whether the click was stopped. It hears the click first, so nothing had stopped it yet.
