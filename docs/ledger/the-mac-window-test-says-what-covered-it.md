- **2026-12-16 · The Mac's real-window test says what covered its window, and why its run ended**: a Task under
  #2069 ([#2440](https://github.com/eQuantic/equantic-ui/issues/2440)), three diagnostics found by the review of
  #2439. A run that goes silent names the windows above its own on every layer under the menu bar's, each with its
  layer: the window floats on layer 3 since #2439, and the run read the normal layer alone, so a run covered again
  by another application's floating panel or a system alert would have printed "above: none". A case builds the
  windows the way Core Graphics describes them and asserts the panel is named and the menu bar is not. The line also
  says whether the screen is locked and whether the display sleeps: each covers every window and no window list
  names it, and a run on a locked Mac read "occlusion=8192 above: none". The blocks the run hands AppKit are kept
  in a collection any thread may add to, since the silence watcher adds from the thread pool while the main thread
  does, and an exception there would end the process. And each case asserts the window's level after its own
  checks, and every message carries the child's exit code and stderr, so a child that ended before its first step
  fails on that, not on a level it never printed.
