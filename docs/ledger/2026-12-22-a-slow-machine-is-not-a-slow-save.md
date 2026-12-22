- **2026-12-22 · A slow machine is not a slow save.** The merge queue holds the fastest of three warm saves of the
  dashboard to 1500ms, and those three span about ten seconds. A runner that was slow for longer took 2472, 2004 and
  1872ms over a pull request that changes one Windows test, where the same tree had taken 507ms that morning, and the
  pull request left the queue. While no warm save is under the budget's time, the measurement now makes one more, up to
  twelve over about two minutes, and fails when none is. A save that became slow is slow every time, so it still fails.
  No ceiling moved ([#2710](https://github.com/eQuantic/equantic-ui/issues/2710)).
