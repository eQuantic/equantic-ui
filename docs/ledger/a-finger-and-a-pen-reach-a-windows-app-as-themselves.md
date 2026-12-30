- **2026-12-28 · A finger and a pen reach a Windows app as a finger and a pen**: the Windows shell read no `WM_POINTER`
  message, so Windows made a mouse of each. Measured on a real window with a synthetic finger and pen, a tap's press
  arrived after the lift, a finger held still was a right click, a finger left a hover behind, and a `Listener` read
  `PointerKind.Mouse` for all of it. The shell reads the messages now and says which pointer it is, and the host answers
  with the rules the phones already use: a finger presses as it touches, pans and flings a list, and opens a menu while
  it is held, and a pen hovers and asks for the menu with its barrel button. One pointer owns the window at a time, and
  each finger with its own id stays #3223. A machine with no digitizer proves it, since Windows makes the finger and the
  pen itself (`SyntheticPointer`), which pressure and tilt (#1669) can stand on
  ([#3261](https://github.com/eQuantic/equantic-ui/issues/3261)). Proposed and archived through OpenSpec
  (`openspec/specs/raw-pointer`).
