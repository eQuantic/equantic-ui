- **2026-12-11 · The Mac's real-window test takes the front it is given**: a Bug under #2069
  ([#2244](https://github.com/eQuantic/equantic-ui/issues/2244)). After the unhide, the test's host waited for the app
  to be `Resumed`, and a GitHub runner's session never gives the test process the front: the run stopped at `Inactive`
  and timed out, which #2234's timeout output showed. A settled `Inactive`, two seconds with no `Resumed`, now ends
  the run from behind another application, which is what putting Finder in front proved. Three rounds on a runner
  passed.
