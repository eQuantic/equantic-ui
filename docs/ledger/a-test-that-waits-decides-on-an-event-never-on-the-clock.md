- **2026-12-01 · A test that waits decides on an event, never on the clock**: three tests that failed under load
  now decide on something the code under test does. The transpiled engine's keyed-list guard counts the comparisons
  a replacement makes, where it timed it against the build (#1505's guard). The case that cancels a frame between
  its timer turn and its drawing cancels at the moment the test environment announces, where it relied on two 0 ms
  timers falling in the same turn (#1800's guard). The dispatcher's wake test reads its own work and what its host
  owes, where it asked whether the process's queue was empty, which an earlier test's late work can refill at any
  moment: it held the 0.2.0-preview.74 tag's publish back once
  ([#2050](https://github.com/eQuantic/equantic-ui/issues/2050),
  [#2016](https://github.com/eQuantic/equantic-ui/issues/2016), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
