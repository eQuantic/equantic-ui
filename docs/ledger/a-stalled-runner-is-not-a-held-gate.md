- **2026-12-21 · Two hot reload tests stop reading a stalled runner as a held gate**: a Bug under #2498
  ([#2618](https://github.com/eQuantic/equantic-ui/issues/2618)). The two tests that hold a dead eqc's lock and ask for
  the compiler's gate (#1496, #1578) asked on a thread pool thread and gave it 5 s, so a Windows runner that stalled for
  7 s read as a held gate, and ejected a pull request that changes no server code from the merge queue. They also gave
  the save 500 ms to reach the dead process, and passed with the defect in place when it had not got there. The save and
  the question now run on threads of their own, the gate is asked for once the save's thread is known to be waiting, and
  the process's lock stays held until the answer comes. The one limit left, two minutes, says that something hung. A
  test decides on what happened, never on the clock (#2085).
