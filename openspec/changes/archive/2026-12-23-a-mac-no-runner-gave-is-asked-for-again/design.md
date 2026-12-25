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

GitHub's API calls a job no runner took `cancelled`, as it does one that ran out of time. The job that needs it reads
`needs.<job>.result`, for which the documentation gives four words, and what it read was a fifth, `abandoned` (run
51393529349). That word alone has the next ask made. A runner that died is told apart by it too: a Linux one killed halfway
read as any job that did not pass, and never as `abandoned` (run 51400398504), and a Mac's is taken to read the same:

| what happened | what the next job reads | asked again |
|---|---|---|
| it passed | `success` | no |
| a test failed, or its Mac was lost halfway | `failure` | no |
| it ran out of time | `cancelled` | no |
| no runner took it | `abandoned` | yes |
| the run was cancelled | any | no: `!cancelled()` |

It goes by a word GitHub does not document, and the other way round would have been safer against a change of it: ask again
unless the ask said, from its first step, that a Mac took it. That was the first shape here, and the second review found
what it costs. A job's outputs reach the next one only when the job ends, so an ask whose test was red and whose Mac was
then lost says nothing at all, and a flaky test was tried again until it passed. With the word, a red test is never tried
twice, whatever became of its Mac. If GitHub ever says another, no ask is made after the first, and the check fails saying
the word it read, which is what a starved Mac did before this.

So a lost Mac fails its group, as it did. Of the 20 Mac jobs that ended in failure in the last 60 merge groups that failed,
15 were lost runners, all `samples`, and none after its goldens step moved to Linux (#2412): the cure of a change that takes
its runner down is not five of them.

That needs no job between two asks, no call to the API and no permission, so an ask starts the moment the one before it
gives up. `rerun-starved-jobs.sh` keeps the same rule where it looks, at a run that has ended: it reads GitHub's annotation,
and the reader writes that annotation's words only when every ask went without.

An ask is no required check, so one that went without holds nothing back: a merge group goes by the checks the ruleset
requires. No group of ours had shown it, since each of the 155 whose run failed had a required check among what failed.
GitHub's queue does so elsewhere: of the last 15 failed runs of near/nearcore's merge groups, 15 are on its main branch, and
14 of bevyengine/bevy's.

GitHub still calls the run failed. `continue-on-error` was the first answer to that, and does not change it: a run whose
first ask no runner took, and whose second passed with everything after it, ended failed with it set (run 51450564312). What
it does do is hide a red test, which the next job then reads as `success`, so the asks go without it and the self-test
refuses it. A push to main meets it only when main runs whole, after a merge by hand or a change to the pipeline or to a
package's version: its checks are green, and the README's badge, which reads the run, is red until the next one.
`rerun-starved-jobs.sh` leaves such a run alone, since nothing in it is owed.

## The shape in the workflow

The ruleset reads check names, and a job no runner took is a check that failed. So the names it requires move to Linux jobs
that read the asks (`scripts/mac-asks.sh`), and keep the ids other jobs need. A reader's `if:` opens with `!cancelled()`:
under the default a cancelled ask would skip it, and GitHub counts a skipped check as passed, which would merge a group no
Mac ever ran.

Actions has no loop over jobs, so each ask is written out: its name, its `needs:`, its `if:` and its runner. The steps are
written once and shared by a YAML anchor. What an anchor cannot hold, `mac-asks.sh --self-test` does, on every pull request:
it compares each later ask, the job that reads them and what every job behind them waits for with the text each must have,
and proves itself against broken copies of the file. It runs in `wiki-checkout`, which the ruleset requires: a mistake here
can have a required check skipped, and nothing else would then stop the merge.

Five asks is what the ruleset's 120 minutes hold. An ask that goes without takes a median of 19 minutes, 15 at its quickest
tenth, the work takes 25, and 4 pass before the first ask. Four asks that went without and the work of a fifth come to 105,
so the fifth is the last that can end in time, when its Mac comes within minutes.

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

## What comes after an ask

GitHub's default rule for a job reads every job of its chain, not only those it needs, and an ask that was not made is a
skipped one. So with the asks written as above and nothing else changed, a tag, where no Mac is asked for, published to
GitHub Packages past a template gate that was skipped, pushed nothing to nuget.org, and ended green (run 51407532997, the
workflow's own graph with every job an echo). main never left the mark that says it ran whole, so each push after it would
have run everything again (run 51407526120). Neither shows on a pull request or in the queue, where those jobs do not run.

Each of those jobs now names the results it needs, behind `!cancelled()`, and a tag publishes nowhere past a gate it
skipped. What the default rule read for them and a list does not is a job further up, so the gate names `changes` too. On the
same graph, main leaves its mark (run 51458786832), a tag goes through the gate to the three jobs that publish
(51458791164), and one whose packages did not build stops there, with nothing published (51458796093).

The self-test finds every job behind an ask, however its needs are written, and holds what it waits for to the text the
script has for it. It read the conditions first and asked that each result be named, and the last review got past
that with a `||` between parentheses, a need taken out of both lines and a reason more to be skipped: a condition can be
loosened in more ways than a check can tell apart, so a change to one is now made in two places, on purpose. It refuses
`continue-on-error` the same way, on any job or step but the three that have a reason for it.

What a push or a run by hand cannot place is asked for again by `rerun-starved-jobs.sh`, and `gh run rerun --failed` runs
every job that did not pass and what comes after it. An ask no runner took before one that passed is among them, so a rerun
for `samples` may ask for one Mac more for tests that had passed. Rerunning one job at a time would spare it, and starts a
new attempt for each, of which the helper allows three.

## The packages

`build-packages` was on a Mac because "their workloads only install on a Mac". Android's installs everywhere and iOS's on
Windows too (Linux answers NETSDK1178), and no package's build runs a tool of Apple's.

One commit, d44642d07, was packed by two Macs and by Windows, 57 packages each. The two Macs made the same bytes but for one
assembly's build id. Windows' differ from a Mac's in this, and in nothing else:

| what differs | how many | what it is |
|---|---|---|
| line endings | 191 files | XML documentation, nuspecs and generated JSON, the same text |
| a private type's name | 6 assemblies | .NET's own generators name it after the path they write to |
| the order of members | 2 | `eQuantic.UI.Compiler.xml`, whose files sort by `\` or by `/` |
| a file version | 2 | `eqicon.deps.json`, of a DLL that .NET's own runtime does not carry |
| the launchers `eqc` and `eqicon` | 3 | the packing machine's own program |

The packed sources, the templates, the shaders and the iOS, Android and macOS shells are the same bytes. Two of the
differences were not accepted. The SDKs run `dotnet eqc.dll`, so a launcher is a Mac's program in everyone's package, or a
Windows one: neither tool builds one now, as `eqphoton` already did not. And a new app's `global.json` would have ended in
the packing machine's newline, which `WriteLinesToFile` writes: the stamp replaces the version's placeholder and nothing
else.

The whole job took 8 minutes on Windows (1 minute 44 seconds of it the workloads, 5 minutes 17 seconds the packing), and the
Linux job that checks them less than 2 more. On a Mac the two together took 9 minutes 24 seconds in the median of the three
days, once a Mac came. So neither is the longest path of a group: the samples take 24 minutes and the tests 22.