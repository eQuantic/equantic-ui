# Design

## Prior art

**Flutter** tests its web engine in the browsers themselves: unit and golden suites are compiled for the web and driven in
Chrome, Firefox and Safari by a runner of its own (`felt`), and its framework's web tests take a pinned `chrome_and_driver`
in `.ci.yaml`, one entry per suite, in Linux jobs that run beside the rest. A suite names the browser it needs where it is
declared.

**Blazor** has the closest shape to ours: an app of components served by a real server and driven from outside. Its pipeline
(`.azure/pipelines/components-e2e-tests.yml` in dotnet/aspnetcore) is apart from the main one, runs on a pull request that
touches the folders the components are made of, and splits the cases into two Linux jobs of up to two hours. Two details are
worth having: a job fails when fewer cases ran than a number written in it, because a filter that matches nothing passes, and
a case known to be unstable is run apart, under an attribute, where it fails nothing.

**.NET MAUI** drives its UI tests with Appium on each platform's device or simulator, and compares screenshots. What it
covers here is the native track's, which this change does not touch.

What ours does differently: the cases run on the group the queue is about to merge, not on each pull request, because the
queue already is where every change meets the others, and a case that needs a different site or a second engine says it in its
own file. No case is set apart as unstable: each that was had a cause of the suite's own, which is corrected (below).

## What was measured

On one `ubuntu-24.04` runner of four cores, on 2026-12-26, the dashboard's cases (437 of them) after a build of both sites:

| files at once | time |
|---|---|
| 1 | 20 min |
| 3 | 9 min 34 s |
| 4 | 9 min 02 s, then 8 min 53 s |

The suite has 523 cases a day later, in 8 to 12 minutes with four files at once, by the runner that takes them. The job's own
steps, run whole on 2026-12-27, took 17 min 23 s: 2 min 46 s to build both sites, 33 s for npm and the two browsers, 12 min 10 s
for the dashboard's cases, 24 s for the hydration site's and 1 min 7 s for the hot reload's. On a quicker runner, with the 437
cases, it was 14 minutes. Later that day, over the `main` it was merged with and its 545 cases,
it took 12 min 9 s. The longest job of a merge group today takes 24 (`samples, ask 1`), and the Windows groups take 17 to 21, so a
group waits for none of this.

## Decisions

### One job, in the queue alone

The job takes a runner for 12 to 17 minutes. On every push of every pull request that is a runner the test groups wait for, and most
pushes change nothing a page draws. In the queue it runs once per group, beside jobs that take longer. A pull request that
wants the answer earlier asks for the pipeline on its branch, as one that changes the Apple track already does.

The other two shapes: on each of the three systems, which the issue first asked, costs three runners for the same two
engines, whose layout does not depend on the system but for the fonts; and split by engine or by shard, which finishes sooner
than anything waits for.

### It waits for `changes` alone

The groups that hold tests wait for `test-runtime`, so a change that breaks the runtime's own tests takes no other runner.
This one does not: its time counts from the group's start, and the queue drops a group whose `test-runtime` failed whatever
the browser would have said.

### A spec says where it runs

`playwright.config.ts` served the dashboard and named the four specs to leave out. `playwright.space.config.ts` served the
hydration site and named the same four. A third configuration would have named the hot reload's, which edits the sources of the
sample the rest is being served from. Instead each spec carries a line, `// On the hydration site: …` or
`// On a server of its own: …`, as ten already carried `// Firefox too: …`, and `support/specs.ts` is the one reader. A spec
with no line is the dashboard's in Chromium, so a new one always runs, once, and every line says why.

### A case that passes only when run again is named, not hidden

CI retries a failed case twice, which keeps a group of five pull requests from being dropped by a slow runner. A case that
needs it is an answer too, so the `github` reporter writes it on the run's page. Making it a failure was the other choice
(`failOnFlakyTests`): it drops a group for a machine's bad minute, and what it would teach is on the run's page already.

### Each configuration keeps its own failures

A Playwright run empties its results folder as it starts, and the job starts three. In one folder the failures of the first two
were gone by the time the artifact was written, so each configuration names a folder of its own under `test-results`.

### The cases pass the first time

The first runs needed no second try. Those over a newer main did, two to five cases of each, and a job the queue waits for cannot
rest on that. So the suite ran again with no retries, whole and with the doubtful specs repeated, and each case had its cause:

- **A promise the browser collects.** One case failed every time and two now and then with "Promise was collected", which Playwright
  words as a navigation: an `evaluate` that waits for a body that imports modules and mounts a table, while Chromium collects its
  young memory. #3080 met it the same day and keeps on the page how the body ended (`mounted`). Every spec that mounts a scene from
  the runtime's modules goes through it now, and it answers what the body returned. Holding the promise from the window, which this
  change tried first, prevents nothing.
- **`networkidle`.** Firefox waited for it for 30 seconds over pages that were up. It asks nothing of the page either, so the
  specs wait for what they needed from it: the page hydrated, and what it draws right after has landed (`settled`).
- **A limit too near.** One Firefox case walks a screen four times, 11 to 20 seconds of its 30. It has 90, and the walk over every
  screen waits as long for a screen to leave as a page has to load.
- **A count of frames.** One case asked for three frames of a fade, and a loaded machine draws two. It asks how far the fade was
  seen to go, and still fails when the menu does not fade with its dialog.

After that, two whole runs with no retries passed: 523 cases each, 0 failures.

### The first three cases

Two pages join the hydration site, whose own shell adds no layout of the sample's: `/chapters`, a pinned bar and chapters
taller than the window, and `/dial`, a canvas with a handler in a row, under a column that draws one word. The third asks the
dashboard, served in Production, and its other half is in the hot reload's spec, which holds that Development asks for the
very path Production does not: an assertion that something is absent passes forever once the thing changes its name.

Each was run against the defect it is for, and the bookmark's against the plausible wrong repair too, a watch that counts its
frames from `load`, which the smooth page alone tells apart.

### The system is named

The other Linux jobs take `ubuntu-latest`. This one takes `ubuntu-24.04`, because a Playwright knows the systems it was released
with: `ubuntu-latest` is 26.04 now, where 1.58.1 answers that it does not support Chromium and installs nothing. Moving to a newer
Playwright would move the engines as well, and tables of the suite were read from these (`tab-stops.fixture.json` names its
versions), so the two move together, in a change that reads the tables again.

## Risks

- **A runner slower than the ones measured.** The slowest case took 421 s with four files at once, and its limit is per route,
  not whole. The job's own limit is 45 minutes, over twice what it takes.
- **The job is not required until the ruleset says so.** The ruleset is its owner's, and the job is written so that adding its
  name is all there is to do: skipped by its own condition, it reports as skipped, which satisfies a required check.
