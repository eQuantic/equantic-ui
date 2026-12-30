## Prior art

- **Flutter** gives a wrapper that draws nothing no size of its own: a `RenderProxyBox` lays its child out with the constraints it
  was given and takes the size that comes back (`rendering/proxy_box.dart`). A column hands its items a tight width where its cross
  axis stretches and a loose one elsewhere (`rendering/flex.dart`), so an `InkWell` is as wide as its child in one place and as wide
  as the column in the other, and it decides neither.
- **Blazor**'s `NavLink` writes an `<a>` (`Routing/NavLink.cs`), whose width is the page's own CSS to say.
- **CSS** has no value that hugs in a block and stretches in a line and in a grid. `width: auto` on a block fills the block, and
  `fit-content` is a width, so a line stretches it no more. A `<button>` does both, since browsers lay
  one out so.

## Decisions

**The lowering says it, since it knows what holds the link.** `fit-content` where nothing gives the link a width, and nothing where
something does. A rule in the stylesheet that asks for the link's parent answers wrong through a wrapper, which draws an element
between the two, or a `display: contents` that is the parent and lays nothing out.

**The answer is carried down, as Photon carries its stretch.** A container says whether it gives what it holds a width, and the walk
hands it on through the nodes that are laid out as what they hold: a component, an adaptive node, an anchor and every wrapper the
vocabulary calls layout-transparent. Everything else ends it: a box in a column is given a width and gives none to a link in it. A
component lowered alone is told what it was told, and one that stands is lowered again where that changed.

**A link takes the width it is given only if what it holds does.** Photon stretches the child through the link, and a child that
states its own size is not stretched, so the link around it is as wide as the child in a column too. It is read as a mask and a loop
already read it (`InPlaceOf`). A link that says no width is one that takes it, so a mask around it reads as Photon lays it out.

**Never past its room.** A one-line text cannot wrap, so its least width is all of it, and `fit-content` alone grows to that. The
greatest width is the room's, or the lesser of that and the child's own.

**What fills is read off what the child lowered to.** A component says that it fills only once it has built. As it is written it
says nothing, and a link that believed it would draw a card that fills as narrow as its words. An arm of an adaptive node that fills
is enough, as for a box's height: the page holds every arm and the link cannot know which one shows.
