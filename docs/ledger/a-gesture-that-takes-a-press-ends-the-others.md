- **2026-12-22 · On Photon, the gesture that takes a press ends the others it armed.** A press arms several of the host's
  gestures at once, and each one that won let go of the others by a list of its own that left some out: under a table's
  pan an item of a list was picked up in the middle of it and a surface around the table went on following a mouse with no
  button down, and an item held in a cell, or a menu asked for there, left the table panning under it. `TakePress` is the
  one way a gesture takes the press now, and it ends the rest through the one end of a press, `EndArmedPress`, which a
  release goes through too ([#2755](https://github.com/eQuantic/equantic-ui/issues/2755)).
