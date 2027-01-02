# Design

## Context

A frame of Photon keeps a list of regions for each thing a pointer may do: what is pressed, hovered, scrolled, dragged, followed. Each
lookup walked its own list from the last painted back and took the first whose box held the point. A box that only paints has no region,
so no list knew it was there. The listeners had a list of every node, in paint order, with what each painted or answered
(`PointerTarget`), collected from the first listener or control of a frame on.

## Decisions

### Every lookup asks the same list what is in front

`PhotonHost.Hits` reads the nodes under a point once per event and frame, and `Covers`, which every lookup already went through, asks
`Hidden` of it: from the topmost node under the point that paints or answers, down to the region's own node. One in front that is no part
of the region's own node hides the region. The lists stay, each with what its own gesture needs, and none decides by itself what is in front.

Rewriting the lists into one that carries every handler was the alternative. It is a larger change with the same answer, and the regions'
order among themselves (a slop beside a box, a panel over a page) is decided where it was.

### What counts as drawn

A text, an icon, a picture, a drawing and a canvas count over the whole of their box, whatever they have painted so far: a picture that
loads and a canvas whose painter draws nothing yet keep the press as they will a moment later, as Flutter's render objects and the
browser's elements do. A box, a row and a control count where the walk saw them paint or answer. Two pins of Photon said the opposite of a
canvas, and are reversed: one with no handler let the press through, and one that follows the pointer heard it through the chrome painted
over it (#97). Neither was so on the web.

### What is inside keeps nothing from what is around

A node inside the region's own is a part of it: a button's label, a card's picture, a row of a list that scrolls. Each entry says the one
it stands in (`Around`), which is what tells a part from a neighbour painted later. Fixed chrome is painted at the end of its layer and is
a part of what it is written in all the same, as an element of `position: fixed` is in the page, and a wheel over a floating header
still turns the view it is written in.

### The slop loses to what is drawn over the control, not to what is beside it

A small control answers beyond its box. What is drawn there, a label beside a checkbox, is not over the control, and the control keeps
the press as it did. What is drawn over the control's box hides its slop with it. So a node in front hides a control only where it stands
over some of what the control draws. A control out of sight behind an edge draws nothing there and has nothing beside it: whatever stands
at the edge hides it.

### The card of a panel needed nothing of its own

`BottomSheet`, `Dialog` and `Drawer` are a card over a scrim in a `Stack`. Once the card is in front of the scrim for a press, as it is
for the eye, each of them is right, and so is a panel an app composes by hand. A press on the card is then a press on nothing that
answers: it puts the keyboard away and clears the focus, as one on the page's empty space does. Before, the scrim of a panel that could
not be dismissed swallowed it.

### A reader's activation

Every shell activates a node by its id, which looks at no point, and a control runs. What answers nothing answers false, and then the
system itself taps the node's centre: UIKit when `accessibilityActivate` answers false, Android when `ACTION_CLICK` is refused. That tap is
a press like any other, and it was the one that closed a sheet from its title.

### An item that is carried

The list and the zone under an item ask `Covers` too, with two things a carry has and a press has not. The item is dimmed where it stood
and keeps the pointer from nothing, and the scrim that hears a press outside an open menu lets the item out of the menu, since it was
picked up already. What scrolls at its edge is decided by the box alone: a header drawn over the top of a list takes no drop, and holding
the item there scrolls the list back as it did.

### A modal layer, and one that is not

A modal layer enters the list with the whole window for a box. In one that is not, words and pictures count as nothing to land on, and
the boxes it paints and its controls do: a toast's pill takes the press on it, and the page is used all around it.

### What a panel puts under itself

An open `Anchored` that a press outside dismisses puts a pressable under its panel, over the whole window. It answers, so the page behind
it neither turns under a wheel nor hears the pointer while the panel is open, where only the press was kept from it. One that only dims
the page (`ScrimStyle`, under a panel that opens on hover or that nothing dismisses) answers nothing, and keeps nothing: the anchor under
it is still hovered, which is what holds the panel open.

### Alternatives

- **A handler on the card that takes the press and does nothing**, in each of the three panels: it mends the three, leaves a word over a
  button and every panel of an app as they were, and is read out as a control.
- **Counting only boxes that paint**, and no words: a press on a title drawn over the scrim with no card would close it.

## What it costs

The list is collected in every frame, where a frame with no control and no listener collected none. It is kept from frame to frame, and
`SteadyMotion_WithRecycledFrames_AllocatesFarLess` holds what a steady frame allocates.
