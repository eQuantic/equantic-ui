# Proposal

Closes #3391, a Bug under #3142.

## Why

A page may keep a component in a field and draw the same instance in every build. When it moved in an open panel, a word that
appears above it being enough, the page lost it for one render, and it came back at the next.

The issue saw the panels that have a role. The cause reaches further. The web looks a component up by its instance, in an index
of the positions of the tree, and the index took in the layers too, before the frame had shown them. What a layer holds then is
the frame's before. A component that moved had two positions there, the one it left and the one it came to, and the first one
found won:

- a panel with a role writes on what it holds, so the component was lowered from the position it left, which holds nothing any
  more, and it was gone;
- everywhere else the component stood as the last frame drew it, so it was in its place and said what it said BEFORE: in a panel
  with no role, an overlay, a layout builder and an animated builder;
- one that went from a panel to the page before it, or from one panel to another, was gone or said what it said before.

The server lowers a page through the same index, and draws a page that loads its data in more than one frame, so its markup lost
the component too. Photon walks the positions and was right.

## Prior art

- **Flutter** has no such index. An element keeps its own state and, where it draws, its render object, and an overlay's entry is
  an element of the tree like any other, built in the frame that shows it, so nothing asks where an instance stood in the frame
  before.
- **Blazor** gives every component an id of its own, and a parent's render tree names the child by that id. The id lives and dies
  with the position, so a position that left is not asked again.
- **.NET MAUI** keeps the handler on the view itself, one for each view.

The index is ours because the lowering walks the tree of nodes and asks for the position of each one. Its rule becomes
Flutter's: a layer is part of the frame once the frame has built it.

## What Changes

- **The index does not enter a deferred slot** (`ElementFrame`, in C# and in TypeScript). `Show` builds the layer and takes in what
  it built, as it did.
- **A component lowered alone takes in what stands in it** (`relowerRecord`), since one that stands in a layer is lowered with no
  layer shown.

No signature moves, and an app writes nothing new. It follows §4 of `docs/PRINCIPLES.md`, written once and realized per target:
the two halves of the web take the same step, and Photon is held to the same answers. It follows §9 too: the index is mended, and
not each reader of it.

## Impact

`src/eQuantic.UI.Web/ElementFrame.cs` and its twin `src/shared/element-frame.ts`, and `lowering/walk.ts`.
