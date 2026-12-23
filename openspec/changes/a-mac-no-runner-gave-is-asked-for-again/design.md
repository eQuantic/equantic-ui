# Design

## Prior art

**Flutter** builds on machines of its own, and its Cocoon service decides about each task from outside the build.
`PostsubmitLuciSubscription._shouldAutomaticallyRerun` runs a failed task again when it is below `maxLuciTaskRetries`, two,
and its commit is still the branch's head, whatever made it fail, a red test included. A lost machine has a status of its
own there (`infraFailure`), which the dashboard draws in another colour and the rerun does not read. What we take from it
is the bound, and the head's rule, which `rerun-starved-jobs.sh` has had since #2184. What we do otherwise is the one thing
it leaves out: a red test is not run again, because running it again until it passes is how a flaky test gets in.

**.NET MAUI** and **Blazor** (`dotnet/aspnetcore`) build on Azure Pipelines, where a step may say
`retryCountOnTaskFailure`. They set it on single steps that fail for the network or a locked file, and never on a job, and
their pools are Microsoft's own, so neither meets a job that no machine takes.

GitHub Actions has neither: no job asks for its runner again, and `gh run rerun --failed` starts only when the whole run
has ended, which is when the queue has already dropped the group. So the asks are written in the workflow.

## Telling a job no runner took from one that failed

Both end `cancelled` when the job ran out of time, so the result alone does not tell. The first step of each ask sets an
output, `taken`, and a job no runner took never ran it:

| what happened | `result` | `taken` | asked again |
|---|---|---|---|
| it passed | `success` | true | no |
| a test failed | `failure` | true | no |
| it ran out of time | `cancelled` | true | no |
| the runner died before its first step | `failure` | | no |
| no runner took it | `cancelled` | | yes |
| the run was cancelled | `cancelled` | either | no: `!cancelled()` |

The next ask reads the two in its own `if:`. That needs no job between two asks, no call to the API and no permission, so
an ask starts the moment the one before it gives up. `rerun-starved-jobs.sh` reads GitHub's annotation instead, since it
looks at a run from outside and after it ended, and the reader writes that annotation's words when every ask went without,
so both go by the same fact.

## The shape in the workflow

A job no runner took fails the run, whatever comes after it, and the ruleset reads check names, not the run. So the names it
requires move to Linux jobs that read the asks (`scripts/mac-asks.sh`), and keep the ids other jobs need. A reader's `if:`
opens with `!cancelled()`: under the default a cancelled ask would skip it, and GitHub counts a skipped check as passed,
which would merge a group no Mac ever ran.

Actions has no loop over jobs, so each ask is written out: its name, its `needs:`, its `if:` and its runner. The steps are
written once and shared by a YAML anchor. What an anchor cannot hold, `mac-asks.sh --self-test` does, on every pull request:
it compares each later ask with the text it must have, checks that the reader needs all five, and proves itself against eight
broken copies of the file.

Five asks is what the ruleset's 120 minutes hold. An ask that goes without takes a median of 19 minutes, 15 at its quickest
tenth, the work takes 25, and 4 pass before the first ask, so the fifth passes only when the ones before it gave up early.

What was measured, put through the asks' own waits, with whatever ends after 120 minutes dropped (the share of groups that
get every Mac they need):

| asks | since 12-21, three Macs | since 12-21, two | 12-23, three | 12-23, two | 12-23 after 10Z, three | 12-23 after 10Z, two |
|---|---|---|---|---|---|---|
| 1 | 20% | 32% | 9% | 21% | 3% | 9% |
| 2 | 56% | 67% | 35% | 50% | 13% | 26% |
| 3 | 79% | 85% | 59% | 70% | 28% | 43% |
| 5 | 92% | 94% | 82% | 87% | 57% | 69% |

So this does not make a bad hour a good one: with a Mac given 30% of the time, three groups of ten still leave the queue. On
the three days together it takes one group in five to more than nine in ten.

## What was weighed and left

- **One Mac for all three jobs**, one after the other. Fewer Macs have to be given, and each ask that fails costs more. It
  passes about as many groups as this does, in twice the time on the good days (66 to 78 minutes in the middle of them).
- **A job between two asks that reads the annotation.** Exact by GitHub's own words, and each one waits for a Linux runner,
  which on a busy day costs as much as the ask.
- **A run of its own for the Mac's work**, which `gh run rerun --failed` could start again alone. A workflow can be started
  only once it is on main, its runs would have to be cancelled with their group, and the check would be written by hand.
- **Two asks at once, the first to get a Mac wins.** The asks do not hinder each other, so it would be the fastest. Actions
  cannot cancel one job of a run, so the second would run whole, on the runner the next group waits for.
- **`continue-on-error` on the asks**, so that a run that passed does not end red. It makes `needs.<ask>.result` a success
  whatever happened, which is what the next ask reads.

## The packages

`build-packages` was on a Mac because "their workloads only install on a Mac". Android's installs everywhere and iOS's on
Windows too, and no package's build runs a tool of Apple's.
