- **2026-12-30 · A turned view goes to its node** ([#3357](https://github.com/eQuantic/equantic-ui/issues/3357)): asked for a
  node, a scroll view that a box around it draws upside down, mirrored or on its side stayed where it was in the browser, and
  on Photon a page drawn upside down landed the node just above the window. The browser gives the upright rectangle around
  what is on screen, which says neither which end is the start nor how large a turned box is. Its middle is exact however it
  is drawn, and so is the size its style says, so each box now goes into the view's own space by those two and by the shape
  the boxes around it draw it in, and is compared there, as Flutter's viewport and the browser's own `scrollIntoView` do.
  Photon compared everything there but the window, whose top cuts the end of a page drawn upside down and not its start.
