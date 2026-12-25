## Why

Closes #2751, a bug under #2736.

A frame of an `AnimatedBuilder` in the browser lowers the builder's own subtree and reconciles it, with no render of the
page (#1559). Everything a render does around a subtree was left out of it. Measured on `main`, from the first frame that
moved a value:

- what stands around the builder was undone: a control's lift and hover, the parts of a merged reading, the name a label
  beside the builder gives a field in it, and the name a label in the builder gives a field beside it;
- what the subtree declares was never settled: a canvas that fills its box was never painted again, a `LayoutBuilder`
  that first appears in a frame drew nothing, an `InView` was never watched, a dialog took no focus and gave none back;
- a shortcut answered with the handler of the page's last render, and its bindings piled up, one more a frame;
- a component that appeared never heard `OnMount`, and one in a panel that closed never heard `OnUnmount`.

Two more were found beside it. A run whose last value a render of the page drew never told `onEnd`. And a component
lowered alone after its own `SetState` left a field it first shows without the name a label beside it says.

## What Changes

- **A frame leaves what a render of the page leaves.** The frame keeps its cost: it builds no component above and lowers
  the builder's subtree alone. What stands around the subtree is done to it again, what it declares is settled once it is
  written, its shortcuts replace the ones it had, and its components mount and leave.
- **When what stands around has to decide again**, a field that appears beside its label or a shortcut with no place in
  the list yet, the frame hands itself to the page, which lowers what is above with the builder in the same frame, and
  builds nothing.
- **`onEnd` is told whoever drew the resting value**, once, in the frame after.
- **A component lowered alone that leaves another label or another control to what is above it** is lowered with the page.
- **A frame of the element tree ends when it is ended**: what is shown after `BuildOwner.EndFrame` belongs to the next
  one, so a part drawn again with no build closes the layers it did not show.

## Parts reached

- The runtime (`animated-builders.ts`, the lowering walk, the records of what was lowered), and the engine's `BuildOwner`
  with its twin. No public signature moves, and Photon, which builds the whole tree for each frame, draws as it did.

## Break

None. An app that worked around the missing `OnMount` or the missing name can drop the workaround.
