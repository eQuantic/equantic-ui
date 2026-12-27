# AGENTS.md

The working agreement for every agent in this repository, and the way into the rest of it.

The project guide is [CLAUDE.md](CLAUDE.md): the product principle that decides designs, the
architecture, the build, the transpiler's rules and the release procedure. Read it before changing
anything, whatever agent you are. This file used to carry its own copy of that guide, and the copy
had fallen months behind (it still documented a Tailwind integration the tree no longer has); a
pointer cannot fall behind.

The section below is the same text as the Workflow section of `CLAUDE.md`, byte for byte.

## Workflow

The working agreement, for every session and every agent. This section is the same text in
`CLAUDE.md` and in `AGENTS.md`, and `WorkflowSectionTests` fails when the two copies differ: change
both in the same commit.

### Language

Talk to Edgar in Brazilian Portuguese in the chat. Everything committed or published is in English:
code comments, XML documentation, Markdown, commit messages, branch names, test names, pull requests
and issues, even where the file around it is in Portuguese. Never a code comment in Portuguese.

### Every change starts from an issue on the board

The board is the [eQuantic UI project](https://github.com/orgs/eQuantic/projects/11). Before the
branch, find the issue the change serves. If there is none, create it with `scripts/new-issue.py`, as
a SUB-ISSUE of the epic or feature it belongs to, with the right type (Epic, Feature, User Story, Task
or Bug): the script creates an issue whole or not at all, puts it on the board and reads it back, and
a session's hook refuses every other way of creating one (#1430). Its status moves with the work, in
the same step as git: In progress when the branch starts, In review when the pull request opens, Done
when it merges, through GraphQL (`updateProjectV2ItemFieldValue`).

A new issue carries its points in the board's Estimate field: 1, 2, 3, 5, 8 or 13, given against
what was delivered before it, and an issue bigger than 13 is a parent split into slices. An epic
carries its Priority instead (Urgent, High, Medium or Low), which is how the plan gives its lane the
pace: a milestone's work first, then the highest priority (#1429). Whenever the
work moves (an issue starts, a pull request merges), `python3 scripts/roadmap.py` reports the board's
real dates and the forecast of the rest, each milestone's included, and `--apply` writes them to the
board; `docs/ROADMAP-FORECAST.md` is the method.

An issue is taken by assigning it. Every issue starts assigned to the owner's account, which every
session works as, so one assigned to anyone else is that person's, and so is one labelled
`good first issue`, which is kept for a person's first step: no session starts it, and no session
pushes to a branch of its. A contributor takes an issue by assigning it to themselves and moving it
to In progress, and an issue already In progress is someone's, whoever it is assigned to.

### Branches

`<type>/<slug>`: the type is one of `feat/`, `fix/`, `chore/`, `refactor/`, `docs/`, `test/`,
`ci/`, `perf/` or `build/`, and the slug is the change in words, not an identifier:
`refactor/vocabulary-speaks-no-target`, `fix/the-sdk-does-not-dictate-your-xcode`,
`chore/0.2.0-preview.52`. Never a tool's or an agent's own prefix (`claude/…`, or whatever name a
session suggests): rename it before the first commit. A squash merge keeps no head ref, so the
branch list is the only place this convention is legible.

Nothing goes straight to `main`. A repository ruleset enforces `pull_request` and
`copilot_code_review` there and rejects a direct push; never commit onto `main` locally either.

### Commits

`emoji type: description`, in English, subject and body, emoji first: ✨ feat · 🐛 fix · 📝 docs ·
♻️ refactor · ✅ test · 🔧 chore · 👷 ci · ⚡ perf · 📦 build · 💄 style, and 🔀 merge for a merge
commit.

NEVER a co-authorship or attribution line, in any of these shapes:

```text
Co-Authored-By: <assistant or model name> <noreply@…>
<Assistant>-Session: <link back to a conversation>
🤖 Generated with <tool>
```

…or any other spelling of the same thing. They are placeholders on purpose: this section is pushed
like everything else, so it must not be the one place a real model identifier or conversation link
lives, and a reader who matched only the literal examples would have learned the wrong rule. The
rule is the CATEGORY: no co-authorship for an assistant, no session or conversation link, no tool's
signature line, whatever a harness's own default says. It holds for every artifact (commit messages,
pull request titles and bodies, code comments, documentation); naming the TOOLING in prose stays
allowed. The project's `.claude/settings.json` turns off every attribution Claude Code would add
(the commit trailer, the pull request footer and the session link), so it is not written in the
first place.

And a job compares, because reading it back is not enough: `scripts/check-commit-messages.sh`, run
by the `commit-messages` job, reads every commit message of a pull request and of `main`. Five squash
messages reached main carrying their composer's scaffolding while this rule was already written, and
all five came from the message composed at merge time, the one artefact nobody re-reads. That is why
the merge below composes nothing. Six more came from the pull request's body, which the squash took
whole, attribution a tool writes there included (#851): that is why the squash takes the messages of
the pull request's commits, which this job has already read, and never its body.

### Identity

Commits are authored and committed as `Edgar Mesquita <edgar@equantic.tech>`, set in the
repository's git config. In a cloud session, `.claude/hooks/session-start.sh` sets that identity in
every new container and turns commit and tag signing off there, because the container's signing key
is not the owner's.

### Pull requests

1. **Review it yourself, then open it yourself.** Before opening the pull request, review the whole
   diff (in Claude Code, `/code-review high` on the branch) and fix what the review finds: Copilot's
   first round starts on its own when a pull request that is not a draft opens (the ruleset skips
   drafts), and it should read a diff that has already been through a full review. If no round has
   started a few minutes after the pull request is ready for review, request it with
   `gh pr edit <n> --add-reviewer @copilot`. Work that is committed and pushed is parked on a branch
   nobody reviews. Opening the pull request is the last step of the work, so open it without
   waiting to be told, whatever a harness's own default says about not opening one unless asked.
2. **In English, and it closes its issue.** The title is `emoji type: description` and becomes the
   squash commit's subject; the body follows `.github/pull_request_template.md` and says
   `Closes #N`. Then READ BACK the body you posted: a tool may append its own "Generated with…"
   footer when the pull request is created, and that footer is deleted.
3. **Answer Copilot: three rounds at most, and stop at the first without a defect.** Its review is
   light and reveals a pull request a little at a time (#446 measured it), so a loop that waits for
   it to run dry pays one round per finding. Read the WHOLE review, its body included, where a
   finding can live without a thread ("Previously missed"). Sort every finding:
   - a **defect**, when the code this pull request changes does the wrong thing, or a guard passes
     where it should fail: fix it, prove the fix both ways, and it earns another round;
   - **hardening, documentation or a nit**, a "Previously missed" item that is not a defect
     included: fix it in the same push, or open an issue under the pull request's parent. It earns
     no round;
   - **wrong**, when the finding does not hold: answer it with what shows so, a measurement where
     one exists. It earns no round.

   Answer every thread and resolve it (GraphQL `resolveReviewThread`: the ruleset refuses a merge
   while one is open), and put every fix of a round in ONE push. When the round found a defect, ask
   for the next one with `gh pr edit <n> --add-reviewer @copilot` and wait for it; it takes a few
   minutes. The ruleset does not review on push (ruleset 21198869, `review_on_push` off, readable
   with `gh api repos/eQuantic/equantic-ui/rulesets/21198869`), so a merge from main, or a change to
   the body or the docs alone, costs no round. The loop ends at the first round with no defect, and
   after the third in any case: a defect found later is still fixed and proved, and anything else
   is sorted as in any round, without asking for another. When the account's GitHub credits are
   exhausted and Copilot cannot review, skip this step.
4. **Squash-merge on green CI, composing nothing.** The ruleset requires the CI's jobs (the list is
   the `working-agreement` spec's) on a run that saw the `main` the pull request lands on (#287). Once ruleset 21198869 merges
   through GitHub's merge queue (#1308), a reviewed, green pull request enters the queue through the
   GraphQL mutation `enqueuePullRequest(input: {pullRequestId: "<the pull request's node id>"})`,
   which answers its position: `gh pr merge <n>` asks for auto-merge, which this repository refuses
   ("Auto merge is not allowed for this repository"). The queue runs CI on it together with every
   pull request ahead of it, merges it
   with a squash when that run is green, and nobody merges `main` into a pull request only to bring
   it up to date. The ruleset also requires one approving review, so that a contributor's pull
   request waits for the owner's: the owner's own pull requests, every session's included, are
   approved by `.github/workflows/approve-owner-pull-requests.yml` (#1847), which runs on
   `pull_request_target` as `main` holds it and approves only when the author, the actor of the event and
   every commit are the owner's account. A pull request's own run skips `test (macos-latest)` and `samples`, which need
   a Mac, the scarcest runner, and `build-packages`; they report as skipped, satisfying their checks: the queue's run is
   the one that runs them (#1385), asking again inside the run for a Mac GitHub did not give, never for a test that failed
   (#2678), and a pull request that changes the Apple track asks for them on its branch first with
   `gh workflow run ci.yml --ref <branch>`. Until the queue is on, when `main` moved after the CI ran, merge `main` into the
   pull request first (CI runs again, and it costs no Copilot round), then `gh pr merge <n> --squash`.
   Either way the squash takes the repository's default, the pull request's title and its commits'
   messages, so the commit's subject IS the title that was already read and its body is what the
   `commit-messages` job read on the pull request, and reads again in the queue's run before it
   reaches `main`. If a message is composed anyway, it goes in a file and
   `./scripts/check-commit-messages.sh --file <file>` reads it before the merge. Last, once the pull
   request is on `main`, merge its wiki branch, when it has one, into the wiki's master (see
   Documentation below): the next pull request's guards read both, and a queue's run reads the wiki
   branches of its whole group already merged onto master.
5. **A release is Edgar's call.** Merging a pull request never implies one; `CLAUDE.md`'s Version
   Management section says what a bump touches. A release that opens a stable major line (1.0.0, then
   each major after it) is preceded by the architecture review, run from
   `.claude/skills/architecture-review` once the release's coordinator says every delivery that shapes a
   contract is on `main`, and its tag waits while an issue the review filed for a contract finding is
   open (#2355). It goes out with no known defect on what it promises either: every open Bug holds its
   tag, whatever its milestone, until it is fixed or the owner accepts it in writing as a known
   limitation (#2811). A bug carries the label `native` when only the native track meets it, or `tooling`
   when no app does, and those two hold nothing. `scripts/check-known-defects.sh <version>` names what
   holds it, and nothing is published, on nuget.org or on GitHub Packages, until it passes.

Do not open thin pull requests: group a coherent body of work (a slice, a family of bugs, a refactor
and the net that proves it). Commits inside it stay small; the pull request is the unit that must be
substantial.

### CI

`.github/workflows/ci.yml` runs on GitHub Actions. While GitHub Actions has no credits, the same
workflow runs on the eQuantic Space runner, followed with `eqs runs ls`, `eqs runs get <n>` and
`eqs runs logs <n>` (`--job <key>` for one job's full log). The environment has `EQS_API_URL` and
`EQS_TOKEN`, and its setup script installs `eqs`. `eqs runs ls` lists every repository of the
workspace and pull request numbers repeat across them, so confirm the run's `repo` with
`eqs runs get` before reading a failure as this repository's. The Space runner has no Docker daemon.

### Documentation and the ledger

Documentation changes with the behaviour it describes. This repository's Markdown changes in the
same pull request. The wiki reads in five languages, English at its root and Portuguese, Spanish,
French and German at `locale/<culture>/<Page>-<culture>.md`, and a wiki page changes in every one of
them it is written in, a new page in all five, in one commit on a branch of the wiki repository named
exactly like the pull request's own branch. CI checks that branch out for the
docs guards when it exists (`scripts/checkout-wiki.sh`), on the pull request's run and on a run
dispatched on its branch, so the pull request is checked against the
pages it brings, while every other one still reads master, and so does a pull request from a fork,
whose branch name can repeat one of this repository's. When the pull request merges, its wiki
branch is merged into the wiki's master (rebased on master first if master has moved) and deleted.
The Upgrading pages merge with git's union driver, which the wiki's `.gitattributes` names, so two
wiki branches that each add an entry under the next release's heading merge without a conflict
(#2401): an entry is a block of its own, a bullet appended to the release's "What got simpler" and
a `###` section appended to its section, never an edit of a line another entry wrote. Merge and
rebase the wiki with `-c merge.conflictStyle=diff3`, as the merge queue's checkout does, since in
git's default style a union shares the blank line two entries end with. What a union keeps that
nobody wrote, a release's heading twice, a line both branches edited kept twice, or the bullet of a
release's second entry under its first entry's text, fails `WikiUpgradingPagesTests`.
A page pushed to master before its change merges fails the wiki guards of every other pull request
(#406). Locally the guards read `equantic-ui.wiki` beside the repository, which every local run
shares, so keep that clone on master: to run them against a pull request's wiki branch, point
`EQ_WIKI_DIR` at a worktree of it (`git -C ../equantic-ui.wiki worktree add <dir> <branch>`).

The wiki is also the documentation site, [ui.equantic.tech](https://ui.equantic.tech), which
`eQuantic/equantic-ui-web` builds from the wiki and one release of the SDK, and the site reads more
of a page than its prose. So a page is written the way the site reads it (#2181):

- **What a release brings carries its version mark**, on the line under its heading:
  `*Since **0.2.0-preview.N***  <!-- eq:since 0.2.0-preview.N symbol="…" src="…" -->`, where N is
  the release it ships in, the one after the version `Directory.Build.props` holds, moved up when a
  release goes out before the pull request merges. The wiki's Home, under "For contributors", says
  how N is read from git, what `symbol`, `src` and `note` are and what `<!-- eq:releases -->` does,
  and `WikiVersionMarkTests` holds each mark of the English pages to the first release whose files
  hold its symbol. The mark is the first thing under its heading and the only one in its section, since
  the site gives a whole section to the last mark in it, wherever that mark sits, and
  `WikiMarkPlaceTests` fails naming each one, in any language, that is anywhere else (#2619). A change
  to what a section already documents is a subsection of its own, under
  its own mark, and the older section's text and example stay as they were: a reader who pins an
  older release on the site reads them, and the site's CI compiles every C# example against the release the site is built
  from, except one under the mark of a later release (`DocsSnippetTests`), so an unmarked example
  that uses a new API fails it. Components' "A style of your own for lists, cards and tables"
  reached the wiki with no mark and failed that guard on a site built from 0.2.0-preview.75, and
  Uploads' "Drawing your own" was rewritten in place for 0.2.0-preview.78's `UploadRefusal`, so a
  reader who pinned .77 read an example .77 does not compile. An italic summary under the heading
  does not stand in for the mark: Components' "A style of your own" sections for the inputs (.73),
  the navigation (.74) and the lists, cards and tables (.76) each carried one in its place.
- **Each release adds its entry to the [Changelog](https://github.com/eQuantic/equantic-ui/wiki/Changelog)**
  when it is tagged. The Changelog is written in English alone, and the site shows that page under
  every language's sidebar. The entry goes above the previous release's, newest first, in the shape
  every entry shares: the heading `## 0.2.0-preview.N`; a line with the date in italics,
  `*Month D, YYYY*`, a "What to change" link to `Upgrading#to-020-previewN` and a "Full notes" link
  to the release's page, `releases/tag/v0.2.0-preview.N`, joined by ` · `; then the summary the
  release is published with, the first paragraph of the annotated tag's message after its version
  line. The page's `<!-- eq:releases -->` makes each heading the mark of
  its own section, and the site's version menu lists the headings.
  [Upgrading](https://github.com/eQuantic/equantic-ui/wiki/Upgrading) keeps its
  `## To 0.2.0-preview.N`, in every language it is written in, for what the release asks of an
  app's code, and neither page stands in for the other. The site's tests fail when the Changelog
  has no entry for the release the site is built from (`ChangelogPageTests`), and the releases from
  .76 to .80 wrote Upgrading alone: the Changelog stopped at .75.
- **The sidebar follows the reader's journey.** `_Sidebar.md` is the site's navigation, and its
  sections come in the order a reader needs them: Start here (Home, Getting Started, Tutorial),
  Building screens, Pages and the server (Where Your Code Runs, Routes and Navigation, Server
  Integration, Security, Signing In, …), Testing, debugging and deploying, How it works, Reference,
  Other targets, Internals, and Releases (Changelog, Upgrading, Roadmap). A new page goes into the
  section whose reader needs it, in all five sidebars, beside every translation of the page, and a
  page no sidebar lists is filed under "More" on the site. Home's "Where to start" is the core
  reading order, and a page joins it only when every reader needs it, at the step where they do.
- **A guide page says what the current release does.** What a release used to do, until which
  release, what it no longer does: that history goes to Upgrading and the Changelog. A feature keeps
  the one mark of the release it arrived in, and a later change to it is the marked subsection the
  first rule asks for.
- **A section goes on the page of its kind.** Components holds the component model, a base of the
  app's own and the catalog. What the components share is on four pages beside it, each in the five
  languages: Interaction and Accessibility (`Interaction`: the interaction contract, the keyboard,
  focus, what a screen reader hears, the content a component takes in place of a string,
  `ContextMenu`, `Listener` and `RawGestureDetector`), Fields and Styles (`FieldsAndStyles`: a field
  for each kind of value, a style of the app's own and the builders for what repeats, the
  navigation's own content), Lists and Data (`ListsAndData`: `ListView`, `CustomScrollView`,
  `TreeView`, `Spreadsheet`, `Sortable`, `DropZone` and `DataTable`), and Layout, Links and Overlays
  (`LayoutLinksAndOverlays`: `Positioned`, the repeating grid, what is on screen, links, overlays and
  `WebFrame`). Code Editor and Photon say what an app writes, and how each draws is on Code Editor
  Internals (`CodeEditorInternals`) and Photon Engine Internals (`PhotonInternals`). A wiki branch
  cut before a page was split (wiki `3ae92e6` for Code Editor and Photon, `3809ed9` for Components)
  that changes a section which moved conflicts where it rebases on master: its change goes, whole
  and in every language, on the page its section moved to (#2289).

The company's site, [equantic.tech](https://equantic.tech), says what eQuantic.UI is too, and is
itself an app built on a release of it. Its repository, `eQuantic/equantic-web`, is private and sits
beside this one at `../equantic-web`. Its `/ui` page, the framework's line in its menu, products and
search, the frontend section of its install page, its tutorials, its code samples and its Auth
product's hosted screens describe the framework or show code written against it, in five languages,
and that code is text nothing compiles: when this was written, the counter on `/code-samples` still
built its tree with `new`, where an app writes factories. No release here moves that site, and
nothing here fails when a sentence there stops being true (#2539). So a pull request that changes
what the framework does or what an app writes to use it, a capability, a target, a public name, a
setting, a template, a command, searches that site's `src/` on its `origin/main` for what it
changes, and its body says what it found: the site's pull request that corrects it, opened beside
this one, or that the site says nothing it changes. A sentence the change makes false is corrected
at once, so the site never says what the framework no longer does. What the site can show only once
the change is on nuget.org, an example of a new API or a capability to announce, goes into the
site's bump to that release, which follows every release in a pull request of the site's own
(`global.json` and `Directory.Build.props` together). The site's `UiCopyTests` lists the keys that
describe the framework and holds them to carrying no number: a count, a size or a version is a link
to ui.equantic.tech, never a copy.

`docs/LEDGER.md` keeps the history, one entry per event, citing the issue. The entry is written as a
file of its own under `docs/ledger/`, never into `docs/LEDGER.md`: every pull request used to add
its line at the chronology's end, so any two open ones conflicted there on every merge, and a merge
GitHub performs reads no `.gitattributes` that could resolve it (#892). A release folds the files
into the chronology (`./scripts/fold-ledger.sh`), and `LedgerTests` fails on a file that is not one
dated entry and on a chronology no fold wrote. Three more files had that shape and take that cure
(#1489): a change declares its public API in `PublicAPI.Unshipped.<branch>.txt` beside each project,
the file `./scripts/public-api.sh update` writes, a change that grows or shrinks the served runtime,
however little, writes its own delta under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/` (#1922), and
one that moves the documents the dashboard sample serves past their budget writes its own under
`Budgets/documents/changes/` beside it (#2878), and a release folds all three. A fourth rewrote itself whenever a
cited line moved: a citation in the audits names the file and the code, never the line, and `DocsIndexTests` finds
the code.

The pictures in the root `README.md` are captures of the samples, and a picture is taken again when
the screen it shows changes. `assets/readme/captures.json` names the files each picture's screen is
written in, and `ReadmeCapturesTests` fails when one of them changes, naming the picture and its
target. In the same pull request as the change: take the picture again with
`./scripts/capture-readme.sh <target> compose`, look at it, and only then record the files as they
are with `EQ_UPDATE_README_CAPTURES=1` on that test. Recording alone makes the guard pass over a
picture of the old screen. A new picture gets its entry by hand, and the README writes it as a
Markdown image named by its path in the repository, `assets/readme/<file>`, which GitHub draws on
every branch. nuget.org, where the README is every package's readme, shows HTML as text and draws
nothing from a path, so a package's readme is written when it packs, with each picture at its
address under the release's tag (`WritePackageReadme`, in `Directory.Build.targets`).

### OpenSpec

Specs are versioned in the repository, under `openspec/`, with the project's context and the rules
for each artifact in `openspec/config.yaml`.

- Every change that creates or changes behaviour starts with a proposal (`/opsx:propose`) in the
  same pull request as the code, and is archived before the merge with
  `openspec archive <change> --yes`, which moves it under `openspec/changes/archive/` and writes its
  delta into the main specs in one step, so `openspec/specs` on `main` always matches the code on
  `main`. `/opsx:archive` walks through the same step by hand; its `mkdir` and `mv` go through the
  session's normal permissions, since a skill's `allowed-tools` pre-approves and forbids nothing.
- A capability gets its spec when a change first touches it, not before.
- The CLI is pinned by `tools/openspec/package-lock.json` and runs through `scripts/openspec.sh`,
  or as `openspec` in a session the hook prepared. CI's `openspec` job validates every change and
  spec with `openspec validate --all --strict`, through `scripts/check-openspec.sh`, which also
  fails when there is nothing to validate.
- Telemetry is off: `OPENSPEC_TELEMETRY=0`, set in `.claude/settings.json`, by the scripts and in CI.

### Sessions start from these rules

A session reads this section from `CLAUDE.md` or `AGENTS.md`, and `.claude/settings.json` registers
a `SessionStart` hook, `.claude/hooks/session-start.sh`, that prepares its environment. In every
session it puts the pinned OpenSpec CLI on PATH. In a cloud container (`CLAUDE_CODE_REMOTE=true`) it
also sets the git identity, turns signing off, installs the .NET SDK that `global.json` pins, and
starts Docker where the container allows it; on a laptop it leaves all of that as the owner set it
up. Every installer it downloads is pinned by version AND SHA-256 and refused on a mismatch, and npm
packages are pinned by the lockfile's integrity hashes. When a tool it is responsible for cannot be
set up, the person in the session sees a warning naming it, and the session still starts. CI's `session-start` job runs the hook the
way a fresh container would and asserts every promise (`scripts/check-session-start.sh`).
