- **2026-12-15 · The goldens step bounds every wait on Chrome.** The `samples` job's cross-target goldens step takes
  17 to 29 seconds on the macOS runner, and a merge group's runner sat in it 46 minutes until GitHub lost it with no
  log, so the group was built again. The step had no limit of its own, and the script waited on the browser with no
  bound or no name: the DevTools socket's connection and each send forever, an unanswered command for a minute and then
  "The operation has timed out.". The step now stops at 10 minutes, and every wait the script makes on Chrome and the
  dashboard fails at its bound naming itself, inside a run limit of 5 minutes; a socket that closes fails what waits on
  it at once. Each picture is written as it is taken, and the step after it keeps them on any failure. What starved the
  runner is #2412's question, for the next log ([#2402](https://github.com/eQuantic/equantic-ui/issues/2402)).
