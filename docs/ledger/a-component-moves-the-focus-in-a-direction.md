- **2026-12-22 · A component moves the focus in a direction**: nothing moved the keyboard by direction, so a keypad,
  a board of cards or a toolbar beside a list could only be walked in Tab's order. `FocusNode.FocusInDirection`, with
  Flutter's `TraversalDirection` (`Up`, `Right`, `Down`, `Left`), moves it to the nearest stop that way, decided by the
  one `FocusManager` as Flutter's directional policy decides it: a candidate's centre past the focused stop's edge,
  the stops in its band first, then the nearest edge across, every order stable on both targets. A scope's
  `DirectionalTraversalEdgeBehavior` (`Stop` by default, as Flutter's) says what a move does where no stop lies that
  way, and the `FocusScope` node takes it beside its Tab edge. Up after Down takes the same path back, with two rules
  Flutter does not have: the history holds only while the keyboard stays where the last move put it, and a move past
  a scope's edge starts it again. The manager is made with a function that measures a stop: Photon answers from the
  box its frame drew the stop in, and the web reads an element's box only while such a move is decided, so Tab still
  reads no geometry. `KeyChord` names all four arrows, so a component binds them without typing a key's string. The
  dashboard's Focus screen gains a keypad whose arrows move the keyboard by direction, driven
  in Chromium and through the Photon host ([#1898](https://github.com/eQuantic/equantic-ui/issues/1898), slice 2 of
  [#1565](https://github.com/eQuantic/equantic-ui/issues/1565)). Proposed and archived through OpenSpec
  (`openspec/specs/focus-traversal`).
