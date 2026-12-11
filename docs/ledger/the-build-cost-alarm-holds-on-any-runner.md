- **2026-12-11 · Main green again after #2231.** The two build cost tests the formula engine brought held a build's
  time to twice what the machine that recorded it measured, and a shared runner is about three times slower: a save of
  the formula package's page read 1396 ms against twice 654 on `ubuntu-latest`. The work stays held exactly, and the
  time to an order of magnitude above its record, the perf harness's rule for a time read on any machine, which still
  fails a build ten times slower than its record ([#2237](https://github.com/eQuantic/equantic-ui/issues/2237)).
