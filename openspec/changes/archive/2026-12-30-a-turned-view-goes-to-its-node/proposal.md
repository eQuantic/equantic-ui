# A turned view goes to its node

## Why

Closes #3357, found in the third review round of #676.

`GlobalKey.EnsureVisible` follows a scroll view a box around it draws at another scale, and no turn. In the browser one turned by 180
degrees, mirrored top to bottom or on its side stays where it is, whatever the call asks. On Photon a page turned by 180 degrees lands the
node just above the window. `Transform2D` is part of the vocabulary, and a view drawn under one scrolls to a wheel and a finger like any
other.

## What Changes

- The browser works every view out in the view's own space, as Photon does: each box goes there by its middle on screen, the size it was
  laid out at and the shape the boxes around it draw it in.
- On both targets the window cuts the end of a page drawn upside down, where it cut its start, and neither end of one on its side.
- A view drawn at no size, as one that grows from nothing is at first, stays where it is, and the page goes to where the view is.

Nothing an app writes changes, and no public surface moves. The served runtime grows by what the arithmetic weighs, in the module fetched
at the first ask.
