# Design

## Who decides a height

Flutter answers with constraints. A tight one (the room between two anchors, a stretched cross axis, a share) is the size,
a loose one is a ceiling, and an unbounded one leaves the child to its content. The web has no constraints to hand down, but
it has the same three answers in the element that holds the view:

- `height: 100%` is the parent's own height where it has one, and the content's where it has none. It is what the lowering
  wrote everywhere, and it is right wherever the parent IS the room: a box, a share's cell, an anchor pinned at both edges,
  the page.
- An item of a line and a layer of a stack are not: the line shares its room out, and the stack only aligns. There the view
  says no height and `max-height: 100%`. The line still stretches it, and still squeezes it, because its least height is 0.

So the lowering has to know what the view stands in. It already carried a `Flexible`'s slot down to the node that is sized
by it, through components and through wrappers that take their child's size (#2590). A stack's layer is carried the same way,
and the axis a line hands down says the rest. The answer is written in one place on each side, as the view is placed.

## The share of a row

A share is a cell the line sizes, and a line that does not stretch leaves its height to what it holds. A view of 300 made it
300 in a row of 160. The share stops at the row while it holds a view that states no height, which is what Photon does by
handing the row's height down as a ceiling. Only then: around anything else a share that overflows its row is centred on it
on both targets.

A component between the two can turn into such a view, or out of it, on a render of its own. It is still lowered alone. What
it leaves to its slot is told with what it leaves to the other nodes above it, and a render that leaves another answer is
drawn from the page, as one that leaves another label is.

## What is left out

A view inside something that takes its own height from it (a `Group` directly in a line, a column that states no height in
one that does) is stopped by the room on Photon and by nothing on the web. It was so before this change, and it needs the
elements in between to be bounded, which is #3336.
