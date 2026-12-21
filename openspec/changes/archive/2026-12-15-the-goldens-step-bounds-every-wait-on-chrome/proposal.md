# Proposal

Refers to #2402, a Bug under #2069, which it closes.

## Why

The merge queue's `samples` job runs `scripts/check-cross-target-goldens.cs`, which holds a headless Chrome to
Photon's goldens. The step takes 17 to 29 seconds on the macOS runner (the five latest runs that passed it). On
2026-12-15 a merge group's runner sat in it for 46 minutes, until GitHub lost the runner with no log (run 49514710774,
"The hosted runner lost communication with the server"), and every pull request in the group was built again.

The step had no limit of its own, and the script waited on the browser in ways nothing bounded or named: the DevTools
socket's connection and each command's send waited forever, the page list waited 100 seconds and then crashed the run
with an exception its handler did not catch, and a command whose answer never came failed after 60 seconds with "The
operation has timed out.", naming nothing. A socket that closed left every command still waiting to that same minute.
And the pictures were written only when a comparison failed, so a run cut short left none.

## What Changes

- The step stops at 10 minutes, so a step that hangs on a runner that still answers fails with its log in 10 minutes
  rather than the job's 60. A runner that stops answering honours no step's limit (a probe of this branch lost three
  that way, #2412); the job's 60 minutes, which GitHub's service enforces, still bound that case.
- Every wait the script makes on Chrome and on the dashboard is bounded and named: Chrome opening DevTools (and Chrome
  exiting before it does), the page it lists, the socket's connection, each command's answer (a navigation, a capture,
  a script and its promise), a page loading or settling. One that runs out fails the run as `Gave up waiting <time> for
  <the wait>`. A socket that closes fails each command still waiting at once, naming it.
- The run has a limit of its own, 5 minutes, which bounds the waits together: a run slow at every wait, each just
  inside its own bound, fails at it, naming the wait it was in.
- Each picture is written as `<scene>.browser.png` the moment it is taken, and the run says what it did, timed, line by
  line. The step after it, renamed "Keep the cross-target pictures when the step fails", keeps them on any failure, a
  wait or the step's own limit included.
- The script's self-check, which every run makes first, holds a wait on work that never ends to failing at its bound and
  at the run's, by name, and is itself bounded so a wait that does hang fails it rather than hanging it.

## What does not change

What starved or lost the runner is not known: its log did not survive. That is #2412, which this change gives a log
the next time (the step ends within 10 minutes, and says how far it got). The comparisons, the
scenes and their bounds are unchanged.

## Impact

- `.github/workflows/ci.yml` and `scripts/check-cross-target-goldens.cs`. No code an app runs, and nothing an app
  writes.
