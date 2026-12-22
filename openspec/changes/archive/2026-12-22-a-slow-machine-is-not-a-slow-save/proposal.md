# Proposal

Refers to #2710, which it closes.

## Why

The merge queue holds the time from a save to the screen, and it holds the fastest of three warm saves, because a loaded
runner slows some saves and never makes one faster (#1909). On 2026-12-22 a runner slowed all three. The group of #2630,
which changes one Windows test, took 2472, 2004 and 1872ms against the web's ceiling of 1500, and the pull request left the
queue for it. The same tree had taken 507ms on another runner that morning, and 1152ms on a third.

The three saves span about ten seconds. The cold build just before them took no longer than any other run's, so the runner
was slow for a while and not for the job. In the 13 runs of the queue read for this, from 2026-12-21 19:52Z to 2026-12-22
11:35Z, it is the only one whose fastest save was over the ceiling, and the next slowest is the 1152ms above.

## What Changes

- While no warm save has come under a time the budget names, the measurement makes one more, up to twelve more, with pauses
  that grow to 14 seconds, so the last of them is made about two minutes after the first. The run fails when none is under.
- A save that became slow is slow every time, so it still fails, on a fast machine and on a slow one. It takes about two
  minutes more to say so.
- The run says how many more saves it made, and each one's time, so a runner that needs them often is seen.
- The rule has a self-test, which every pull request runs on Linux. The step itself runs only on the merge queue's Mac.

No ceiling moves, and the work a save may do is held as before.

## What it does not do

A runner that stays slow through all of the saves still fails its group. The other way the issue names, a clock held
against a reference timed on the same machine, was not taken: the numbers CI printed hold no such reference. On the runner
that took 1152ms, eqc took over three times as long as on the fast one, while bun took about the same in that save.

## Prior art

None applies: this is how this repository's CI reads a clock, and it changes nothing an app meets.
