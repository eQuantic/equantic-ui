# working-agreement Specification

## Purpose
How a change reaches `main` in this repository, and what every working session starts from: the
written rules, the checks that fail when they are broken, and the environment a cloud session is
given before its first command.

## Requirements

### Requirement: One written working agreement for every agent

The repository SHALL carry its working agreement as a `## Workflow` section that is the same text in
`CLAUDE.md` and in `AGENTS.md`, and the test suite SHALL fail when the two copies differ or when
either file lacks the section.

#### Scenario: One copy is edited alone

- **WHEN** a commit changes the Workflow section of `CLAUDE.md` and leaves `AGENTS.md` as it was
- **THEN** the test that compares the two sections fails and names the first line that differs

#### Scenario: A file loses the section

- **WHEN** either file no longer has a `## Workflow` heading
- **THEN** the same test fails, saying which file has no section to compare

### Requirement: No attribution is written by the tooling

The project's Claude Code settings SHALL disable every attribution Claude Code adds by default: the
commit trailer, the pull request footer, and the session link that cloud and Remote Control
sessions append.

#### Scenario: A session commits and opens a pull request

- **WHEN** a session running with the project's settings creates a commit and a pull request
- **THEN** the commit message carries no co-authorship or session trailer and the pull request body
  carries no generated-with footer or session link

### Requirement: A cloud session starts with the owner's identity and no foreign signature

A session that starts in a cloud container SHALL be prepared, before its first command, to commit
as `Edgar Mesquita <edgar@equantic.tech>` with commit and tag signing turned off in the repository,
whatever identity and signing configuration the container itself provides.

#### Scenario: The container signs with a key that is not the owner's

- **WHEN** the container's global git configuration names another identity and requires signing
  with a key that does not exist
- **THEN** a commit made before the session is prepared fails
- **AND** a commit made after it succeeds, unsigned, authored and committed by the owner

### Requirement: A cloud session has the pinned toolchain

A session that starts in a cloud container SHALL have on PATH the .NET SDK version that
`global.json` pins and the OpenSpec CLI version that its lockfile pins, with OpenSpec telemetry off.
Every archive the preparation downloads SHALL be verified against a pinned SHA-256 and refused on a
mismatch, leaving nothing installed.

#### Scenario: A container with no .NET SDK

- **WHEN** a session starts in a container that has no `dotnet` on PATH
- **THEN** `dotnet --version` answers the version `global.json` pins
- **AND** `openspec --version` answers the pinned CLI version and `OPENSPEC_TELEMETRY` is `0`

#### Scenario: The archive is not the one pinned

- **WHEN** the downloaded SDK archive's SHA-256 differs from the pinned digest
- **THEN** the preparation reports the mismatch and installs nothing

### Requirement: A preparation that falls short says so to the person

When a tool the working agreement makes mandatory cannot be prepared (the OpenSpec CLI, and in a
cloud container the .NET SDK or signing turned off), the preparation SHALL warn the person in the
session, not only report it to the agent, and SHALL NOT block the session.

#### Scenario: The pinned SDK is refused

- **WHEN** the SDK archive's SHA-256 differs from the pinned digest
- **THEN** the session starts, and the person in it sees a warning naming the .NET SDK

### Requirement: A local session is left as its owner set it up

A session on a developer's own machine SHALL NOT change the git identity, the signing
configuration, the installed SDKs or Docker; it SHALL only make the pinned OpenSpec CLI available.

#### Scenario: A session starts on a laptop

- **WHEN** a session starts outside a cloud container
- **THEN** the preparation reports that the identity, the SDKs and Docker were left as they are
- **AND** the pinned OpenSpec CLI is on the session's PATH

### Requirement: Specs validate strictly, and their absence is a failure

CI SHALL validate every OpenSpec change and spec with the pinned CLI in strict mode, and SHALL fail
when a change or a spec is invalid and also when there is nothing to validate at all.

#### Scenario: A spec breaks the format

- **WHEN** a pull request adds a requirement without a scenario
- **THEN** the OpenSpec job fails and names the invalid item

#### Scenario: The specs are gone

- **WHEN** `openspec/` holds no change and no spec
- **THEN** the OpenSpec job fails instead of reporting that nothing was found

### Requirement: A pull request's docs guards read its own wiki pages

CI SHALL check out the wiki for the documentation guards at the branch named exactly like the pull
request's head branch when the wiki has one and the pull request comes from this repository, at the
branch named exactly like the one a run was dispatched on when the wiki has one, and at the wiki's
default branch otherwise, a dispatch on a tag included. Each step that checks the wiki out SHALL pass
the run's event, its pull request's head repository and head branch, and its ref, and the checkout
SHALL decide the branch from them, where its self-test proves every case. In a merge queue's run, CI SHALL read the wiki's default branch
with the wiki branch of every pull request already merged whose branch still waits and whose name no
open pull request uses, and then of every pull request between the target branch's tip and the run's
head, the ones queued ahead of it that have not merged yet and then its own group's, merged onto it
in that order, leaving out a pull request from a fork. The range SHALL start at the target branch's
tip, never at the event's base, which is the queue commit of the entry ahead when that one has not
merged. The branch name SHALL be read as data and never interpolated into a command. A waiting
branch the default branch already holds SHALL merge as nothing. A waiting branch that leaves the
wiki between the listing of its branches and its fetch, as the step after a pull request lands
merges it into the default branch and deletes it, SHALL be read from the default branch fetched
again, which holds its pages, and the checkout SHALL go on. When the wiki's branches cannot be
listed, when the commits between the target branch and the run's head do not end with the pull
request its ref names, when a branch the wiki still has cannot be fetched, or when two of its wiki
branches conflict, the checkout SHALL fail and leave nothing behind, rather than read the default
branch.

#### Scenario: A pull request that carries its wiki pages

- **WHEN** the wiki has a branch named like the pull request's head branch
- **THEN** the guards read that branch's pages

#### Scenario: A run with no wiki branch of its own

- **WHEN** the wiki has no branch of that name, or the run is not a pull request, a merge group nor a
  run dispatched on a branch
- **THEN** the guards read the wiki's default branch

#### Scenario: A run dispatched on a pull request's branch

- **WHEN** a run of the workflow is dispatched on a branch, as a pull request that changes the Apple
  track asks for its macOS jobs, and the wiki has a branch of that name
- **THEN** the guards read that branch's pages, as the pull request's own run does

#### Scenario: A run dispatched on a tag

- **WHEN** a run is dispatched on a tag named like one of the wiki's branches
- **THEN** the guards read the wiki's default branch

#### Scenario: A step that does not pass the run's facts

- **WHEN** a step of the workflow that checks the wiki out does not pass one of the facts the branch is
  decided from
- **THEN** the checkout's self-test fails, naming the step and the fact

#### Scenario: A pull request from a fork

- **WHEN** a fork's pull request has a head branch named like one of the wiki's branches
- **THEN** the guards read the wiki's default branch, since that wiki branch belongs to another
  pull request

#### Scenario: A name that is only the tail of a branch

- **WHEN** the head branch is `some-change`, and the wiki has `fix/some-change` and no `some-change`
- **THEN** the guards read the wiki's default branch

#### Scenario: The wiki's branches cannot be listed

- **WHEN** listing the wiki's branches fails, though cloning it would work
- **THEN** the checkout fails and leaves no directory behind

#### Scenario: A branch name written to run

- **WHEN** the head branch's name holds `$(touch pwned)` and a backquoted command
- **THEN** nothing it names runs

#### Scenario: A merge group of two pull requests that carry pages

- **WHEN** a merge group puts two of this repository's pull requests on main, each with a wiki branch
- **THEN** the guards read the default branch with both branches merged onto it

#### Scenario: A pull request already on main whose wiki branch waits

- **WHEN** the queue merged a pull request whose wiki branch nobody has merged into master yet
- **THEN** the next group's guards read that branch's pages too

#### Scenario: An entry queued behind a pull request that has not merged

- **WHEN** a merge group's entry sits behind a pull request the queue has not merged yet, so the
  event's base is that pull request's queue commit
- **THEN** the guards read that pull request's pages too, and not those of an open pull request
  outside the queue

#### Scenario: A merge group with a fork's pull request

- **WHEN** a pull request in the group comes from a fork whose head branch is named like a wiki branch
- **THEN** that branch is not merged

#### Scenario: A merge group whose commits do not name its pull request

- **WHEN** the commits between the target branch and the run's head do not end with the pull
  request its ref names
- **THEN** the checkout fails and leaves no directory behind

#### Scenario: Two wiki branches that conflict

- **WHEN** two pull requests in the group change the same lines of a page
- **THEN** the checkout fails and leaves no directory behind

#### Scenario: A waiting branch master already holds

- **WHEN** a merged pull request's wiki branch has been merged into master and kept
- **THEN** its merge brings nothing, and the guards read master with the group's pages

#### Scenario: A waiting branch merged and deleted while the run checks the wiki out

- **WHEN** a merged pull request's wiki branch is listed, then merged into master and deleted before
  the run fetches it
- **THEN** the run fetches master again, the guards read that branch's pages from it, and the
  checkout goes on

#### Scenario: A branch the wiki still has that cannot be fetched

- **WHEN** the fetch of a wiki branch fails while the wiki still lists it
- **THEN** the checkout fails and leaves no directory behind

### Requirement: Every docs guard reads one wiki, which a local run can name

Every test that reads the wiki SHALL find it through one locator: the directory `EQ_WIKI_DIR` names
when the variable is set, and `equantic-ui.wiki` beside the repository otherwise. An `EQ_WIKI_DIR`
that is set and empty, that names no directory, or that names a directory that is not a checkout of
the wiki, SHALL fail every guard rather than let it skip, and so SHALL a directory beside the
repository that is not a checkout of the wiki. A failing guard SHALL name the wiki it read: the
directory, and the branch and commit checked out there.

#### Scenario: A local run against a pull request's wiki branch

- **WHEN** `EQ_WIKI_DIR` names a worktree of a pull request's wiki branch
- **THEN** every guard reads that worktree, and the clone beside the repository is left as it is

#### Scenario: A typo in the variable

- **WHEN** `EQ_WIKI_DIR` is set and empty, names a directory that does not exist, or names one
  without the wiki's `Home.md`
- **THEN** every guard fails, saying what the variable names

#### Scenario: A stale directory beside the repository

- **WHEN** `EQ_WIKI_DIR` is unset and the directory beside the repository has no `Home.md`
- **THEN** every guard fails instead of reading no page

#### Scenario: A guard fails

- **WHEN** a guard finds a row the docs do not have
- **THEN** its message names the directory it read, and the branch and commit checked out there

### Requirement: The wiki's master moves with main

A pull request that changes what the wiki must say SHALL carry its pages in every language the wiki
reads them in, English, Portuguese, Spanish, French and German, a new page in all five, in one commit,
on a wiki branch named like its own branch, and that branch SHALL be merged into the wiki's master
when the pull request merges, and not before.

#### Scenario: A pull request adds a diagnostic

- **WHEN** a pull request adds a diagnostic code and carries its wiki rows on its wiki branch
- **THEN** its own guards pass, and every other pull request's guards, which read master, still
  pass without the rows

#### Scenario: The pull request merges

- **WHEN** the pull request merges into main
- **THEN** its wiki branch is merged into the wiki's master and deleted

### Requirement: The Copilot loop stops on its own

A pull request's author SHALL review the whole diff before opening it, and SHALL then sort every
finding of a Copilot round, those of the review's body included, as a defect (the code the pull
request changes does the wrong thing, or a guard passes where it should fail), as hardening,
documentation or a nit, or as wrong. A defect SHALL be fixed and proved both ways. Hardening,
documentation or a nit SHALL be fixed in the same push or filed as an issue, and a wrong finding
SHALL be answered with what shows so. Every thread SHALL be answered and resolved, since the ruleset
refuses a merge while one is open. A new round SHALL be requested only after a round that found a
defect, once per push of fixes, and never after the third round.

#### Scenario: A round that finds only nits

- **WHEN** every finding of a round is hardening, documentation or a nit
- **THEN** each is fixed in the same push or filed as an issue, and no new round is requested

#### Scenario: A round that finds a defect

- **WHEN** the second round finds a defect in the code the pull request changes
- **THEN** it is fixed and proved both ways, and a third round is requested after the push that carries every fix

#### Scenario: A defect after the third round

- **WHEN** the third round finds a defect
- **THEN** it is fixed and proved both ways, and no fourth round is requested

#### Scenario: A finding that does not hold

- **WHEN** a finding claims a failure that a measurement disproves
- **THEN** it is answered with that measurement and resolved, and no round is requested

#### Scenario: A draft

- **WHEN** a pull request is opened as a draft
- **THEN** no round starts until it is ready for review, and the author requests one if none has started a few minutes after

#### Scenario: A push with nothing to review

- **WHEN** a push only merges main, or only edits the pull request's body
- **THEN** it starts no round, since the ruleset does not review on push

### Requirement: A pull request merges on its own CI, against the current main

The repository's ruleset SHALL require the CI's jobs to pass: `test-runtime`, the three `test` jobs of
Ubuntu and the three of Windows (`conformance`, `web` and `rest`), `test (macos-latest)`, `samples`, the
three `build-platform-runtimes`, `build-packages`, `commit-messages`, `openspec`, `session-start`,
`wiki-checkout` and `package-extension`, so a pull request merges only on a CI run that saw the main it
lands on: on its own head kept up to date with main, or, once the ruleset merges through GitHub's merge
queue, on the queue's run of it together with every pull request ahead of it. The CI SHALL run every
one of those jobs on a merge group, and no job that publishes. Every job in a dependency chain SHALL be
required, since GitHub counts a job skipped for a failed dependency as passed, except one whose required job runs whatever
it ended in and fails unless it passed: an ask for a Mac, and the Windows job that builds the packages. `test (macos-latest)`,
`samples` and `build-packages` SHALL run on a merge group, a run by hand and
a push to main the merge queue did not prove, and SHALL be skipped by their own condition on a pull request's run, where each reports as
skipped under the name its required check names. Only the work of the first two SHALL take a macOS runner, since GitHub's
pool often gives a job none, and each SHALL ask for it again as "A Mac no runner gave is asked for again" says. The macOS
`build-platform-runtimes`, which packs a committed zip, SHALL run on Linux under its check's name. The packages SHALL be
built on Windows, where the workloads of the iOS and Android shells install, and `build-packages` SHALL check them on Linux
and only then hand them to the jobs that publish. On a tag,
`test (macos-latest)` and `samples` SHALL pass only on the proof of their commit's run in the merge queue, on main or by
hand, as the `release-publishing` spec says.

#### Scenario: main moved after the CI ran

- **WHEN** a pull request passed CI, and another pull request merged into main after it
- **THEN** it reaches main only through a run that includes the new main: the queue's run of its
  group, or, without the queue, CI again after main is merged into it

#### Scenario: A merge group

- **WHEN** the merge queue starts a run for a group
- **THEN** every required job runs and reports on it, and no job publishes a package or a release

#### Scenario: A workflow that never ran

- **WHEN** a workflow fails before it creates a job
- **THEN** the required checks never report, and the pull request stays blocked

#### Scenario: A red fact only a Mac answers

- **WHEN** a pull request turns a `[MacFact]` red
- **THEN** `test (macos-latest)` fails in the merge queue's run and the pull request does not merge

#### Scenario: A pull request's own run

- **WHEN** a push to a pull request runs the CI
- **THEN** `test (macos-latest)`, `samples` and `build-packages` report as skipped under their check names, the
  required checks are satisfied, and no macOS runner is taken

#### Scenario: A red test in one group

- **WHEN** a pull request turns a Conformance case red on Windows
- **THEN** `test (windows-latest, conformance)` fails and the pull request cannot merge

#### Scenario: A tag's run

- **WHEN** a `v*` tag runs the CI
- **THEN** `test (macos-latest)` and `samples` run on Linux under their check names and read their
  commit's proof, and neither takes a macOS runner

#### Scenario: The packages did not build

- **WHEN** a merge group's change stops a package from building on Windows
- **THEN** `build-packages` fails, and is never skipped for it, and no artifact named `nupkgs` exists

#### Scenario: A package that fails its check

- **WHEN** the packages build and one of them carries an assembly with no surface class
- **THEN** `build-packages` fails, and no artifact named `nupkgs` exists for a release to publish

#### Scenario: The macOS runtimes are packed

- **WHEN** a merge group's run packs `eQuantic.UI.Runtime.Osx64` and `.OsxArm64`
- **THEN** `build-platform-runtimes (macos-latest, Osx64, OsxArm64)` reports from a Linux runner, and each package
  holds the committed bun zip byte for byte

### Requirement: A commit message carries no tool's attribution

CI SHALL fail when a commit message of a pull request, of a merge queue's group, or of a push to main,
carries a tool's attribution in a shape the guard names: a wrapper's tags, a generated-with or
generated-by line naming the tool, an assistant's co-authorship, the attribution comment a project's
pull request opens with, or a link into the tool's own pages, a session's or a conversation's. The
range it reads SHALL come from the event that started the run: a pull request's base and head, a merge
group's base and head, which holds the squash commits the queue composed, or a push's before and
after. A named phrase SHALL be refused wherever a line break falls in it. Prose that names the tool,
and a balanced markup snippet a message quotes, SHALL pass. The guard's self-test SHALL hold a fixture
that isolates each named shape and an event of each kind, and CI SHALL run it on every push. The
repository's squash default SHALL take a pull request's title and its commits' messages, never its
body, so the message a squash writes on main is one the job already read on the pull request.

#### Scenario: A squash message that took a project's pull request body

- **WHEN** the squash message of a pull request opened from a project carries the body's attribution
  comment, its link to the conversation and its signature line
- **THEN** the `commit-messages` job fails on the push to main, naming each line

#### Scenario: A squash message the queue composed

- **WHEN** a merge group holds two squash commits and the first carries a tool's attribution
- **THEN** the `commit-messages` job fails on the group's run, before the commit reaches main

#### Scenario: A range the checkout cannot measure

- **WHEN** a pull request's or a merge group's base is not in the checkout
- **THEN** the `commit-messages` job fails instead of reading the head alone

#### Scenario: A signature the squash composer wrapped

- **WHEN** a signature line's phrase is broken across two lines, with no link on either
- **THEN** the guard refuses it, reported as wrapped

#### Scenario: A pull request whose body carries a tool's attribution

- **WHEN** it is squash-merged with the repository's default
- **THEN** the commit on main carries its title and its commits' messages, and nothing of its body

#### Scenario: Prose that names the tool

- **WHEN** a commit message says the diff was reviewed in Claude Code, wrapped after the tool's first word, and quotes CLAUDE.md's first line
- **THEN** the guard passes it

### Requirement: A picture in the README is a capture, taken again when its screen changes

Every picture the root `README.md` shows of a sample SHALL be a capture on record in
`assets/readme/captures.json`, which names the files the pictured screen is written in and the digest
each had when the picture was taken. The test suite SHALL fail when one of those files changes,
naming the picture and the target of `scripts/capture-readme.sh` that takes it again, and SHALL pass
again only when the record holds the files as they are. A picture SHALL be still, or a GIF whose record names its still, the
PNG of the same name, which every package's readme SHALL show in its place, since nuget.org gives an
animated image no control to stop it and GitHub gives one. A picture SHALL be written in the README as a Markdown
image named by its path in the repository, which GitHub draws on every branch and in a fork. A package's readme SHALL be that README with each picture at its full address under the tag of
the package's own release, written when the package packs, since nuget.org shows a readme's HTML as
text and draws nothing from a path.

A capture taken on an Android emulator SHALL be taken only once the emulator's status bar has said it allows its demo
mode, has then been commanded, and says it is in it, and only while the app's own window is up and the system's splash
screen is not. What never comes SHALL fail the target by name, with what the script changed on the emulator put back.

#### Scenario: A pictured screen changes

- **WHEN** a file a picture's screen is written in changes
- **THEN** `ReadmeCapturesTests` fails, naming the picture, its target and the file

#### Scenario: The picture was taken again

- **WHEN** the picture is taken again and the files are recorded with `EQ_UPDATE_README_CAPTURES=1`
- **THEN** the test passes

#### Scenario: A picture nobody recorded

- **WHEN** `README.md` shows a picture that has no entry in the record, or the folder holds a file
  the README does not show
- **THEN** the test fails, naming it

#### Scenario: A picture named another way

- **WHEN** `README.md` names a file of `assets/readme` through an `<img>` tag, a link, a full address
  or a path written another way
- **THEN** the test fails, naming it, since GitHub or nuget.org would not draw it

#### Scenario: A picture that moves

- **WHEN** the folder holds a picture that moves, an animated GIF or a PNG with an animation chunk, and its
  record names no still, or a still that is not the PNG of the same name, or a still that moves
- **THEN** the test fails, naming it

#### Scenario: A GIF with its still

- **WHEN** `README.md` shows `hero.gif`, and its record names `hero.png`, a PNG that does not move
- **THEN** the test passes, GitHub draws the GIF, and every package's readme shows `hero.png` at its
  release's address where the README shows the GIF

#### Scenario: A package packs

- **WHEN** a package packs
- **THEN** the readme inside it is `README.md` byte for byte, but for each picture's path, which is
  the picture's address under `v<the package's version>`, and each GIF, which is its still

#### Scenario: A capture of nothing

- **WHEN** a capture holds almost no colour under its status bar
- **THEN** `scripts/capture-readme.sh` refuses it where it is taken, and a phone target takes it again
  for up to a minute, since that is an app that has not drawn yet

#### Scenario: A python3 with no Pillow

- **WHEN** a target of `scripts/capture-readme.sh` runs with a `python3` that has no Pillow
- **THEN** it fails before it builds anything, saying Pillow is missing

#### Scenario: A screenshot that cannot be taken

- **WHEN** the simulator or the emulator refuses a screenshot
- **THEN** the target fails after that one try, with the refusal's own words

#### Scenario: A check that refuses for another reason

- **WHEN** the check refuses a capture for a reason other than a picture of nothing
- **THEN** the target fails after that one try, with the check's own reason

#### Scenario: A repository on an external volume

- **WHEN** the repository lives where the simulator may not write, as an external volume under `/Volumes`
- **THEN** the simulator's screenshot is written into the user's temporary directory and moved into the
  raw captures, and the target takes its pictures

#### Scenario: A status bar that notices late

- **WHEN** the emulator's status bar notices the setting that allows its demo mode only some time after it is written
- **THEN** no command is sent before it does, and every picture shows 9:41

#### Scenario: A status bar that never allows its demo mode

- **WHEN** a minute passes and the status bar has not said it allows its demo mode
- **THEN** the target fails naming the demo mode, takes no picture, and puts the emulator's settings back

#### Scenario: A splash screen

- **WHEN** the system still shows the app's splash screen
- **THEN** no picture is taken, and after a minute of it the target fails naming the splash screen

#### Scenario: An Android that cannot say

- **WHEN** the emulator runs an Android older than 12, whose status bar does not say whether it is in its demo mode
- **THEN** the target fails before it builds anything, naming the emulator's Android and the one it needs

### Requirement: A docs guard reads every language a page is written in

A docs guard that holds a wiki page to the tree SHALL read every copy of the page the wiki has: the
English page at its root and each translation at `locale/<culture>/<Page>-<culture>.md`. The English
and the Portuguese page SHALL stay named as the contract, so that a rename that lost one fails rather
than leave the guard reading nothing. A guard that reads a language by its words SHALL fail on a
language it has no words for, rather than leave the page unread. An allowance to carry a retired
spelling SHALL name the English page and cover every translation of it, and SHALL be stale only when
no copy of the page carries the word.

#### Scenario: A translation tells the history its page is allowed to tell

- **WHEN** the German, Spanish and French copies of `PackageArchitecture` name `eQuantic.UI.Core`, which the English page is allowed to name
- **THEN** `WikiVocabularyTests` passes, where it failed every pull request reading the wiki's master

#### Scenario: A translation short of a row

- **WHEN** the wiki has a German Diagnostics page without a code `docs/DIAGNOSTICS.md` documents
- **THEN** `WikiDiagnosticsTests` fails, naming `de` and the code

#### Scenario: A language the guard cannot read

- **WHEN** the wiki has a French Capabilities page and the guard has no French word for an unavailable contract
- **THEN** `WikiShellRealizationsTests` fails, naming `fr` and the words it lacks

### Requirement: An event of the ledger is a file of its own until a release folds it

An event SHALL be recorded as a file of its own under `docs/ledger/`, holding the entry as the
chronology of `docs/LEDGER.md` will hold it: one list item that opens with its date and what
happened, with every further line a continuation of it, and that cites an issue or a pull request.
The test suite SHALL fail on a file there that is not such an entry, naming the file and what it
lacks. A release SHALL fold the files into the chronology, after its last entry, in order of date
and then of file name, and SHALL remove them. A fold SHALL write nothing when it refuses one entry.
`docs/ledger/folded.json` SHALL record the chronology as the last fold left it, and the test suite
SHALL fail when the chronology differs from the record, saying where an event is written.

#### Scenario: Two pull requests record an event each

- **WHEN** two branches cut from one commit each add a file under `docs/ledger/`
- **THEN** a merge of one into the other conflicts on nothing, on GitHub as on a developer's machine

#### Scenario: A file that is not one dated event

- **WHEN** a file under `docs/ledger/` opens with no date, holds two entries, holds a line that is
  no continuation of its entry, or cites no issue or pull request
- **THEN** `LedgerTests` fails, naming the file and what it lacks

#### Scenario: An entry written into the chronology by hand

- **WHEN** an entry is added to the chronology of `docs/LEDGER.md` and no fold wrote it
- **THEN** `LedgerTests` fails, saying an event is a file under `docs/ledger/`

#### Scenario: A release folds

- **WHEN** `./scripts/fold-ledger.sh` runs with files waiting
- **THEN** the chronology ends with their entries in order of date and then of name, every other
  line of `docs/LEDGER.md` is as it was, the files are gone, and the record holds the chronology as
  it is

#### Scenario: A fold with nothing waiting

- **WHEN** the fold runs with no file waiting
- **THEN** `docs/LEDGER.md` is byte for byte as it was

#### Scenario: A fold meets an entry it refuses

- **WHEN** one waiting file is not an entry, or the chronology already holds an entry's first line
- **THEN** the fold fails naming it, and `docs/LEDGER.md` and every waiting file are as they were

#### Scenario: A deliberate change to the chronology

- **WHEN** the chronology itself is changed on purpose and recorded with `EQ_UPDATE_LEDGER=1`
- **THEN** the test passes

### Requirement: A conformance case runs only C# the build accepts

The conformance harness SHALL read, for every case it transpiles, what the build refuses in the
case's C#, where the build reads it and by the build's own rule: the converter's diagnostics over
the text the case would run, an error refusing and a warning not, and the build's own verdict on the
declarations of the case's prelude, every check a build runs beside the converter included, which
SHALL owe nothing to a prelude asked before it. A case
whose C# the build refuses SHALL fail before either side runs, naming each refusal by its id and
text, unless the case declares the refusal it pins. A case that declares one SHALL pass only when its
C# compiles, the build refuses the case's own C# with that id, and every other refusal of the case or
of its prelude carries the same id, and SHALL run nothing on either side.
A path of the harness that compiles a source as an app's build does SHALL read the errors of every
module before it keeps the modules that wrote text.

#### Scenario: A construct the build refuses, measured as a translation

- **WHEN** a case compares `return (from a in new[] { 1, 2 } let f = a * 2 select f).Sum();` with
  .NET
- **THEN** it fails before anything runs, naming EQ2008 and its text, where it ran the query's
  source and answered 3 against .NET's 6

#### Scenario: A case written for a fence

- **WHEN** a case declares that the build refuses that query with EQ2008
- **THEN** it passes, and nothing runs on either side

#### Scenario: The fence lifts

- **WHEN** a case declares a refusal and the build accepts the case's own C#
- **THEN** it fails, saying the build accepts the case's own C# and showing the JavaScript the build
  writes

#### Scenario: A refusal the case does not name

- **WHEN** a case declares EQ2004 and the build refuses its C# with EQ2008
- **THEN** it fails, naming the EQ2008 refusal

#### Scenario: A refusal of the prelude alone

- **WHEN** a case declares EQ1007, its prelude declares a record with two methods of one name, and
  the build accepts the case's own C#
- **THEN** it fails, saying the build accepts the case's own C#, where the prelude's refusal used to
  stand in for it and would have kept the case passing after its own fence lifted

#### Scenario: A prelude refused for the same reason

- **WHEN** a case declares EQ2008, its own C# holds a query with a `let`, and its prelude declares a
  record whose method holds one too
- **THEN** it passes

#### Scenario: A prelude refused for another reason

- **WHEN** a case declares EQ2008, its own C# holds a query with a `let`, and its prelude declares a
  record with two methods of one name
- **THEN** it fails, naming EQ1007 and the record

#### Scenario: A case that is not C#

- **WHEN** a case declares a refusal and its C# does not compile
- **THEN** it fails, saying the case must be C# that compiles

#### Scenario: A warning

- **WHEN** the converter reports only a warning for a case's C#, as EQ2110 for a number read with no
  culture
- **THEN** the case runs and is compared with .NET

#### Scenario: A prelude the build refuses

- **WHEN** a case's prelude declares a record with two methods of one name
- **THEN** the case fails before anything runs, naming EQ1007 and the record

#### Scenario: A prelude only the build's scan refuses

- **WHEN** a case's prelude declares a class with a field typed as a nested type of a server-only owner
- **THEN** the case fails before anything runs, naming EQ2010 and the class

#### Scenario: Two preludes that declare one type name

- **WHEN** two preludes declare one type name differently, one refused (with EQ1007, or with EQ2010
  by the build's scan) and one accepted, and the build's verdict is asked of each in both orders
- **THEN** each answers its own verdict in either order

#### Scenario: A module refused before it writes text

- **WHEN** a source the harness compiles as an app's build does holds a class with two methods of
  one name, and no case names the class
- **THEN** the source fails, naming EQ1007 and the class, where the module was dropped for having no
  text and every case passed

### Requirement: Issues carry points, and a delivered issue is pointed by what it delivered

An issue on the board SHALL carry its points in the board's `Estimate` field, one of 1, 2, 3, 5, 8 or
13, and an issue bigger than 13 SHALL be split into sub-issues. A delivered issue that carries no
points SHALL be given the points the size of what it delivered says: the lines changed in the merged
pull requests that closed it, a pull request's lines shared equally among the issues it closes, the
files a tool writes left out, read against a scale whose limits double at each step (under 200 lines
is 1, under 400 is 2, under 800 is 3, under 1,600 is 5, under 3,200 is 8, under 6,400 is 13, and 21
past it).

#### Scenario: A pull request closes two issues

- **WHEN** a merged pull request that changed 1,000 lines closed two issues, and neither was pointed
- **THEN** each is given the points of 500 lines, 3

#### Scenario: A tool's lines are not work

- **WHEN** a pull request changed 120 lines of a source file and 900 of a `PublicAPI.Unshipped.txt`
- **THEN** the size it gives the issue it closes is 120 lines

#### Scenario: A person's points stand

- **WHEN** a delivered issue was given 8 points before its work began
- **THEN** it keeps 8, whatever its pull requests' size says

### Requirement: The board's Roadmap shows real dates and a measured forecast

`scripts/roadmap.py` SHALL measure the pace as the points delivered over the last 28 calendar days,
never divided by fewer than seven, and plan the open work with one lane per epic. A lane SHALL rank by
the issue it works next: first by the milestone that issue's work belongs to, the earliest due date
first, then by its epic's Priority (Urgent, High, Medium, Low, and an epic with none after Low). Each
day the lanes that rank first SHALL take the whole pace and share it equally. What a lane leaves of
its part, because it ran out of work or because its next issue ranks lower, SHALL go to the lanes that
rank next the same day. Inside a lane the work that carries the earliest milestone SHALL come before
work begun outside it. With
`--apply` it SHALL write on every epic and feature the Start date its work really began, the Target
date it really ended once delivered, and the plan's dates otherwise, and SHALL show In progress a
parent whose sub-issues show it under way and Done a closed issue. It SHALL never close an issue, and
its report SHALL give each open milestone the plan's date, a range from repeated runs, and the date it
would land with all the pace. It SHALL list the open issues the plan cannot count as they are, each
with what it lacks.

#### Scenario: The highest priority takes the pace

- **WHEN** an Urgent epic and a Medium epic both have work, and the Medium one delivered more in the
  window
- **THEN** the Urgent epic's work is planned first with the whole pace, and the Medium epic waits

#### Scenario: A finished lane hands its place on

- **WHEN** the epics that rank first run out of work partway through a day, and another epic ranks
  next
- **THEN** that epic starts the same day, with what the day has left

#### Scenario: A milestone's work goes ahead of a higher priority

- **WHEN** a Medium epic holds an issue of the earliest milestone, and an Urgent epic holds work in no
  milestone
- **THEN** the milestone's issue is planned first, and the Medium epic ranks below the Urgent one once
  its milestone work is done

#### Scenario: A parent's sub-issues are all closed

- **WHEN** a feature is open and every sub-issue it has is closed
- **THEN** the report lists it for a person to close, the plan counts it as work of its own, and the
  board is not told to close it

#### Scenario: The board already shows the plan

- **WHEN** the script is run with `--apply` and then run again the same day
- **THEN** the second run reports "The board already shows this."

### Requirement: The board's sprints are filled from what closed and what the plan finishes

`scripts/roadmap.py` SHALL keep the board's Iteration field as sprints of two weeks on the grid of its
first iteration, named Sprint N in order of start, adding sprints before them until the first holds the
repository's first day and after them until the last holds the end of the plan. With `--apply` it SHALL
put every delivered issue with no sub-issue in the sprint holding the day it closed, every open issue
with no open sub-issue shown In progress or In review in the sprint holding today, and every other
open issue with no open sub-issue in the sprint holding the day the plan ends it. It SHALL take an
issue out of its sprint when the plan no longer reaches it, and SHALL leave an open issue's sprint as
it is when no pace was measured. Its report SHALL list the issues shown under way for a week or more
with no pull request.

#### Scenario: The plan reaches past the last sprint

- **WHEN** the board's last sprint ends on 2026-10-26 and the plan ends an issue on 2026-12-01
- **THEN** sprints are added from 2026-10-27, two weeks each, until one holds 2026-12-01, and the issue
  is put in it

#### Scenario: The project is older than its board

- **WHEN** the board's first sprint starts on 2026-09-15 and the repository was created on 2026-01-22
- **THEN** sprints are added before it, two weeks each, until one holds 2026-01-22, and that one is
  Sprint 1

#### Scenario: A parent works below

- **WHEN** a feature is open and one of its sub-issues is open
- **THEN** the sub-issue is put in a sprint and the feature in none

#### Scenario: Work under way is this sprint's

- **WHEN** an issue is shown In review and the plan, which ranks its epic low, ends it three sprints
  from now
- **THEN** it is put in the sprint holding today

#### Scenario: The board already shows the sprints

- **WHEN** the script is run with `--apply` and then run again the same day
- **THEN** the second run reports "The board already shows this."

### Requirement: A wiki snippet implements an SDK interface as the interface is

Every C# block of every wiki page, in every language the page is written in, SHALL be compiled against
the SDK's assemblies, and a type it declares over an interface of the SDK SHALL declare each member it
names like one of that interface's with the interface member's signature: its kind, its type with its
nullability, and a method's parameters. A member the block leaves out SHALL NOT be an offence, since a
block is a fragment, and a type the compilation cannot bind SHALL compare by the name the page wrote.
An interface `src/` declares that the compilation cannot resolve SHALL be an offence, so that a snippet
over it is never passed unread. The guard SHALL fail when it compared no member.

#### Scenario: A theme example the interface moved away from

- **WHEN** a copy of the DesignSystem page writes `public string? TextFamily => "…"` in a theme over `IAppTheme`, whose `TextFamily` is a `FontFamily?`
- **THEN** `WikiImplementationsTests` fails, naming the copy, its line, the type written and the interface's

#### Scenario: An interface the test host does not carry

- **WHEN** a snippet implements an interface `src/` declares in an assembly `eQuantic.UI.Web.Tests` does not reference
- **THEN** the guard fails, naming the interface and saying to reference the project that declares it

#### Scenario: A fragment of a theme

- **WHEN** a snippet's theme declares three of `IAppTheme`'s members with their types and elides the rest
- **THEN** the guard passes

### Requirement: Every test runs where it can answer, once

CI SHALL run every test project under `tests/` on Linux and on Windows, and on macOS, whole, every
test project that references the Apple track (`Native.Shell.Apple`, `.MacOS`, `.iOS`,
`Native.Engine.Metal`) or holds a test that asks for macOS in its file (a MacFact, MacTheory or
MacFontFact, `OperatingSystem.IsMacOS()`, `OSPlatform.OSX` or `[SupportedOSPlatform("macos")]`), with
the Apple workloads installed. Those projects SHALL be derived from the tests and never listed. A
project that runs no test SHALL fail the job, as SHALL a derivation that finds no project. The job
that packs the packages SHALL run no test.

#### Scenario: A new Apple-only fact

- **WHEN** a test class in a project that asked nothing of macOS before gains a `[MacFact]`
- **THEN** the macOS job runs that project

#### Scenario: A fact that probes the device

- **WHEN** a test in a project that references the Apple track skips unless a Metal device is there
- **THEN** it runs on macOS, though its file names no operating system

#### Scenario: A project that answers the same everywhere

- **WHEN** no test of a project asks for macOS and it does not reference the Apple track
- **THEN** it runs on Linux and Windows, and not on macOS

### Requirement: A new push to a pull request cancels the run it replaces

CI SHALL cancel a pull request's run in progress when the same pull request starts a new one, and
SHALL never cancel, nor queue behind another, a run on a tag, on a merge group or started by hand. Main's
runs SHALL go one at a time: a push SHALL wait for the run in progress, which SHALL NOT be cancelled, and SHALL
take the place of any other that waits.

#### Scenario: Two pushes to a pull request

- **WHEN** a pull request gets a second push while the run of the first is still going
- **THEN** the first run is cancelled and the second one runs

#### Scenario: A push to main while pull requests run

- **WHEN** main gets a push while a pull request's runs come and go
- **THEN** main's run goes to the end

### Requirement: Each system's tests run as parallel groups

CI SHALL run each system's test projects as parallel jobs, one per group: the Conformance project, the
Web project, and every other project found under `tests/`. The projects SHALL be found and never
listed, so a new project lands in a group without an edit to the workflow. A group that finds no
project SHALL fail, and a job SHALL name every red project of its group at its end.
A project whose every target framework is a phone's (`-android`, `-ios`) is an app that a script runs on an
emulator, and SHALL be in no group.

#### Scenario: A new test project

- **WHEN** a project is added under `tests/` and nothing else changes
- **THEN** it runs in the `rest` group on every system

#### Scenario: An app that builds for a phone alone

- **WHEN** a project under `tests/` targets `net10.0-android` and nothing else
- **THEN** no group holds it, and one that targets `net10.0` beside it is in its group as before

#### Scenario: A named project renamed away

- **WHEN** the Conformance project is renamed and the grouping is not
- **THEN** the `conformance` group finds no project and its job fails, saying so

### Requirement: A restore reads its packages from a cache keyed on their versions

The jobs that restore .NET packages SHALL restore them from a cache keyed on the runner's system, the
job, and a hash of every line that declares a package or a version (the package items and `...Version`
properties of the project, props and targets files, `global.json` and the `packages.lock.json` files),
with no fallback to another key's cache. An edit that declares no package SHALL keep the key, and one commit SHALL have one
key on one system, whatever order a machine's disk gives its files in. The repository's own packages (`equantic.*`) SHALL never be kept in the cache. A pull request reads the caches main's own
run saved and never a merge group's, so main SHALL run everything, whatever the merge queue proved, until a whole run
has ended at the packages the repository declares.

#### Scenario: A version changes

- **WHEN** a pull request changes the version of a referenced package
- **THEN** its jobs miss the cache and restore from nuget.org

#### Scenario: A version change reaches main

- **WHEN** a pull request that changed the version of a referenced package merges through the queue
- **THEN** main's run is whole and saves the caches of the new key, and the pushes after it repeat nothing again

#### Scenario: A project edit that declares no package

- **WHEN** a pull request adds a property or a `<Compile Remove>` to a project file
- **THEN** its jobs restore from the same cache as before

#### Scenario: Two machines read one commit

- **WHEN** two Linux runners key the same commit, and their disks list its files in different orders
- **THEN** both name the same cache, and the mark a whole run of main left is found by the next push

#### Scenario: A package this repository built

- **WHEN** a job restores an `equantic.*` package it packed
- **THEN** that package is not in the cache the next run restores

### Requirement: The lockfile Dependabot watches is the tree that runs

Every tree the pipeline installs SHALL be resolved from a lockfile that GitHub's dependency graph
reads, or from a lockfile that a check compares, package for package and version for version, with
one the graph reads. The runtime's `package-lock.json` SHALL resolve the same `name@version` set as
its `bun.lock`, both SHALL record the ranges of its `package.json`, and the tests SHALL fail naming
what differs when they do not. The extension's Marketplace publish SHALL run the vsce that its
`package-lock.json` pinned, installed with `npm ci`, and SHALL NOT resolve a tree of its own at
publish time.

#### Scenario: A fix updates the runtime's bun.lock and not its mirror

- **WHEN** a change moves `vitest` in `src/eQuantic.UI.Runtime/bun.lock` and leaves
  `package-lock.json` as it was
- **THEN** the Web tests fail, naming the `vitest` version found only in each lockfile and the
  command that resolves the other

#### Scenario: A range moves in the runtime's manifest alone

- **WHEN** a change moves the `vitest` range in `src/eQuantic.UI.Runtime/package.json` and neither
  lockfile is resolved again
- **THEN** the Web tests fail, saying the lockfiles were not resolved from the manifest as it is

#### Scenario: The extension is published

- **WHEN** an `ext-v*` tag runs `publish-extension`
- **THEN** it installs the extension's `package-lock.json` with `npm ci` and publishes the verified
  archive with the vsce that install put in `node_modules/.bin`

### Requirement: The extension is published with no stored credential

The extension's Marketplace publish SHALL authenticate through the Marketplace's trusted publishing,
with `vsce publish --oidc` and the job's own OIDC token, and the job that publishes SHALL read no
secret and SHALL run no package's install script, since any of its steps can ask for that token. A
check run on every pull request SHALL fail a workflow that breaks any of these.

#### Scenario: A stored token comes back

- **WHEN** a change makes `publish-extension` read `secrets.VSCE_PAT`
- **THEN** `scripts/check-publish-packages.sh` fails, saying the job reads a stored credential

#### Scenario: The install runs the tree's scripts

- **WHEN** `publish-extension` installs with `npm ci` and no `--ignore-scripts`
- **THEN** the check fails, saying the job runs install scripts beside its token

#### Scenario: The job loses its token

- **WHEN** `publish-extension` is not granted `id-token: write`
- **THEN** the check fails, saying so

### Requirement: No page holds a conflict a merge left

The docs guards SHALL fail when a page of the wiki, in any of its languages, or a Markdown file git tracks in
this repository holds a git conflict marker, naming the file and the line: `<<<<<<<`, `|||||||`, `=======` or
`>>>>>>>`, alone on its line or followed by a space. A line of seven `=` SHALL count as a marker only inside a
conflict another marker opened, under a blank line or at the start of a page, so a title's Setext underline
never fails.

#### Scenario: A conflict committed into a wiki page

- **WHEN** the guards read the wiki at the commit before d7728c2, whose `Upgrading.md` holds a conflict
- **THEN** they fail naming `Upgrading.md` and its markers' lines, where every docs guard passed

#### Scenario: A title's underline

- **WHEN** a page underlines a title with `=======` on the line under it
- **THEN** the guards pass

### Requirement: An issue is created whole

An issue SHALL be created with what the plan counts it by. Every issue needs a type. An epic needs its
Priority and nothing above it. Every other issue needs an open parent under an epic, and points, one
of 1, 2, 3, 5, 8 or 13, except a feature or a story created to be split, which carries none of its own. `scripts/new-issue.py` SHALL refuse, before any request, an issue that lacks
one of them, naming what it lacks. It SHALL create the issue with its type, parent, milestone,
assignee and priority, put it on the board with its points and status, read it back, and fail naming
whatever did not land. An issue the board's own workflow adds at the same moment SHALL still get its
points and status. A session's `PreToolUse` hook SHALL refuse the other ways a session creates an
issue (`gh issue create`, the GraphQL `createIssue`, a REST `POST` to `/issues` and an MCP tool that
creates one), naming the script, and SHALL let a read, a comment, an edit and a phrase quoted in an
argument pass. It SHALL read the file of a script the command runs, and the scripts that file runs one
level down, and refuse the command when one of them creates an issue (`gh issue create` as a line or
as an argument list, or the GraphQL `createIssue`); `scripts/new-issue.py` and the hook itself SHALL
pass.

#### Scenario: A task with no points

- **WHEN** `scripts/new-issue.py --type Task --parent 160 --title … --body-file …` is run
- **THEN** it exits 2 naming the points, and no issue is created

#### Scenario: An epic with no priority

- **WHEN** an epic is to be created without `--priority`
- **THEN** the script exits 2 naming the priority

#### Scenario: The board adds the issue at the same moment

- **WHEN** the board's own workflow adds the new issue as the script does, and GitHub refuses the
  script's add with `Content already exists in this project`
- **THEN** the script makes the add again, sets the status and the points on the item it answers, and
  the issue is read back whole

#### Scenario: The add is refused for another reason

- **WHEN** GitHub refuses the script's add with anything else, or with the same refusal on every try
- **THEN** the script exits 1 saying the issue was created but not whole, naming the refusal

#### Scenario: A session runs gh issue create

- **WHEN** a session's Bash command is `gh issue create --title x`
- **THEN** the hook exits 2, the command does not run, and the session is told to use the script

#### Scenario: A commit message names the command

- **WHEN** a session commits with a message that says "gh issue create"
- **THEN** the hook lets the commit run

#### Scenario: A script creates an issue inside itself

- **WHEN** a session runs `python3 file-subissues.py 1128 task …`, whose file calls
  `["gh", "issue", "create", …]` from a `subprocess`
- **THEN** the hook exits 2 and the script does not run

#### Scenario: A script only reads issues

- **WHEN** a session runs a script whose file lists or comments on issues and creates none
- **THEN** the hook lets it run

### Requirement: An issue a person took is left to them

An issue SHALL be taken by assigning it. Every issue starts assigned to the owner's account, which
every agent session works as; an issue assigned to anyone else SHALL be that person's, and so SHALL
one labelled `good first issue`, which is kept for a person's first step. No session SHALL start such
an issue or push to a branch of its. A contributor SHALL take an issue by assigning it to themselves
and moving it to In progress, and an issue already In progress SHALL be someone's, whoever it is
assigned to. `CONTRIBUTING.md` and the Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say so.

#### Scenario: A session looks for its next issue

- **WHEN** a session picks the next issue from the board, and an open issue in Backlog is assigned to
  a contributor rather than to the owner's account
- **THEN** the session passes over it, as it does an issue labelled `good first issue`

#### Scenario: A contributor takes an issue

- **WHEN** a contributor assigns an issue in Backlog to themselves and moves it to In progress
- **THEN** the issue is theirs, and no session starts it or pushes to a branch of its

### Requirement: The pipeline runs what a change can affect

CI SHALL classify a pull request's or a merge group's change by the paths it touches, with
`scripts/ci-changes.sh`, whose self-test it runs first. A change whose every path is a document, or is under
`benchmarks/`, which has a solution and a workflow of its own and which the repository's build compiles none of, SHALL
run the test groups that read documents and the guards every change runs, and skip the build, the
conformance suite, the runtime's tests, the Mac jobs, the samples and the extension; a change whose
every path is the VS Code extension's SHALL build the extension and run no .NET test; any other change,
and any change the classifier cannot read, SHALL run everything. A change that touches `benchmarks/`, the root README.md, `global.json`, the benchmark's workflow
or the CI workflow, and any change the classifier cannot read, SHALL also run the benchmark harness's tests, which hold the committed
`benchmarks/REPORT.md` and the README's benchmark section to the report writer's output, and the self-test of the
script that publishes a run; that job SHALL NOT be a required check. A tag, a manual run and a push to main the merge queue did not prove SHALL
run everything. The required checks SHALL report under their names whatever runs.

#### Scenario: A pull request that changes only documents

- **WHEN** a pull request changes only Markdown outside the packed and compiled folders, docs/ or openspec/
- **THEN** its run tests the `web` and `rest` groups on both systems, skips the build, conformance, the
  Mac jobs and the samples, and every required check reports success

#### Scenario: A pull request that changes only the benchmark

- **WHEN** a pull request changes only paths under benchmarks/
- **THEN** its run is that of a change of documents, and it also runs the benchmark harness's tests

#### Scenario: A pull request that changes the root README

- **WHEN** a pull request changes the root README.md, which carries the benchmark's section
- **THEN** its run is the whole pipeline and the benchmark harness's tests, and a hand edit to the section fails them

#### Scenario: A pull request that changes code

- **WHEN** a pull request changes any path the classifier does not know as a document, as the benchmark's or as the
  extension's
- **THEN** its run is the whole pipeline, as before

#### Scenario: Two merges land in a row

- **WHEN** a second push reaches main while the run of the first is still going
- **THEN** the first run ends, and the second waits for it and then runs, in place of any other push that waited

#### Scenario: A pull request that changes only the benchmark's workflow

- **WHEN** a pull request changes `.github/workflows/benchmarks.yml`
- **THEN** its run also runs the benchmark harness's tests and the self-test of the script that workflow calls

### Requirement: A merge group the queue discarded does not keep its run

The CI SHALL cancel the run of every merge group the queue discarded, which it tells by the group's ref being deleted, or by its pull request being closed though the ref stayed, while the group's commit is not on main. Every merge group's run, every push to main and a run by hand SHALL sweep the workflow's unfinished merge-group runs, the sweeping run's own included and cancelled last. A run whose ref exists and whose pull request is open, or whose commit is on main, SHALL NOT be cancelled. A lookup that fails any other way than a 404 of the ref SHALL cancel nothing and SHALL fail the sweep's step, which SHALL NOT fail its run. The sweep SHALL NOT be a required check.

#### Scenario: An entry ahead fails

- **WHEN** a group is discarded and the queue builds a new group behind the failed entry
- **THEN** the new group's run cancels the discarded group's run, and every live group's run goes on

#### Scenario: A pull request is merged past the queue

- **WHEN** a pull request in the queue is merged by hand, and the queue leaves the ref of the group it had made for it
- **THEN** the next sweep cancels that group's run

#### Scenario: A lookup fails

- **WHEN** the lookup of a group's ref, or of its pull request, answers 500
- **THEN** that run is left as it is, and the sweep fails, naming it

### Requirement: A branch named outside the convention is refused when it is created

A session's command that creates a branch of this repository named outside `<type>/<slug>` SHALL be
refused before it runs, by a `PreToolUse` hook, with the convention as the reason. A name that
already exists in the repository or on origin, a command aimed at another repository, and a command
the hook cannot read SHALL pass. The hook's self-test SHALL run the hook in a repository made for
it, and CI SHALL run that self-test.

#### Scenario: A tool's own prefix

- **WHEN** a session runs `git switch -c claude/fix-the-thing` in this repository
- **THEN** the command is refused, and the session is told the types and the shape of the slug

#### Scenario: Reached through another directory

- **WHEN** a session in another directory runs `cd` into this repository and then `git checkout -b wip`, or names it with `git -C`
- **THEN** the command is refused

#### Scenario: A message that names the command

- **WHEN** a session commits with a message, quoted or in a here-document, that contains `git switch -c claude/x`
- **THEN** the commit passes

#### Scenario: A branch that is already someone's

- **WHEN** a session checks out a pull request's branch under its own name, or resets `main` from origin with `git checkout -B main origin/main`
- **THEN** the command passes: the name exists, and is not this session's to choose

#### Scenario: The wiki's clone

- **WHEN** a session runs `git -C ../equantic-ui.wiki switch -c anything`
- **THEN** the command passes

### Requirement: An account outside the organization can create an issue

`scripts/new-issue.py` SHALL read the issue types from the repository, which answers them to any
account that can open an issue there, and SHALL NOT depend on what the organization answers only to
its members.

#### Scenario: A contributor creates a task

- **WHEN** an account that is not a member of the organization runs the script with a type, a parent and points
- **THEN** the issue is created with its type, on the board, as it is for a member

### Requirement: A hung samples job ends within its limit

Each ask of `samples` SHALL stop at 60 minutes and its edit-to-view step at 15, so a
measurement that hangs on the macOS runner fails the merge group within a known time rather than holding the runner,
and the queue behind it, until the runner dies. The job of the check's name, which reads what the asks answered, and on
a tag its commit's proof, SHALL stop at the proof reader's 240 minutes. The cross-target goldens step, which runs in
`test (ubuntu-latest, rest)`, SHALL stop at 10 minutes. The edit-to-view step SHALL bound every wait it makes on Chrome,
and SHALL fail naming the one that ran out.

#### Scenario: The edit-to-view step hangs

- **WHEN** the edit-to-view step does not end
- **THEN** it is stopped 15 minutes after it started, the job fails with the step's log, and no Mac is asked for again

#### Scenario: Chrome stops answering the edit-to-view step

- **WHEN** Chrome accepts the connection and never completes the socket's handshake, or never answers a command
- **THEN** the step fails within 30 seconds of that wait, saying what Chrome did not do

#### Scenario: The cross-target goldens step hangs

- **WHEN** the cross-target goldens step does not end
- **THEN** it is stopped 10 minutes after it started, the job fails with the step's log, and the step after it keeps
  every picture the browser had drawn

#### Scenario: The runner cannot end its own step

- **WHEN** the runner is too starved to stop the step at its limit
- **THEN** GitHub's service stops the job 60 minutes after it started

#### Scenario: A tag's samples waits for its commit's run

- **WHEN** a tag's `samples` reads a run of its commit that does not end
- **THEN** the reader fails at its own deadline, and GitHub's service stops the job 240 minutes after it
  started at the latest

### Requirement: A change declares its public API in a file of its own

A change SHALL declare the public members it adds and the ones it retires in
`PublicAPI.Unshipped.<branch>.txt` beside each project it touches, named by the whole branch with its
`/` written as `-`. The build SHALL read every `PublicAPI.Unshipped.*.txt` beside the project's own
`PublicAPI.Unshipped.txt`. `scripts/public-api.sh update` SHALL write into that file, declare an entry
once across every file, retire an entry RS0017 names (one `PublicAPI.Shipped.txt` declares by a `*REMOVED*`
line in the change's file, leaving `Shipped` as it is, and one an Unshipped file declares by taking it out of
that file, the two told apart by the file's name), remove a change's file left with nothing but its header,
and refuse on `main` or a detached HEAD unless `EQ_API_CHANGE` names the change. `update` SHALL read the path
the build printed as the shell running it names that path, so it does the same on Windows under Git for
Windows' bash as on Linux and macOS, and SHALL fail, listing them, when the build reports an entry it cannot
place in a project's declaration files.

`update` SHALL read the projects the change touched, those with a changed file in their folder, one a file moved out
of included, and those that link one from another folder, each compiled once a round, and SHALL print which. It SHALL
read every project when asked with `--all`, when a file every project imports changed, and when there is no main to
compare with. A project it reads that does not build, for a reason other than a platform the host lacks, SHALL fail
`update` with the build's own words, and a run that stops before the surface settles, by itself or interrupted, SHALL
leave no project whose next build says nothing of what is undeclared. `update` SHALL read the analyzer's answer on a
machine of any language, and SHALL fail while the build still reports an entry it declared nothing for.

`scripts/public-api.sh ship` SHALL fold every Unshipped file into
`Shipped` and remove the changes' files.

#### Scenario: Two changes each add a public member

- **WHEN** two pull requests each add a public member to the same project and land one after the other
- **THEN** neither conflicts with the other, since each declared its member in its own file

#### Scenario: update on main

- **WHEN** `update` runs on `main` with no `EQ_API_CHANGE`
- **THEN** it refuses and names `EQ_API_CHANGE`, writing nothing

#### Scenario: A release folds every file

- **WHEN** `ship` runs with entries in the project's own file and in two changes' files, one of them a
  `*REMOVED*` line
- **THEN** `Shipped` holds every addition and not the retired entry, the project's own file holds
  nothing but its header, and the changes' files are gone

#### Scenario: update on Windows

- **WHEN** `update` runs under Git for Windows' bash with a new public member and a shipped entry whose
  member is gone
- **THEN** the member is declared in the change's file, the entry is retired with a `*REMOVED*` line, and
  `Shipped` still holds it

#### Scenario: A diagnostic the script cannot place

- **WHEN** the build reports an RS0016 or RS0017 whose path names no project's declaration files
- **THEN** `update` lists it and exits with a failure, never printing that it declared what changed

#### Scenario: update on a change to one project

- **WHEN** `update` runs on a branch that changed files of one project alone
- **THEN** it builds that project's surface once a round, compiles no other project again, and prints its name

#### Scenario: A shared source file changes

- **WHEN** the change edits a file of `src/Shared` that a project links
- **THEN** `update` reads that project, and a change to the root's `Directory.Build.props` reads every one

#### Scenario: A machine that speaks another language

- **WHEN** `update` runs where dotnet answers in Portuguese, on a change that adds a public member
- **THEN** the member is declared, as on a machine that answers in English

#### Scenario: A type moves from one project to another

- **WHEN** the change moves a source file of a public type from one project's folder to another's
- **THEN** `update` reads both, so the entry is retired in the one and declared in the other

#### Scenario: A project that references one whose surface moved

- **WHEN** a change adds a public type to one project and a public member that exposes it to another
- **THEN** one round reads both, and declares the entries of each in its own project's file

### Requirement: A citation names the file and the code, never the line

A fenced citation in the repository's documents SHALL be written `File.cs  code` and SHALL be found in
the file it names exactly once: its first forty characters once, or, when those occur more than once,
the whole quote once. A prose citation that names a member SHALL be written `File.cs Member`, and the
file SHALL declare the member. A line number beside a quote or a member SHALL be refused.

#### Scenario: A line moves in a cited file

- **WHEN** a pull request adds lines above code the audit quotes
- **THEN** the audit does not change, and the guard finds the quote where the code now stands

#### Scenario: A quote occurs twice

- **WHEN** a quote's text occurs twice in the file it names
- **THEN** the guard fails, naming the citation and the count

#### Scenario: A number comes back

- **WHEN** a fenced citation is written `File.cs:12  code`
- **THEN** the guard fails, asking for the number to be dropped

### Requirement: The served runtime's budget is a base and a delta per change

The served runtime's budget SHALL be the base the last release folded, in `Budgets/served-runtime.json`, plus a delta
per change in `Budgets/served-runtime/<branch>.json`, each holding `deltaBytes` and what they `bought`. A change SHALL
be measured against the commit it is measured from: `EQ_RUNTIME_BASE`, its fork from `origin/main` on a named branch,
or the checkout's first parent, whose runtime SHALL be built as the Server's `BundleRuntime` builds its own. A change
that grows or shrinks the runtime by any byte SHALL record a delta of its own, and SHALL fail without one, and the
delta it records SHALL be what it moved, within 1% of the budget. Growth past 1% of the base and every delta and a shrink past
5% of it SHALL fail, the 1% being the margin for measurement noise. `EQ_UPDATE_RUNTIME_BUDGET=1` SHALL write the bytes
the change grew the runtime by against the commit it is measured from, and SHALL refuse without `EQ_RUNTIME_BOUGHT`. A
delta that says nothing it bought, or records no bytes, SHALL fail. `scripts/fold-runtime-budget.sh` SHALL fold every
delta into the base, write each as a row of `docs/SERVED-RUNTIME-GROWTH.md` under the release's version with the pull
request whose commit added it, and remove the deltas, and SHALL write nothing when one file is not a delta.

#### Scenario: Two changes each cross the ceiling

- **WHEN** two pull requests each take the runtime past 1% and each record its delta
- **THEN** neither conflicts with the other, and the budget after both lands is the base and both deltas

#### Scenario: A change grows the runtime under the margin

- **WHEN** a change grows the runtime by 63 bytes, under 1% of the budget, and records no delta
- **THEN** the budget test fails, naming the 63 bytes, and passes once the change records its 63 bytes

#### Scenario: A change shrinks the runtime

- **WHEN** a change takes 200 bytes off the runtime and records no delta
- **THEN** the budget test fails until the change records its -200 bytes

#### Scenario: A change grows nothing while main did

- **WHEN** a change touches no source of the runtime, and `main` stands over the base and its deltas
- **THEN** the change owes no delta

#### Scenario: A shrink with no negative delta

- **WHEN** a change takes the runtime more than 5% under the base and every delta
- **THEN** the budget test fails until the change records a negative delta

#### Scenario: A release folds the deltas

- **WHEN** the fold runs over a base of 1,000 bytes and deltas of +30, added by #101, and -10, added by #102
- **THEN** the base is 1,020, the growth page holds a row for each with its pull request under the release's version,
  and the deltas are gone

### Requirement: A contributor's pull request waits for the owner's approval, and the owner's is approved by a workflow

The `main` ruleset SHALL require one approving review. A workflow on `pull_request_target`, running as `main` holds it
and running no code of the pull request, SHALL approve a pull request whose author, event actor and every commit are the
owner's account and whose head is a branch of this repository; it SHALL NOT approve any other pull request, nor a push another
account makes to the owner's branch.

#### Scenario: The owner opens a pull request

- **WHEN** the owner's account, or a session working as it, opens a pull request from a branch of this repository, or
  pushes to one, or moves one out of draft
- **THEN** the workflow approves it, and the merge queue accepts it once its checks are green

#### Scenario: A contributor opens a pull request

- **WHEN** another account opens a pull request
- **THEN** the workflow does not approve it, and it waits for the owner's review before it can enter the queue

#### Scenario: A contributor pushes to the owner's branch

- **WHEN** another account pushes a commit to a branch of an open pull request the owner wrote
- **THEN** the workflow does not approve that push, and the ruleset dismisses the earlier approval

### Requirement: A wiki page is written the way the documentation site reads it

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, how a wiki page is
written for the documentation site that `eQuantic/equantic-ui-web` builds from the wiki and one release
of the SDK:

- a section a release brings SHALL carry, on the line under its heading, the version mark of the release
  it ships in, which an italic summary SHALL NOT replace, and a change to what a section already
  documents SHALL be a subsection of its own under its own mark, leaving the older section's text and
  example as they were. A mark SHALL be the first thing under its heading and the only one in its section,
  since the site gives a section to the last mark in it, and `WikiMarkPlaceTests` SHALL read every page in
  every language and fail naming the page, the line and the heading of each mark that is not. A mark over
  a page's first section covers the page, and SHALL be the only one there;
- each release, once tagged, SHALL add its entry to the Changelog, which is written in English alone:
  `## <version>` above the previous release's, its date, its links to Upgrading and to its release page,
  and the summary it is published with, the first paragraph of its annotated tag's message after the
  version line, while Upgrading keeps what the release asks of an app's code;
- the sidebar SHALL keep the reader's journey, and a new page SHALL go into the section whose reader
  needs it, in every sidebar;
- a guide page SHALL say what the current release does, its history going to Upgrading and the
  Changelog, and a feature SHALL keep the one mark of the release it arrived in.

Version Management SHALL name the Changelog entry as a step of a release, beside the Upgrading entry.

#### Scenario: A session reads the agreement

- **WHEN** a session reads "Documentation and the ledger" in `CLAUDE.md` or in `AGENTS.md`
- **THEN** it finds the four rules, and the wiki's Home ("For contributors") named for the mark's syntax

#### Scenario: One copy says the rules and the other does not

- **WHEN** a commit adds or changes the rules in one copy of the Workflow section only
- **THEN** `WorkflowSectionTests` fails, naming the first line that differs

#### Scenario: A section a release brings, with no mark

- **WHEN** a pull request documents a new API in a section with no mark, as Components' "A style of your
  own for lists, cards and tables" was
- **THEN** the site's `DocsSnippetTests` compiles its example against the release the site is built from,
  which lacks the API, and fails

#### Scenario: An italic summary in the mark's place

- **WHEN** a section opens with an italic line that summarises it and no `*Since …*` line with its
  `eq:since` comment, as Components' "A style of your own" sections for .73, .74 and .76 did
- **THEN** the section has no mark: the site shows it to a reader of any release, and compiles its
  example against the release the site is built from

#### Scenario: The same section under the mark of the release it ships in

- **WHEN** the section carries `*Since **0.2.0-preview.N***` with its `eq:since` comment, N later than
  the release the site is built from
- **THEN** the site skips its example until it is built from N, and compiles it from then on

#### Scenario: A documented behaviour changes

- **WHEN** a release changes what a section already documents, as 0.2.0-preview.78 changed an upload's
  refusal
- **THEN** the change is a subsection under the mark of that release, and a reader who pins an earlier
  release on the site reads the older text and example as they were

#### Scenario: A mark halfway down a section

- **WHEN** a section holds text and then a mark, as Photon's "Drawing your own pixels" held one for each of
  three releases
- **THEN** `WikiMarkPlaceTests` fails, naming the page, the mark's line, the section's heading and the line
  its text starts on, and naming a second mark in the section with the line of the first

#### Scenario: A mark that shares its line

- **WHEN** a mark stands at the end of a line of text under its heading, or on the heading's own line, which
  the site gives to the section before that heading
- **THEN** `WikiMarkPlaceTests` fails, naming the page, the line and the heading

#### Scenario: A mark over a page's first section

- **WHEN** a page carries its mark after its opening words and before its first section, as Uploads does
- **THEN** the mark covers the page, and `WikiMarkPlaceTests` passes

#### Scenario: A release writes Upgrading and no Changelog entry

- **WHEN** a release adds its `## To <version>` to Upgrading and, once tagged, no `## <version>` to the
  Changelog
- **THEN** the site's `ChangelogPageTests` fails once the site is built from that release, naming the
  missing entry

### Requirement: One concept is written once

The repository SHALL hold a guard, `NoRepeatedCodeTests` in `tests/eQuantic.UI.Web.Tests/Coverage/Repetition`, that
reads the runtime's hand-written TypeScript (never a spec, a fixture, a `*.generated.ts` file or `shared/components/`,
which the transpiler writes) and the C# source the transpiled twins are written from, and finds every window of six
consecutive lines of code that is written in two places. A blank line, a comment, an `import` and a `using` directive
SHALL NOT be lines of code, and a name the file declares as a local, a parameter or a catch binding SHALL be compared by
where it first appears in the window, never by its spelling. Nothing else SHALL be normalized.

The pairs of files that share windows, with the count of windows each, SHALL be a baseline,
`repeated-code.baseline.txt`, that may only SHRINK:

- a pair that is not in the baseline, or that shares more windows than the baseline records, SHALL fail the guard,
  naming both places by file and line;
- a pair that shares fewer SHALL fail it too, until the baseline is regenerated with
  `EQ_UPDATE_REPEATED_CODE_BASELINE=1`, which SHALL write a removal and refuse a pair that is new or has grown;
- an entry SHALL carry its reason, `not looked at yet` where nobody has decided whether the two are one concept.

The guard SHALL run in the test group of `Web.Tests`, which every leg of CI runs whole.

#### Scenario: A block of six lines is copied into another file

- **WHEN** a change copies six consecutive lines of code from one file into another, comments and blank lines between
  them aside, and the pair is not in the baseline
- **THEN** the guard fails, naming `first-file:first-line-last-line` and `second-file:first-line-last-line`

#### Scenario: A copy is renamed

- **WHEN** the copied block renames its locals and its parameters
- **THEN** the guard still finds it

#### Scenario: A listed pair grows

- **WHEN** a pair the baseline lists shares one window more than its count
- **THEN** the guard fails with the count it had and the count it has

#### Scenario: A listed pair is made one implementation

- **WHEN** a change removes the repetition of a listed pair
- **THEN** the guard fails until the baseline is regenerated, and the regenerated diff is that pair's line gone or its
  count lower

#### Scenario: The regenerator is asked to write a copy

- **WHEN** `EQ_UPDATE_REPEATED_CODE_BASELINE=1` is set and a pair is new or has grown
- **THEN** the run fails and the baseline is left as it was

#### Scenario: Five lines are not a window

- **WHEN** two files share five consecutive lines of code and no sixth
- **THEN** the guard finds nothing

### Requirement: A wiki section is written on the page of its kind

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, which wiki page a
section goes on now that the longest pages are split: Components SHALL hold the component model, a base
of the app's own and the catalog; what the components share SHALL go on Interaction and Accessibility,
Fields and Styles, Lists and Data, or Layout, Links and Overlays, by its kind; and Code Editor and Photon
SHALL say what an app writes, with how each draws on Code Editor Internals and Photon Engine Internals.
It SHALL say that a wiki branch cut before a page was split carries its change, whole and in every
language, to the page its section moved to.

#### Scenario: A session documents a component's keyboard behaviour

- **WHEN** a pull request documents how a component answers the keyboard or what a screen reader hears
- **THEN** its section goes on Interaction and Accessibility, in the five languages, and not on Components

#### Scenario: A branch cut before the split rebases on master

- **WHEN** a wiki branch that edited a section of Components which moved, such as what a list row or a
  dialog shows in place of a string, rebases on master
- **THEN** the rebase conflicts on Components, and its change goes on the page the agreement names for
  the section, Interaction and Accessibility, whole and in every language

#### Scenario: A page grows a section about how the SDK draws

- **WHEN** a pull request documents how the code editor or Photon draws, measures or lays out
- **THEN** the section goes on Code Editor Internals or Photon Engine Internals, and the guide page keeps
  what an app writes

### Requirement: A stable major release is preceded by the architecture review

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, that a release that
opens a stable major line (1.0.0, then each major after it) is preceded by the architecture review, run
from `.claude/skills/architecture-review` once the release's coordinator says every delivery that shapes
a contract is on `main`, and that its tag waits while an issue the review filed for a contract finding is
open. `CLAUDE.md`'s Version Management section SHALL say the same where it says what a release is, and
that a minor of a stable line does not wait for the review. The skill SHALL have the review file every
contract finding as an issue under the review's feature, in the release's milestone, and commit the
readings of `scripts/surface-inventory.cs` and `scripts/registration-probe.cs` beside its report, under
`docs/architecture-review/<version>/`.

#### Scenario: A session prepares the tag of 1.0.0

- **WHEN** a session reads the Workflow section or the Version Management section to tag 1.0.0
- **THEN** it reads that the architecture review runs from its skill first, once the coordinator says
  the surface has settled, and that the tag waits while a contract finding of the review is open

#### Scenario: The surface has settled before 1.0

- **WHEN** the coordinator of 1.0 says every delivery that shapes a contract is on `main`
- **THEN** the architecture review runs from its skill, writes `docs/ARCHITECTURE-REVIEW-1.0.md` with
  the two readings beside it, and files each contract finding under the review's feature in the 1.0.0
  milestone

#### Scenario: A contract finding is still open

- **WHEN** the version is ready to lose its prerelease label, and an issue the review filed for a
  contract finding is open
- **THEN** the release is not tagged

#### Scenario: A trial round ran early

- **WHEN** the maintainer asked for a trial round while lanes still changed the surface
- **THEN** its report says it is a trial, marks each finding against the lane it waits for, files
  nothing, and the review still runs once the surface has settled

#### Scenario: A minor release of a stable line

- **WHEN** the release is 1.1.0
- **THEN** it does not wait for an architecture review

### Requirement: The cross-target goldens check bounds every wait on the browser

`scripts/check-cross-target-goldens.cs` SHALL bound every wait it makes on Chrome and on the dashboard, and SHALL fail
naming the wait that ran out and the time it was given. Its run SHALL have a limit of its own, under the step's, that
bounds the waits together. A DevTools socket that closes SHALL fail every command still waiting on it at once, by name.
Every picture the browser draws SHALL be written the moment it is taken, so a run cut short leaves what was drawn.
CI SHALL run it on Linux, in `test (ubuntu-latest, rest)`, wherever the change touches code, a pull request's own run
included, and never on a macOS runner, where the browser took the machine with it. Its step
SHALL run after a red test project too.

The check SHALL state to Chrome what the machine would otherwise decide, a fine pointer and rasterization on the GPU's
path, over SwiftShader, so the scenes are drawn alike on a machine with a mouse and a GPU and on one with neither. It SHALL
ask Chrome whether it took them, and fail naming the one it did not before it compares a scene. No bound SHALL be widened for a machine.

#### Scenario: The machine has no mouse and no GPU

- **WHEN** the check runs on a CI runner, which has neither
- **THEN** the page is drawn at a mouse's density and on the GPU's path, where the bounds were measured, as on a Mac

#### Scenario: Chrome does not take what it was told

- **WHEN** Chrome reports no fine pointer, or rasterizes or composites in software
- **THEN** the run fails saying which, and what Chrome draws with, rather than reporting scenes that moved

#### Scenario: Chrome stops answering

- **WHEN** Chrome does not complete the socket's handshake, or does not answer a navigation, a capture or a script
- **THEN** the run fails at that wait's bound with `Gave up waiting <time> for <the wait>`, and stops the browser

#### Scenario: Every wait is slow

- **WHEN** each answer comes just inside its own bound, so the run as a whole outlasts its limit
- **THEN** the run fails at its limit, naming the wait it was in

#### Scenario: A run is cut short

- **WHEN** a wait runs out, or the step's limit stops the run, after some scenes were photographed
- **THEN** those pictures are in the output folder, and the step after it keeps them

#### Scenario: The check of the waits fails itself

- **WHEN** the self-check every run makes first holds a wait on work that never ends
- **THEN** the wait fails at its bound and at the run's limit, by name, and a wait that held instead fails the
  self-check within 5 seconds rather than hanging it

#### Scenario: A pull request changes what the browser draws

- **WHEN** a pull request moves a scene past its golden's bounds in the browser alone
- **THEN** `test (ubuntu-latest, rest)` fails on the pull request's own run, before it enters the merge queue

### Requirement: Two Upgrading entries under one release merge without a conflict

The wiki's `.gitattributes` SHALL mark every copy of the Upgrading page, in every language it is
written in, `merge=union`, and the merge queue's checkout of the wiki SHALL merge in git's `diff3`
conflict style. Two wiki branches that each append an entry under the same release's heading SHALL
then merge without a conflict, through `git merge` and through `scripts/checkout-wiki.sh`, with each
entry whole, but for the first two entries of a release just opened, which the guards name. The docs
guards SHALL fail when a copy of Upgrading holds a release's heading twice,
the same subsection heading twice in one release's section, the same opening bold line twice above
the section's first subsection, a heading with text right above it, a list item under a line of
text that neither opens a list nor belongs to one, or its releases out of newest-first order,
naming the line, and when a copy is not marked `merge=union`.

#### Scenario: Two branches each add an entry

- **WHEN** two branches cut from one commit each append a bullet to "What got simpler" and a
  section to the newest release of every copy of Upgrading, and one is merged into the other in the
  `diff3` style
- **THEN** the merge conflicts on nothing, and each page holds the first branch's entry and then
  the second's, each whole, and nothing the guards refuse

#### Scenario: The merge queue's checkout reads a group with two entries

- **WHEN** a merge group holds two pull requests whose wiki branches each added an entry under
  Upgrading's next release, on branches cut before the wiki's master marked the page union
- **THEN** `scripts/checkout-wiki.sh` merges both onto master, and the page holds both entries, each
  under its blank line, in the group's order

#### Scenario: A merge in git's default style

- **WHEN** the same two branches merge in git's default conflict style
- **THEN** the merge conflicts on nothing, and the guards name the second entry's heading, which
  meets the first entry's last line

#### Scenario: Two branches each add the first entry of a release just opened

- **WHEN** the newest release's section holds its "What got simpler" line and nothing else, and two
  branches each add an entry to it, and merge in the `diff3` style
- **THEN** the merge conflicts on nothing, and the guards name the second entry's bullet, which
  stands under the first entry's last line

#### Scenario: Two branches each add the release's heading

- **WHEN** two branches each add the same release's heading above the newest, and merge
- **THEN** the merge conflicts on nothing, and the guards name the heading kept twice

#### Scenario: A copy of Upgrading not marked union

- **WHEN** a copy of Upgrading is not marked `merge=union` by the wiki's `.gitattributes`
- **THEN** `WikiUpgradingPagesTests` fails naming it, and the merges of the scenarios above conflict

### Requirement: A change to the framework reads what the company site says of it

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, that the company's site, equantic.tech, built from `eQuantic/equantic-web` and checked out at `../equantic-web`, describes the framework and shows code written against it. It SHALL also say that:

- a pull request that changes what the framework does, or what an app writes to use it, SHALL search that site's `src/` on its `origin/main` for what it changes;
- its body SHALL name either the site's pull request that corrects it, or say that the site says nothing it changes;
- a sentence the change makes false SHALL be corrected at once, in a pull request of the site opened beside this one;
- what the site can show only once the change is on nuget.org SHALL wait for the site's bump to that release, which follows every release in a pull request of the site's own.

Version Management SHALL name the site's bump as a step after a release. The pull request template SHALL carry the search as a checklist item.

#### Scenario: A session reads the agreement

- **WHEN** a session reads "Documentation and the ledger" in `CLAUDE.md` or in `AGENTS.md`
- **THEN** it finds the company site, where its repository sits, the search a pull request makes, and what waits for the site's bump

#### Scenario: One copy says the rule and the other does not

- **WHEN** a commit adds or changes the rule in one copy of the Workflow section only
- **THEN** `WorkflowSectionTests` fails, naming the first line that differs

#### Scenario: A change makes a sentence of the site false

- **WHEN** a pull request renames, replaces or withdraws what the site describes or shows
- **THEN** the search finds the sentence or the example on the site, and the site's pull request that corrects it is opened beside this one and named in this one's body

#### Scenario: A change the site says nothing of

- **WHEN** the search finds nothing the change alters on the site
- **THEN** the pull request's body says so, and no pull request of the site is opened

#### Scenario: A capability the site can show only after a release

- **WHEN** a pull request adds an API or a capability that the site's pinned release does not have
- **THEN** the site shows it in its bump to the release that ships it, and not before, because the site restores the SDK from nuget.org

### Requirement: A push to main repeats nothing the merge queue passed

A push to main SHALL build and test nothing when the merge queue proved its commit, and SHALL take no macOS runner for
it. A commit is proved when a merge group's run of the CI at that very commit ended each check main's rules require in
success or skipped, which is what the queue merges on. A run that skipped one rests on the commit before it, which SHALL be
proved as well: by a run of its own, on a merge group or on a push to main, that passed every required check, or by one that
rests in its turn on the commit before. The run and its checks SHALL be read from GitHub, by commit and by
name, and SHALL never be assumed. When there is no such run, when a check of it did not pass, or when a read fails, main
SHALL run everything.

Main SHALL also run everything when no whole run of main has ended at the packages the repository declares and at the CI's
own files as the commit holds them. A whole run that passes SHALL leave a mark that names both.

The guards that read a commit's messages, specs and scripts, and the sweep of the merge groups the queue discarded, SHALL
run on every push to main. The reader SHALL be exercised on every pull request against a stub of the API.

#### Scenario: A pull request merges through the queue

- **WHEN** the queue merges a pull request that changes neither a package's version nor the CI
- **THEN** main's run reads the queue's run of the commit, and starts no build, no test and no macOS job

#### Scenario: A commit that did not come through the queue

- **WHEN** main gets a commit no merge group ran, as three did on 2026-12-20
- **THEN** its run is whole

#### Scenario: A change of documents behind a commit nothing proved

- **WHEN** a commit is merged past the queue, a newer push replaces its run, and that push is a change of documents whose run in the queue skipped the macOS jobs
- **THEN** nothing is proved, and main's run is whole

#### Scenario: A change of documents behind a commit the queue proved

- **WHEN** the queue merges a change of documents, and the commit before it passed every required check in the queue
- **THEN** main's run starts no build, no test and no macOS job

#### Scenario: The proof cannot be read

- **WHEN** GitHub answers 502 to the read of the queue's run
- **THEN** main's run is whole, and its `changes` job says what could not be read

#### Scenario: A check the queue's run did not pass

- **WHEN** the queue's run of the commit holds `samples` cancelled, or no `samples` at all
- **THEN** nothing is proved, and main's run is whole

#### Scenario: The pipeline changes

- **WHEN** a pull request that changes `.github/workflows/ci.yml` merges through the queue
- **THEN** main's run is whole once, and the pushes after it repeat nothing again

### Requirement: A stable major release goes out with no known defect on what it promises

A release that opens a stable major line (1.0.0, then each major after it) SHALL NOT be published while an open issue of
type Bug holds it. Every open Bug SHALL hold it, whatever its milestone, unless it carries one of three labels: `native`,
for a bug only the native track meets, `tooling`, for one no app meets, and `known limitation`, for one the owner accepted
in words of their own on the issue. No session SHALL put the label `known limitation` on its own judgment, and the
release's notes SHALL name every limitation it stands for. `scripts/check-known-defects.sh <version>` SHALL name each bug
that holds the release and fail while there is one, and SHALL fail too when the bugs cannot be read or when none is found,
open or closed. An issue labelled `bug` with no type SHALL count as a Bug. The jobs of `ci.yml` that publish, to GitHub
Packages and to nuget.org, SHALL wait for it, and `publish-release.yml` SHALL run it before it logs in to nuget.org. A
preview, a minor and a patch SHALL pass without a question to GitHub. The Workflow section of `CLAUDE.md` and `AGENTS.md`
SHALL say the rule in both copies alike, and `CLAUDE.md`'s Version Management section SHALL say how it is checked before
the tag.

#### Scenario: A bug nobody placed is open on the day of the tag

- **WHEN** the version is 1.0.0 and an issue of type Bug is open with no milestone and none of the three labels
- **THEN** the script names it and fails, and no package is pushed, to nuget.org or to GitHub Packages

#### Scenario: The owner accepts a limitation

- **WHEN** the owner writes on a bug's issue that the release goes out with it, and the issue is labelled
  `known limitation`
- **THEN** the script lists it as accepted, it does not hold the release, and the release's notes name it

#### Scenario: A bug of the native track is open

- **WHEN** the version is 1.0.0 and the only open bugs are labelled `native` or `tooling`
- **THEN** the script passes and says how many there are of each

#### Scenario: A preview is published

- **WHEN** the version is 0.3.0-preview.3, 1.1.0 or 1.0.1
- **THEN** the script passes at once and reads no issue

#### Scenario: GitHub does not answer

- **WHEN** the open bugs of a stable major cannot be read
- **THEN** the script fails, and nothing is published

#### Scenario: A release that stopped halfway is finished

- **WHEN** `publish-release.yml` publishes what is left of 1.0.0, the check had passed in the tag's own run, and a bug was
  filed since
- **THEN** the answer of the tag's own run stands, and the remaining packages are published

### Requirement: A Mac no runner gave is asked for again

The CI SHALL ask for a macOS runner for the work of `test (macos-latest)`, and for that of `samples`, up to five times in one
run. An ask after the first SHALL be made only when no runner took the one before it, which is when GitHub calls it
`abandoned`. A test that failed, a job out of time and a job whose Mac was lost halfway, where a test may have failed before,
SHALL be answers, and nothing SHALL ask for them again. An ask SHALL fail when a step of it fails, and SHALL NOT be allowed to
fail and read as passed. Every ask of a job SHALL run the same steps. A run that was cancelled SHALL ask for nothing more.

The job of each required name SHALL run on Linux once its asks have ended, SHALL pass only when one of them passed,
and SHALL never be skipped for one that did not. When it fails it SHALL say which: the ask that did not pass, or that no
runner took any of them, and only then in the words of GitHub's own annotation, since those have a run asked for again by
itself. An ask SHALL NOT be a check the ruleset requires, so one that no runner took holds nothing back when a later one
passes.

A job whose chain holds an ask SHALL name the result of each job it needs, since GitHub skips a job for any skipped job of
its chain, and an ask that was not made is one.

What every end of an ask answers, and that each ask of the workflow is the same job made on the same condition, SHALL be
exercised on every pull request, against the workflow as written and against broken copies of it, in a job the ruleset
requires.

#### Scenario: The second ask gets a Mac

- **WHEN** no runner takes a merge group's first ask for `samples`, and one takes the second, which passes
- **THEN** the check `samples` passes, and the group merges without leaving the queue

#### Scenario: main's run whose second ask got the Mac

- **WHEN** no runner takes the first ask of main's push run, and the second passes
- **THEN** both checks pass and what waits for them runs, and nothing runs again, though GitHub calls the run failed

#### Scenario: A red test

- **WHEN** a Mac takes the first ask of `test (macos-latest)` and a test fails
- **THEN** no other Mac is asked for, the check fails naming the ask whose log holds the test, and the run is red

#### Scenario: A job out of time

- **WHEN** a Mac takes an ask of `samples` and it reaches its 60 minutes, so GitHub ends it as cancelled
- **THEN** no other Mac is asked for, and the check fails

#### Scenario: A Mac lost halfway

- **WHEN** a runner takes an ask of `test (macos-latest)`, a test fails, and the runner is lost before the job ends
- **THEN** no other Mac is asked for, and the check fails naming that ask, in no words that have the run asked for again

#### Scenario: GitHub has another word for a job no runner took

- **WHEN** no runner takes an ask, and its result reads neither `abandoned` nor any word known here
- **THEN** no other Mac is asked for, and the check fails saying the word

#### Scenario: A tag, where no Mac is asked for

- **WHEN** a release's tag runs, and its two Mac checks pass on their commit's proof
- **THEN** the template gate, the push to nuget.org and the release page run, and a gate that did not pass stops all of them

#### Scenario: The run is cancelled

- **WHEN** the queue discards a group whose ask still waits, and the sweep cancels its run
- **THEN** the waiting ask ends and no other is made

#### Scenario: No ask gets a Mac

- **WHEN** no runner takes any of the five asks
- **THEN** the check fails and says that no test failed and that GitHub gave it no Mac

#### Scenario: An ask that differs from the first

- **WHEN** a change edits one ask of the workflow, its condition or its steps, and leaves the others
- **THEN** the pull request's own run fails naming that ask

### Requirement: The merge queue reads the pages in a real browser

CI SHALL run every spec of `tests/e2e` in one Linux job, `browser`, on a merge group, on a run by hand and on a push to main the
merge queue did not prove, against the dashboard sample and the hydration site of this repository, built from the change and
served as they ship. The job SHALL be skipped by its own condition on a pull request's run, on a tag and on a change the
classifier says touches no code, and it SHALL NOT be a matrix, so that a skip reports under its name.

Which site and which engines a spec needs SHALL be written in the spec, on a line of its own with the reason, and SHALL be read
from there by the configurations: a spec that says nothing runs on the dashboard in Chromium. Every spec SHALL run in exactly
one configuration. A spec that edits the sources of a site SHALL run while no other spec does.

A case that fails SHALL fail the job, which SHALL keep the failure's trace. A case that passes only when run again SHALL be
named on the run's page.

#### Scenario: A page that stops with its chapter behind the bar

- **WHEN** a change stops the runtime from correcting where a page opened at a bookmark comes to rest
- **THEN** `browser` fails in the merge queue's run, naming the chapter that stands behind the bar

#### Scenario: A repair that only works where the page scrolls at once

- **WHEN** a change retires that correction a number of frames after the page loaded, whether or not it still moves
- **THEN** the case of the page that scrolls smoothly fails, and the one that scrolls at once passes

#### Scenario: A canvas that draws and hears nothing

- **WHEN** a change lets a canvas with a handler inherit that its layout takes no pointer
- **THEN** `browser` fails, naming what the browser finds under the pointer instead of the canvas

#### Scenario: A page in Production that asks for rebuilds

- **WHEN** a change opens the hot reload's stream without asking the server whether it streams rebuilds
- **THEN** `browser` fails, naming the path the page asked for

#### Scenario: A pull request's own run

- **WHEN** a push to a pull request runs the CI
- **THEN** `browser` reports as skipped, and no runner is taken for it

#### Scenario: A new spec

- **WHEN** a spec is added to `tests/e2e/tests` and nothing else changes
- **THEN** the queue's run runs it, on the dashboard in Chromium

#### Scenario: A new spec of the hydration site

- **WHEN** a spec whose line says `// On the hydration site: ` and what it reads there is added
- **THEN** the queue's run runs it against the hydration site, and the dashboard's configuration does not

### Requirement: A CI artifact is kept for as long as something reads it

Every step that uploads an artifact, in a workflow or in a local action, SHALL say how many days it is kept. What one job hands to another
SHALL be kept for 3 days, and the packages and the extension of a release tag's run for 90, since a release is finished from them later. A
pull request's own run SHALL NOT upload a package that none of its jobs reads.

#### Scenario: An upload that says nothing

- **WHEN** a workflow gains an upload with no `retention-days`
- **THEN** the server suite fails, naming the file and the line

#### Scenario: A pull request is pushed

- **WHEN** a pull request's own run packs the per-OS runtime packages
- **THEN** it uploads none of them, and the merge queue's run uploads them for `pack`

#### Scenario: A release is finished by hand

- **WHEN** a tag's run stopped halfway through publishing and `publish-release.yml` is run weeks later
- **THEN** the run's `nupkgs` artifact is still there
