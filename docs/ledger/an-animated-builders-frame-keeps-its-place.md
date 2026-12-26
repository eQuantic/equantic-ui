- **2026-12-23 · A frame of an `AnimatedBuilder` leaves the browser's page as a render of it would**: the frame lowers the
  builder's subtree alone, and everything a render does around one was left out, so a field lost the name its label gave
  it, a control its lift and hover, a canvas was never painted again, a dialog took no focus, a shortcut answered with an
  old handler and a component heard neither `OnMount` nor `OnUnmount`. What stands around the subtree is done to it
  again, what it declares is settled once it is written, and a frame that cannot stand alone has the page lower what is
  above it, building nothing. `onEnd` is told whoever drew the resting value, and a component lowered alone names the
  field it first shows. Proposed and archived through OpenSpec (`openspec/specs/motion`, `openspec/specs/element-tree`)
  ([#2751](https://github.com/eQuantic/equantic-ui/issues/2751)).
