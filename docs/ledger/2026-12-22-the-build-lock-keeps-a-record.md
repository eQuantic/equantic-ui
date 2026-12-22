- **2026-12-22 · The build lock keeps a record of what it was waited for.** `scripts/one-build-at-a-time.py` ran one
  command at a time for every session of a machine and left nothing behind, so what the waiting cost was an estimate read
  out of the sessions' transcripts. The process that holds the lock now writes a line per run beside it: the command, the
  folder, when it was asked for, had and gave back the lock, its exit code, and how many waited before it, whatever became
  of the process that asked. `--summary 24` reads the last day and shares each wait among the runs that held the lock while
  it lasted, saying what was behind a run the record does not hold. The order of arrival and one build at a time stay as
  they were ([#2616](https://github.com/eQuantic/equantic-ui/issues/2616)).
