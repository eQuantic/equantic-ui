- **2026-12-22 · A Photon app open for days moves as it did when it opened**
  ([#2674](https://github.com/eQuantic/equantic-ui/issues/2674)): the shells narrowed the time since the window opened to a
  `float` of milliseconds, whose steps reach 2 ms after 4 hours and 40 minutes and 64 ms after 150, so frames 16.667 ms
  apart were handed uneven steps, and after 75 hours half of them carried the time of the frame before. The frame's time is
  now a `double` from the shell to every clock that reads it, and `FrameTick.TimeMs` is one too, which is a break for an app
  that stores it in a `float`. Proposed and archived through OpenSpec (`openspec/specs/motion`).
