- **2026-12-15 · The Mac's real-window test keeps its window in view, and unhides the app once it is hidden**: a Bug
  under #2069 ([#2410](https://github.com/eQuantic/equantic-ui/issues/2410)). `MacRealWindowLifecycleTests` failed a
  queue group that could not have caused it, and twice before on GitHub runners, each time with nothing heard after
  "step: unhide". Reproduced here with a run that now writes what AppKit holds when it hears nothing for ten seconds:
  the app unhidden and not active, its window in view under another application's window, so occluded, which the
  shell rightly reads as out of view, and the run waited for its deadline with nothing left to hear. The window the
  test drives now floats above every application's normal windows from the run's first turn, so it stays in view
  behind the application put in front, which is what the case asserts. And the unhide waits for the application's
  own hide notification, on the main thread's next turn: told Hidden before the hide was done, as an occlusion can
  tell it, the old program lost its unhide, left the app hidden and never ended, given 120 s as well as 60. A case
  drives that order on every run.
