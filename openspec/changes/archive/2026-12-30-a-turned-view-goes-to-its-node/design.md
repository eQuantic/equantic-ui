# Design

## Prior art

**Flutter** asks the viewport for the offset that reveals the object (`RenderViewportBase.getOffsetToReveal`, `viewport.dart`), and the
viewport takes the object's rectangle through `getTransformTo` into a space of its own before it subtracts anything. A transform outside
the viewport is on neither side of that subtraction, so a turned list is revealed as an upright one. `showInViewport` hands the box on to
the next viewport through the same transforms.

**The browser's** `scrollIntoView` does as much: measured in Chromium and Firefox over a view 300 high with a line of 40 at 900, it scrolls
to 900, 640 and 640 for its start, its nearest and its end, upright, turned by 180 degrees, mirrored and on its side. At 30
degrees Firefox still does, and Chromium stops at 727.

**Blazor** scrolls through the browser's focus, and **.NET MAUI** through each platform's own scroll view, so neither decides it.

What is taken: the view's own space, for everything that is compared. It is what this feature's design already said, and what Photon did
but for the window.

## How a box gets there

The browser gives an element's box as the upright rectangle around what is on screen, which says neither which end is the start nor how
large a turned box is. Two things of it are still exact under any scale, turn or mirror: its middle is the element's middle, and the size
the element was laid out at is in its style. With the shape the boxes around it draw it in, which `laid-out.ts` reads for a flight between
routes, those three are the whole box (`drawn-box.ts`).

- **From the middle, and not from a corner.** Taking the upright rectangle back through the inverse widens a turned box a second time. It
  is what #700 found on Photon, where a control at the foot of a turned view reached above its top.
- **Not the chain of `offsetTop`.** Those are whole pixels, and each is from the nearest positioned box, which a view need not be.
- **Not `getBoxQuads`**, which only Firefox has.

Where nothing scales or turns the view or the node, the rectangle on screen is read as it was, and no matrix is made.

An open panel is drawn in the browser's top layer, which no box around its anchor scales or turns, and stays inside those boxes in the
document. So the shape of what is around an element stops at a panel that is raised (`isInTopLayer`), for a flight between routes too.

## What the window cuts

The outermost view that moves down shows nothing above the window, nor under what floats over it. Upright, that cuts the start of its room.
Turned by 180 degrees it cuts the end. On its side the view's down is the window's across, and a height of the window is no place along
it, so it cuts neither. The sign of the view's down in the window says which. The keyboard on screen is the same question asked from the
other end.
