# A layer that opens with a motion takes the focus

## Why

On the web, an `Overlay` with a `motion` opened with the focus still behind it (#2913). The person pressed the keys that
open a search and typed, and the words went to the page. A field in the layer with `autofocus` was asked for the focus one
frame after the pass, and so was the layer's first control, and the browser refused both: the layer's transition held
`visibility` too, and at a transition's start the value is still `hidden`. The browser says nothing when it refuses, and
nothing asked again. An `Anchored` panel with a `motion` wrote the same transition.

## What changes

- A layer kept mounted while it is closed is visible at once as it opens, and fades in. `visibility` is in its transition
  on the way out alone, where it hides the layer once it has faded.
- A closed anchored panel with a `motion`, and its scrim, are inert, as a closed overlay is, so an `autofocus` in the panel
  asks each time the panel opens.
- A modal layer takes the focus in a tab that draws no frame too, by the wait its fields already had.
- A panel with a role has one id in the server's page and in the browser's. The server named it by its words and the browser
  by its place, on the ground that an open panel never comes from the server. A closed one with a motion does.

## Impact

- Specs: `modal-focus`, `anchored-panels`.
- Code: both web lowerings of `Overlay` and `Anchored`, the browser's focus driver and the reconciler's mount hook.
- Photon draws no closed layer and changes in nothing. The same screen is driven on both.
