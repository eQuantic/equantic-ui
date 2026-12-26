- **2026-12-24 · An open panel stands over the page, where the window has room for it.** A menu, a select's list, a picker and a
  hint opened on the side their placement names, whatever the window left them, so a list under a field near the foot of the
  window ran out of it and nothing reached its last options. A panel now takes the other side of its anchor when it fits only
  there, and one that fits on neither side takes the larger one, as tall as its room, and scrolls inside its own border. An open
  list shows the option the keyboard is on. The rule is `PanelPlacement`, written once: Photon runs it, and the browser runs its
  transpiled twin ([#2696](https://github.com/eQuantic/equantic-ui/issues/2696)). In a browser a panel was also a box of the
  page: a scroller around its control cut it, 2 of 85 points of a list showed in a row that scrolls sideways, and so did a box
  with a transform inside one that clips, while a raised box covered it. An open panel is drawn in the browser's top layer now,
  as Flutter's `OverlayPortal` draws one, where nothing of the page reaches it, and the element stays where it was in the
  document. It takes the place of the fixed box a panel in a table's cell had since
  [#2681](https://github.com/eQuantic/equantic-ui/issues/2681)
  ([#2806](https://github.com/eQuantic/equantic-ui/issues/2806)). Its shadow, which its own scrolling element cut, shows on every
  side ([#2738](https://github.com/eQuantic/equantic-ui/issues/2738)). And a closed one, a hint above all, is no longer part of
  what the scroller it is in scrolls: a list ended in the height of its last row's hint.
