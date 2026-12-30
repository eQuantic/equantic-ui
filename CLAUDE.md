# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Every rule that decides a design, each with the case it came from and the test that holds it, is in
[docs/PRINCIPLES.md](docs/PRINCIPLES.md), and how a change is proved is in
[docs/PROVING.md](docs/PROVING.md). GitHub Copilot reviews every pull request with the same rules,
from `.github/copilot-instructions.md` and `.github/instructions/`. This file states the main ones at
length; where the two differ, this file wins and the page is corrected.

## THE PRODUCT PRINCIPLE (read this first — it decides designs)

**A developer using eQuantic.UI never writes a line of Swift, an Xcode setting, an Android
manifest, a plist, JavaScript, HTML or CSS. Everything is C#, `appsettings`, and fluent
configuration in `Program.cs` — inside ordinary Microsoft .NET semantics.**

The SDK is **self-aware**: it resolves the platform's details itself, and the developer states
only simple, meaningful settings. Every design decision is measured against this, and a feature
that satisfies the requirement while making someone learn a platform artifact has NOT satisfied it.

What this rules out, concretely:

- A doc that says "add this key to your Info.plist" or "create an entitlements file". The SDK
  writes those from a C# declaration.
- A knob whose value is a platform incantation the developer must look up. If the SDK can derive
  it from something it already knows, it derives it.
- An escape hatch offered as the primary path. Escape hatches exist (`HtmlElement`, a raw key);
  they are the exception with a stated reason, never the answer to "how do I do X".

What it looks like when honored — the measured example: a framework-dependent .NET app signed with
the macOS hardened runtime **cannot launch** (library validation refuses Microsoft's own dylibs)
and needs the JIT entitlement for .NET's own JIT. The wrong design tells the developer to declare
both, and warns when they forget. The right one — the SDK knows whether the app is AOT and whether
hardening is on, so it declares them ITSELF, logs what it added, and leaves the developer declaring
only what their own code needs (`builder.Entitlements.RequireNetworkClient()`).

The existing idioms this principle produced, to imitate rather than reinvent:

- **Fluent on the builder** in `Program.cs` (`builder.Capabilities.UseCamera("why")`), read by a
  source generator into an assembly attribute, read by the build into the platform's file.
- **Typed C# everywhere a string would be a platform incantation** (`ColorToken`, `Space`,
  `TypeRole`, `PhotonEntitlements.AllowJit`).
- **`appsettings.json` + the standard configuration binder** for what varies per environment.
- **MSBuild properties in the csproj** for build-time facts, named like .NET's own
  (`EqSigningIdentity` beside `PublishAot`).

### The vocabulary speaks NO target's language

Never bring a target's nomenclature into a component — **unless the component IS the transcription
of that target's element**. The SDK needs a neutral idiom that works on web, desktop and mobile;
it was strongly inspired by Flutter, so when a name is missing, look there before inventing one
(`EdgeInsets`, `MainAxisAlignment`, `Positioned`, `Stack` all came from it).

Two questions settle every case. *Would this name exist if the web did not?* If no — *is this type
an HTML element?* If yes, the target's word IS the right word.

| correct | wrong, and why |
|---|---|
| `HtmlStyle.ZIndex`, `HtmlElement.Alt`, `DynamicElement.TagName` — the escape hatch transcribes the DOM on purpose | `Positioned.ZIndex` → `Layer`, `Image.Alt` → `Label` — abstract vocabulary borrowing a target's word |

The tell that a borrowed name is wrong is usually already in the tree: `CameraPreview.Alt` lowered
to `aria-label` and never to `alt`, and `KeyModifiers.Alt` — the KEY — carried the same word.

### Every component is composed, and takes the developer's content, builders and style

A complex component is built from the base ones by WRAPPING: a capability is a node around any
child (`Pressable`, `Draggable`, `Hoverable`, `ContextTarget`, `Sortable`), never a flag on one
component, and no realizer knows a component of the catalog
(`ARealizer_NeverReferencesTheLibraryItRealizes`), so each one is drawn from the vocabulary an app has. And every ready-made component goes further than
its selectors, as Flutter's do:

- **Content is a node.** Where a component draws what the developer gives it, the parameter is a
  `VisualNode`, named as Flutter names it: `child`, `leading`, `title`, `subtitle`, `trailing`,
  `content`, `actions`. A `string` converts to one, so `Button("Save")` still reads that way, and the
  component hands its content the type, colour and icon size it resolved (Flutter's `DefaultTextStyle`
  and `IconTheme`: the colour is `BoxStyle.Foreground`, the rest is #1577). `Label` is never content:
  in this vocabulary it is the accessible name, a string.
- **What a component repeats has a builder**: an option, a tab, a destination, a row or a cell is drawn
  by `<part>Builder`, a `Func<int, VisualNode>`, as `ListView`'s `itemBuilder` already is. A part with a
  name keeps the name as a string, because it is the part's accessible name, its typeahead key and the
  closed field's text, and the component draws the name when no builder is given.
- **The instance has a style**: `style:` takes the family's slot record (`ButtonTheme`, `InputTheme`…),
  laid over the theme's with its `Merge`, as `Markdown.Style` already is. The record IS the whole
  instance style: a look an instance needs and the record lacks is added to the record, where a theme
  can set it for a subtree too, never as a knob of one component.
- **All of it is a constructor parameter**, so the factory, which mirrors the constructor, reaches it.

`CatalogCustomizationTests` holds it: a member of the catalog that carries text, one that takes only a
glyph (an `Icons`, an `IconGlyph`, an `Icon` node or an `IconButton`, #2001) and a component with no
style of its own fail unless their family's file under
`tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/` lists them with a reason, and that list
only shrinks. The design, and why each rule beat its alternative, is #1546's OpenSpec change.

The component must also be DRAWN by its slot: `CatalogLookTests` draws the catalog under a theme and under the
same theme with every slot member moved, and fails on a look that does not move (a type role, a colour of the
foundation or a distance the component writes beside its slot), on a slot member that moves nothing and on a
component that draws no look, unless their family's file under
`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/` lists it with the slice that moves it or `kept:` and
why. That list only shrinks too (#2567, the first slice of #2452).

### What the developer's csproj says

`<Project Sdk="eQuantic.UI.Sdk">` and nothing else. No `PackageReference` — the SDK adds
Primitives, Components, Web, Server, Runtime, the Generators analyzer and the right embedded-bun
package itself. The developer writes one only to opt IN to something extra, an icon pack being the
usual case.

That is why the bun ships as per-OS, per-architecture packages (`eQuantic.UI.Runtime.Osx64`,
`.WinArm64`, …) selected by condition in `Sdk.props`: bundling is a build-time need the developer
never asked for, so they never install a toolchain, never learn which one, and never see it fail on
a machine of a different shape. A reference in that file is often a DELIVERY VEHICLE rather than a
code dependency — removing one because no code calls it breaks the consumer's restore, not our
build.

### The bar for a decision

Decisions here are **robust and durable**: the goal is to stabilise the SDK while keeping it ready
for new features, on strongly defined architectural lines, using the best of what .NET itself
offers. **The transpiler is the bar** — Strategy per construct, an IR with one writer per level,
coverage suites that enumerate by reflection against a baseline that may only shrink — and the
rest of the SDK is measured against it, not excused from it.

In practice: prefer the structural fix to the patch (declaring a build dependency beats warning
that it is missing); prefer the mechanism .NET already has to a home-grown one (a
`ProjectReference` with `ReferenceOutputAssembly=false` beats a `Condition="Exists(…)"` over the
solution's own output); and prefer an instrument that FAILS to one that warns — a pin that compares
and fails, regenerated behind an env var, never one that silently rewrites itself.

**Ask how Flutter solves it, then read how Flutter, Blazor and .NET MAUI built it.** A doubt starts
with the first question (`docs/PRINCIPLES.md` §6), answered concept by concept in
`docs/FLUTTER-PARITY.md`, our verdict on each Flutter concept measured against this tree. A
feature's design goes further: before it settles a mechanism it reads the three projects'
documentation AND their source, listed area by area in `docs/PRIOR-ART.md`, Flutter FIRST (its
answer weighs most; Blazor and MAUI come after it), and opens with a Prior art section saying what
each does, why, and what we do better or differently. Their solutions were tested exhaustively by
more apps than this SDK will see for years; their code is never copied, only the idea, written again
in this SDK's terms.

### NO MEMBER SURVIVES TO KEEP AN OLD SHAPE ALIVE

The SDK is in **preview**, and a preview version means exactly this: **a signature widens and the
old one GOES.** A breaking change is the cheapest thing here — cheaper than the member kept beside
the real one, cheaper than the doc explaining why that member exists, cheaper than the test pinning
it, and far cheaper than the reader who has to work out which of two shapes is the live one.

So: no compatibility constructor, no retained `Deconstruct`, no `[Obsolete]` forwarder, no property
that exists because widening a constructor would have been a break. Change the shape, fix every call
site, delete what the change replaced.

This rule is written down because the opposite one was, in code, and it taught two rounds of the
wrong lesson. `TypeStyle` gained a face and grew a seven-parameter constructor and a seven-output
`Deconstruct` to keep the shipped surface reachable, plus a test asserting they stayed. `SemanticNode`
then gained a live-region urgency and copied the repair — which cost a CS0121 ambiguity across every
six-argument call in the tree, and a paragraph explaining the trap. A third site (`UI.ProgressBar`)
carried twenty lines explaining why it could NOT offer the same repair. Three artefacts, all of them
serving a consumer nothing in this repository has: no project here compiles against a released
`eQuantic.UI.*` package — the VS Code extension is TypeScript. All three are gone.

The rule ENDS at the vocabulary's enums, and for a reason that is not compatibility: `SemanticRole`,
`NodeKind` and their siblings are append-only because C# bakes an enum constant into the CONSUMING
assembly's IL, so renumbering is silent rather than a break a compiler would report. That is a
correctness pin (`EnumValueAbiTests`), not a shape kept alive — a member is never deleted or moved
there, and nothing is kept beside anything.

**At 1.0 the rule inverts, and the version decides it, not someone's memory (#323).** It holds while
the version in `Directory.Build.props` carries a prerelease label. The day the label goes, the
compatibility promise starts, for the contract assemblies (Version Management names them): a member
leaves only in a major, after at least one minor carrying `[Obsolete(message, DiagnosticId = "EQO…",
UrlFormat = …)]` whose URL says what to write instead and whose message names the major it is
removed in, and the removal itself is made in
that major's preview, where this rule holds again. Three guards switch on the version by themselves:
the build of a contract project refuses a `*REMOVED*` line in any of its `PublicAPI.Unshipped` files at any
stable version but a major's first, `x.0.0`, where the removals ship
(`EqStableVersionRemovesNoContractMember`, `Directory.Build.targets`), `NoOldShapeSurvivesTests`
reads the source of every contract project and refuses an `[Obsolete]` that does not say all three, and `DeveloperSurfaceContractTests` refuses a
contract line leaving the developer surface. A second `Deconstruct` is refused at every version.

---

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

## Pipelines (a pilot, #1493)

A delivery in Claude Code can run through the `pipeline` skill (`.claude/skills/pipeline/SKILL.md`),
only when a person invokes it (`/pipeline`): it is being measured against the way we work today,
and no session takes it up by itself. It selects the pipeline of the change's kind, runs each stage
with the agent, model and effort the registry gives it (`.claude/agents/`), holds the gate and ships
as the Workflow above says. It restates none of these rules, and where it differs from this file,
this file wins.

`python3 .claude/skills/pipeline/board/board.py` serves a local, read-only board of every delivery in
flight, its stages, agents, tokens and time (`.claude/skills/pipeline/board/README.md`, #1524).

## Project Overview

**eQuantic.UI** is a Flutter-inspired component-based UI framework for .NET that compiles C# components directly to optimized JavaScript at build time (not WASM). It provides type-safe, HTML-native components with a small runtime (its gzip size is measured by the site's
build and not quoted here — it changes every release).

### Core Principles

1. **100% .NET** - Zero external runtime dependencies (Node.js, npm, etc.)
2. **Self-Contained** - ASP.NET Core serves and compiles everything
3. **Compiler-First** - C# → TypeScript → JavaScript (two-layer type checking)
4. **Performant** - Intelligent compilation (static vs dynamic), tree-shaking, code splitting

## Build Commands

```bash
# Build the entire solution
dotnet build

# Build in Release mode
dotnet build --configuration Release

# Run all tests (.NET)
dotnet test

# Run a specific test project
dotnet test tests/eQuantic.UI.Compiler.Tests

# Run a single test by name
dotnet test --filter "FullyQualifiedName~TestMethodName"

# Pack NuGet packages
dotnet pack --configuration Release --output nupkgs
```

### The SDK's own code is C# 15, on .NET 10 (#2018)

The SDK's own projects, the ones directly in `src/` and `tests/`, compile with `Microsoft.Net.Compilers.Toolset`
5.9.0, which restore brings (`Directory.Build.props`): nothing is installed, and `global.json`, the targets and CI
stay on .NET 10. `LangVersion` is `preview` because 5.9.0 does not know `15` yet (5.12.0, the .NET 11 compiler, does
not load on the .NET 10 SDK's MSBuild); when a .NET 10 SDK band or a toolset that loads there knows `15`, both move.
The samples, the templates and `tools/` keep the .NET SDK's own compiler and C# 14, as an app does, and the two
generators and the MSBuild tasks, which run inside an app's compiler or MSBuild, keep `latest`. A project that
declares a union or a closed type sets `<EqCSharp15Types>true</EqCSharp15Types>` and gets `IUnion`, `UnionAttribute`
and `IsClosedTypeAttribute` compiled in, internal (`src/Shared/CSharp15/`). Those shapes stay inside: the contract's
public surface is C# 14's, and `ContractSurfaceLanguageTests` fails on a union or a closed type an app could see in a
contract assembly: it reads every one from its `bin/`, knows them by the `eQuantic.Surface` each says, and fails naming
one that is not built. An IDE whose own Roslyn is older than 5.9 may underline the new syntax while the build passes.

### TypeScript Runtime (src/eQuantic.UI.Runtime)

The TypeScript runtime is built using **embedded Bun** (bundled in platform-specific runtime packages). Bun binaries are stored as `.zip` files, and every build unpacks the one it needs into the user's cache, in a folder named by the zip's SHA-256 (`ProgramArchive`, in `eQuantic.UI.Sdk.Tasks`): never beside the zip, where a package cache may be read-only (#364) and a source tree kept an older bun after its zip moved on (#932).

```bash
# Type-check (tsc) and test (vitest run) the runtime through the embedded Bun — no Node, any OS.
# The build unpacks the bun of the sibling package for this OS and architecture
# (src/eQuantic.UI.Runtime.<Os><Arch>/tools/bun/*.zip), and the target installs from bun.lock first.
# bun.lock is the authority. package-lock.json beside it is its mirror, the file Dependabot reads:
# a dependency moves in both in one change, and RuntimeLockfilesTests fails when they differ.
dotnet build src/eQuantic.UI.Runtime -t:TestRuntime

# That bun's path, for running it by hand:
#   bun=$(dotnet msbuild -restore src/eQuantic.UI.Runtime -t:ResolveEmbeddedBun -getProperty:_BunPath)
# Lint and format go through the same binary, from src/eQuantic.UI.Runtime:
#   <that bun> x eslint src --ext .ts
#   <that bun> x prettier --write "src/**/*.{ts,json}"
```

### Shader Toolchain (Photon / native track)

The Photon shaders have ONE normative source, `src/eQuantic.UI.Native.Engine/Shaders/Sdf.slang`.
The generated `Sdf.metal` / `Sdf.spv` / `Sdf.metallib` are **committed and never hand-edited** —
this script is their only writer:

```bash
./scripts/generate-shaders.sh
```

The toolchain resolves itself: the pinned `slangc` (2026.14.1) is taken from the local cache or
downloaded and SHA-256-verified on first use (`scripts/slang-toolchain.sh`), on macOS arm64, Linux
x86_64 and Windows x86_64 (Git for Windows' bash). Set `EQ_SLANGC` to override with your own build.
The Linux and Windows `slangc` write the same bytes, and number the vertex stage's two built-ins in the
other order from the Mac's, so `Sdf.spv` and `spirv/fullscreen_vertex.spv` come out with two ids swapped
and the same program (#2173): commit them only with a shader change. App developers never run this — they consume the committed
`.metallib`/`.spv`; only framework developers changing a shader do.

The `metallib` step additionally needs the Xcode Metal Toolchain
(`xcodebuild -downloadComponent MetalToolchain`); without it the script warns and leaves the
committed `metallib` untouched.

### Development Workflow (building the samples)

The samples build against the framework PROJECTS, never against packages. `Sdk.props` sees the source
tree beside it (`_EqSourceTree`, the SDK's own switch) and swaps every `PackageReference` for a `ProjectReference`;
`Sdk.targets` runs the `eqc` and `eqicon` the graph just built (`_EqSourceTree`). The two tools are
`ProjectReference` edges with `ReferenceOutputAssembly=false`, so a cold `dotnet build` orders them
itself — no bootstrap pack, no local feed, no cache step between an edit and the sample that shows it:

```bash
dotnet build samples/DefaultUIDashboard   # web; SharedLibrary is a web app over a class library; PhotonDesktop and WalletMobile are the native heads
```

`runtime.js` in a source-tree build is `src/eQuantic.UI.Server/wwwroot/runtime.js`, which the Server
project's `BundleRuntime` target writes with the embedded bun (from
`src/eQuantic.UI.Sdk/Resources/boot.ts`) before every build of the Server — part of the same graph,
since a sample references the Server. It is the one writer of the bundle (#335).

To validate a change through the REAL consumer path — packages, `global.json`, restore — pack a local
feed and consume it from an app; `dotnet msbuild -t:EqClearCache` clears every `equantic.*`
package from the NuGet cache between repacks. The recipe is the wiki's
[BuildFlow](https://github.com/equantic/equantic-ui/wiki/BuildFlow) page, "Consuming an unreleased
SDK from local packages". `artifacts/packages/` is part of neither flow: the Debug auto-pack that once
targeted it never ran and is gone.

## Architecture

### Project Structure

```
src/
├── eQuantic.UI.Primitives/     # Abstract visual vocabulary, tokens and the contract attributes (zero deps)
├── eQuantic.UI.Code/           # The code editing ENGINE: document, selection, history, languages, keymap —
│                               # write-once, transpiled into the runtime; realizers drive it only through
│                               # the vocabulary's ICodeSurfaceModel (docs/CODE-EDITOR-PLAN.md)
├── eQuantic.UI.Sheet/          # The spreadsheet ENGINE: document, selection, editing, fill, history, Excel's
│                               # keymap and TSV — write-once, transpiled into the runtime; realizers drive it
│                               # only through the vocabulary's ISheetSurfaceModel (#185)
├── eQuantic.UI.Components/     # WRITE-ONCE component library (authored against Primitives; realized per target)
├── eQuantic.UI.Charts/         # WRITE-ONCE chart library (BarChart…): runtime-provided like Components, colour from IAppTheme.Data
├── eQuantic.UI.Web/            # WEB REALIZER + the DOM escape hatch (HtmlElement, HtmlNode, ClassBuilder)
├── eQuantic.UI.Server/         # ASP.NET Core SSR, Server Actions, metadata and assets
├── eQuantic.UI.Compiler/       # Roslyn-based C# to JavaScript transpiler (the library)
├── eQuantic.Build/             # eqc — the transpiler CLI the SDK runs; ships as tools/net10.0/eqc.dll
├── eQuantic.UI.Generators/     # Source generator: the declarative factory surface for an app's own components
├── eQuantic.UI.Sdk/            # MSBuild SDK for web apps (Sdk.props, Sdk.targets, Resources/boot.ts)
├── eQuantic.UI.Runtime/        # TypeScript browser runtime's source and tests (reconciler, state, events); the Server bundles it
├── eQuantic.UI.Runtime.*/      # Embedded Bun, one package per OS+arch (Osx64, OsxArm64, Win64, WinArm64, Linux64, LinuxArm64)
├── eQuantic.UI.Native.*/       # PHOTON, the native track: Engine (+ .Metal/.Vulkan/.Reference backends),
│                               # Framework, Components, Hosting, Build (eqicon — vectors, app icons, manifests;
│                               # ships as tools/net10.0/eqicon.dll), Generators, and the shells —
│                               # Shell.Apple (shared Apple code), Shell.MacOS, Shell.iOS, Shell.Android,
│                               # Shell.Windows (Win32 + DirectWrite/Direct2D/WIC; Vulkan or the Reference backend)
├── eQuantic.UI.Sdk.Native/     # MSBuild SDK for Photon apps: picks the shell per TFM and, on desktop, per host OS
├── eQuantic.UI.Sdk.Tasks/      # The MSBuild tasks both SDKs ship (netstandard2.0, tools/netstandard2.0/): RunProgram
│                               # starts every program with a list of arguments and no shell; LinkDirectory
├── eQuantic.UI.Templates/      # dotnet new equantic-app / equantic-native
├── eQuantic.UI.Codegen/        # Writers for generated files (one CodeWriter, one writer per file type)
├── eQuantic.UI.Web.Build/      # Generators of the runtime's TypeScript twins (design system, enum unions, icons, SDK strings)
├── eQuantic.UI.Design/         # The design engine: a library (surface `tool`) an editor or a server composes
│                               # with AddDesignEngine(); every protocol method is an IDesignOperation
├── eQuantic.UI.Design.Host/    # eqdesign, the engine's stdio host, which the VS Code extension starts
├── eQuantic.UI.Design.Photon/  # eqphoton, the renderer the engine starts per native frame (packed inside it)
└── eQuantic.UI.<Pack>/         # Icon catalogs (Lucide, Heroicons, …), Charts.ChartJs/.ApexCharts, Gtm, Images, Lottie, Email, Material
```

### Package Architecture (Self-Contained Design)

eQuantic.UI follows a **self-contained package architecture** where each package manages its own artifacts:

**Key Packages:**

- **eQuantic.UI.Server** - Embeds the runtime it serves, and ships the same bytes at `tools/runtime/runtime.js` for the SDK to copy beside an app's modules (the tools that load them outside a server read that copy). `eQuantic.UI.Runtime` is the TypeScript's project and its proof; it publishes nothing (#335)
- **eQuantic.UI.Components** - Ships its own strings at `tools/strings/*.resx`, which every app's build writes into its culture catalogs. No source of the library ships: an app's build reads its types from the assembly, and the runtime's set carries its JavaScript (#2758)
- **eQuantic.UI.Sdk** - Orchestrates build, references other packages via `$(PkgeQuantic_UI_*)` NuGet properties, ships `eqc` and `eqicon` under `tools/net10.0/`

**Design Principles:**

1. ✅ Each package is self-contained (no embedding of other packages' artifacts)
2. ✅ SDK references packages via NuGet-generated `$(Pkg*)` properties
3. ✅ Reads whatever version NuGet resolved — the packages ship at ONE version and the SDK pins its siblings to its own, and an opt-in `eQuantic.UI.*` reference an app writes with no `Version` takes it too (another version is EQ4010)
4. ✅ No artifact duplication across packages
5. ✅ Clear interfaces between packages

**Example Resolution:**

```xml
<!-- Auto-generated by NuGet in obj/*.nuget.g.props — only for a PackageReference with GeneratePathProperty="true" -->
<PkgeQuantic_UI_Server>~/.nuget/packages/equantic.ui.server/<version></PkgeQuantic_UI_Server>
<PkgeQuantic_UI_Components>~/.nuget/packages/equantic.ui.components/<version></PkgeQuantic_UI_Components>

<!-- Used in Sdk.targets; beside a source tree no $(Pkg*) is set and the Server's wwwroot/ and the library's own folder are the fallback -->
<_RuntimeSourcePath>$(PkgeQuantic_UI_Server)/tools/runtime/runtime.js</_RuntimeSourcePath>
<_EqcLibraryStringsDir>$(PkgeQuantic_UI_Components)/tools/strings</_EqcLibraryStringsDir>
```

See [wiki/PackageArchitecture](https://github.com/equantic/equantic-ui/wiki/PackageArchitecture) for complete documentation.

### Build Pipeline

```
dotnet build
    ↓
MSBuild: EqCompile (BeforeTargets="Build")
    ↓
1. Roslyn parse of the app's own C#, bound to the assemblies csc compiles against, the component library's among them
2. Detect StatefulComponent/StatelessComponent classes
3. Generate TypeScript intermediate (.ts files)
4. Invoke embedded Bun for bundling
5. EqCopyRuntime: Copy the runtime's set (runtime.js, the modules it does not carry, their chunks and runtime.modules.json) from $(PkgeQuantic_UI_Server)/tools/runtime (or the Server project's own wwwroot/runtime/ beside a source tree)
6. Output: wwwroot/_equantic/
   ├─ runtime/ (the Server's set, byte for byte; runtime.js is its core)
   └─ *.js (compiled components)
```

A project the app references with a `ProjectReference`, directly or through another, reaches eqc as a
compilation of its own SOURCE: `Sdk.targets` writes `obj/…/equantic.projects.txt` from the references
MSBuild resolved (`--projects`), without the SDK's own projects and icon packs, hands which of them
references which from the graph restore wrote into the app's assets file (`--project-assets`: a
constant read from another project leaves no reference to it in the reader's assembly, #887), and
hands the app's assembly name as the project evaluates it (`--assembly-name`), which is the name a
library's `InternalsVisibleTo` names. Everything eqc is handed reaches it in a response file,
`obj/…/equantic.eqc.rsp`, one argument a line (#836), and the SDKs start eqc, as every other program,
with `RunProgram`, which hands a program a list of arguments with no shell (#841): a shell read each
value written into a command first, and `Cash$Flow` arrived as `Cash`. A type of one is a
module of the bundle when a written module imports it, and only then, so a class library shared by a
solution's apps works in a page and a Domain project costs what the pages use of it
(`openspec/specs/referenced-projects`, `samples/SharedLibrary`). A package that packs its sources with an
`EqSourceLibrary.marker` (`eQuantic.UI.Sheet.Formulas` is the first) reaches eqc the same way, as a compilation
of its sources the marker lists, and eqc asks a type's assembly, before its namespace, whether the runtime provides it.

### Compilation Strategy

**Static Shell** (build-time): Component structure, layout, styles, initial state, routing metadata
**Dynamic Logic** (client-side): Event handlers, state mutations, computed properties, lifecycle hooks
**Server Actions** (server-side): Database queries, business logic, authentication

### Compiler Components (eQuantic.UI.Compiler)

The Roslyn-based compiler READS C# with strategies and WRITES JavaScript from an IR:

1. **ComponentParser** (`Parser/ComponentParser.cs`) - Parses C# AST
2. **CSharpToJsConverter** (`CodeGen/CSharpToJsConverter.cs`) - Dispatches each node to a strategy
   and returns IR (`ConvertIr` / `ConvertStatementIr`); the string API (`ConvertExpression`) is the
   seam for consumers not yet on the IR
3. **Strategies** (`CodeGen/Strategies/`) - One per C# construct (`Expressions/`, `Statements/`,
   `Linq/`, `Types/`, `Primitives/`…). Statements ALWAYS build a `JsStatement`. Expressions that
   crossed over implement `IExpressionIrStrategy`; a text-returning `IConversionStrategy` is spliced
   as an OPAQUE node, byte-identical to what it always produced — the strangler boundary. New
   strategies are born on the IR: `tests/…/Coverage/ir-migration.baseline.txt` lists the text ones
   and may only shrink (regen `EQ_UPDATE_IR_BASELINE=1`)
4. **IR + writers** (`CodeGen/Ir/`) - `JsExpr` → `JsStatement` → `JsClassMember` → `JsClass` →
   `JsModule`, ONE writer per level. The writers own what a strategy must never hand-write:
   parentheses (precedence, associativity, the `??`-beside-`&&` rule JavaScript enforces), single
   evaluation (`JsTemplate` binds a part used twice; a plain name is inlined), statement layout
   (`JsLayout.Pretty`; `Compact` reproduces the old string world byte for byte), the one class
   layout rule, and imports (`JsImport` records, `JsModuleWriter`)
5. **TypeScriptEmitter** (`CodeGen/TypeScriptEmitter.cs`) - Decides WHAT a module contains —
   members, imports — and hands nodes to the builder; it assembles no text
6. **SourceMapGenerator** - V3 Source Maps for C# debugging in browser
7. **ValueFlow** (`CodeGen/Strategies/ValueFlow.cs`) - the dispatcher settles EVERY expression for
   the implicit conversion the BOUND tree (`IOperation`) wraps it in — char promotion, int→long —
   at every site C# applies it. A rule ValueFlow owns is removed from the syntax strategies (never
   both, or the value converts twice). It now owns TEXT (a value on its way into a concatenation or
   an interpolation hole) and decimal too; what it still hands back untouched is principled, not
   owed — no bound tree to read, no implicit conversion, or two chars compared, which stay chars.
   `docs/BOUND-TREE-PLAN.md` has the slices and what each one cost
8. **SemanticHelper** (`Services/SemanticHelper.cs`) - symbol-based decisions. The rule: name
   heuristics are legal ONLY where the model cannot be asked (`Knows()` false — no model, or a
   strategy-rewrote node); an in-tree call the model cannot bind is a build error (EQ2006), never
   a guessed translation.

The loop that drives all of it for an app is `Services/AppBuild.cs`: the project's compilation (and
one per referenced project), a module per type, the string catalogs and the bundle. Which files those
modules are is `Services/ModuleFiles.cs`'s: where modules import each other and hold a class with its
base, they are written so that the base is evaluated first whichever one a page names (#2915), and no
writer of a module decides an order. `eqc` reads its arguments and runs the loop, and a test runs the same loop over a solution written to disk
(`tests/eQuantic.UI.Compiler.Tests/ReferencedProjects`).

Output contracts: the component pins (`EQ_UPDATE_TRANSPILED=1`) and the conformance suite (both
sides executed) are the net. A layout change must be WHITESPACE-ONLY against the pins; a
translation change must execute identically on both sides.

**Supported C# Features:**
- Expressions: Arithmetic, Logical, Ternary, Null-coalescing (`??`)
- Fixed-width integers settle by RESULT type (`IntegerWidth`): every width wraps where C# wraps,
  int and long in the default context included (#1807), a `checked` context throws (read from the
  bound tree's `IsChecked` — the first IOperation use), and a constant C#'s compiler folded is left
  as written (`ArithmeticContext.ProvedInRange`). A `float` is a single wherever it is
  PRODUCED (`SinglePrecision`) — every `+ - * /`, increment and compound, an int past 2^24 on its
  way in, every float answer of the numeric table, a float constant, a hydrated value — because
  RyuJIT rounds each operation; it prints via `$eq.num.single`. What the BROWSER produces enters
  through the runtime, which rounds at every seam C# types `float` (`FloatSeamsTests` derives them).
  `char++` steps the code unit; enum arithmetic computes on the value
- Control Flow: `if`, `switch`, `for`, `foreach`, `while`
- Modern Patterns: Recursive, Property, Positional, Relational (C# 9-12); bare-type and
  positional arms test by `instanceof` (in-source classes/records included)
- C# 13: `params` collections, `System.Threading.Lock` (inert object), `\e`, dictionary-key
  initializers as computed keys (`[^i] =` in initializers is fenced, EQ2008)
- C# 14: null-conditional assignment (`a?.B = v`, guarded single-eval lowering), `field`-backed
  properties, extension members (blocks lower to statics; call sites follow), lambdas with `ref` and `out`
  parameters, `nameof(List<>)`; a `partial` type is one module, written from every declaration of it (#3287)
- C# 15 (preview; eqc parses with `LanguageVersion.Preview` — see `Services/ParseDefaults`):
  labeled `break`/`continue` (1:1 JS labels), collection-expression `with(...)` (capacity drops,
  comparers are EQ2007), `union` declarations (TS union alias module), `closed` hierarchies,
  extension indexers (`static item(receiver, …)`)
- User-defined operators on IN-SOURCE types: binary, unary (named by arity), compound, and
  implicit/explicit conversions — the twin carries them as static methods (`Money.opAdd`,
  `Money.fromInt`) and every site the bound tree shows calls them. A VOCABULARY type's conversion
  crosses the same way, to the static its runtime twin carries (`IconGlyph.fromIcons`). One whose
  hand-written twins take the operand as it is says so (`[ConversionPassesThrough]`, `SizeValue` from a
  number), and passes it through only into such a twin's construction, an argument of its constructor or
  a member its initializer or a `with` assigns: anywhere else it is called too (`SizeValue.fromFloat`,
  #2425). A type
  from outside the SDK (`Index`) passes its primitive through
- Resource Management: `using` statements and `using var`
- Exceptions: `try-catch-finally`
- LINQ: Direct conversion to JS equivalents
- Async/Await: `Task` → `Promise`

### Runtime Architecture (eQuantic.UI.Runtime)

```
src/
├── core/
│   ├── component.ts       # Component base class
│   ├── types.ts           # HtmlNode, EventHandler types
│   ├── server-actions.ts  # Server method invocation
│   └── service-provider.ts
├── dom/
│   ├── renderer.ts        # DOM rendering
│   └── reconciler.ts      # Virtual DOM diffing (keyed LIS algorithm)
├── state/                 # State management
└── utils/
    └── style-builder.ts   # CVA-inspired class utility
```

**Reconciler Features:**
- Type comparison (tag changes trigger full replacement)
- Attribute diffing (only modified attributes updated)
- Keyed identity (`key` prop preserves element state during moves)
- WeakMap-based event tracking (prevents memory leaks)
- Hydration support (attaches listeners to SSR-rendered HTML)

### Bundle Strategy

What a build actually writes under `wwwroot/_equantic/` (sizes are not quoted here: the served
runtime's is recorded as a base in `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime.json` and a
delta per change beside it, which the suite compares, and CI reports the page modules' on every pull
request):

1. **The runtime's set** — `runtime.js` is the CORE: what `boot.ts` reaches by static import (virtual DOM, events, state, the
   server-actions bridge, the lowering of the core's nodes, and the few transpiled twins a hand-written module of the core
   imports from their files, such as the element engine). The shared component library is not in it, and there is no barrel:
   every other twin of `[RuntimeProvided]` is a module of the same set that a page imports where it reaches it. The Server's
   `BundleRuntime` runs `eqc runtime-set`: ONE bun build with splitting, whose entries are the core, the dev runtime, one
   per unit the library's `modules.generated.json` names (a component type, or an engine assembly) and one per lowering owner; it writes
   `wwwroot/runtime/` and `runtime.modules.json` (each exported name's module, the core's closure, the set's hash). eqc
   reads the manifest (`--runtime-modules`): a name the core exports is imported from `@equantic/runtime`, an entry's from
   `@equantic/runtime/<Entry>.js`, a type the manifest lacks is EQ0003, so `using eQuantic.UI.Components` imports never emit a
   per-app copy. The server serves the set under `/_equantic/runtime/<set hash>/` (immutable, one URL per module, whatever
   the app's build) and the shell's import map names `@equantic/runtime` (the core) and the prefix `@equantic/runtime/`. The set is a BUILD OUTPUT: `BundleRuntime` writes
   `wwwroot/runtime/` from `Resources/boot.ts` before every build, and it is never committed — a
   committed copy lagged the runtime's source twice without anything noticing (#273). It carries no
   module of the runtime's `src/dev/`: the dev loop (the error overlay, the capture and replay of a
   page's fields around a hot reload) is `runtime.dev.js`, the same boot from `Resources/boot.dev.ts`,
   which the server names in the import map instead in Development and under hot reload (#1359)
2. **`<Component>.js`**, and a **`.js.map`** only where a developer is debugging — one module per
   page or component, flat. The map carries the C# it came from, so `EqSourceMaps` is `full`
   in Debug and `none` everywhere else (`external` writes one without the C# for an error reporter),
   its sources are named inside the project, and a publish never takes one (#352). `boot.ts` imports
   the page's module dynamically on navigation, so per-route lazy loading falls out of the module
   graph. eqc runs bun with `--splitting`, so what two or more modules share is a chunk named after
   one of them with a hash: `ChartsScreen-<hash>.js` in the dashboard sample holds the clock its
   two time screens share, not a second type of that name. There is no `pages/` folder
3. **modules.graph.json** — for each page and the layout, the app's modules it reaches by static import and the
   modules of the set behind them (bun's parse of each output, and the manifest's `imports`, the set's metafile). The
   server preloads the core's closure and that graph with one `<link rel="modulepreload">` each, with the page's nonce,
   after the import map, each by the URL the page then imports it by, so a first load fetches its graph in one round
   and each module once (#2196)
4. **hydration.json** — what a component carries that its assembly's hydration manifest cannot say: the members a base of
   another project declares, and every component of a project the source generator does not run in. eqc writes it from
   their source, the server reads it beside the manifest, and an app with no such component has none (#2958)
5. **strings/`<culture>`.json** — the culture catalogs, when the app has `.resx`
6. **icons/** — the app icon sizes, the tab's `favicon.ico` (answered at `/favicon.ico` too) and the web manifest, when an `AppIcon` is declared

The styles are not a file of the build: the server writes them. A page's atomic classes are written inline
(`<style id="eq-atomic">`), and the shell's frame, the theme's faces and its token sheet, the same for every
page, are one file per theme mode the head links, `/_equantic/shell/<hash>.css`, cached and compressed
(`ShellResources`, #2283). A base stylesheet was copied here until #335, and no page had ever linked it.

## Component Attributes

- `[Component]` - Marks a class as a UI component
- `[Page("/route")]` - Marks a component as a routable page
- `[ServerAction]` - Marks a method for server-side execution
- `[Authorize(Roles = "Admin")]` - RBAC authorization on server actions
- `[AllowAnonymous]` - Bypasses authorization

## One type per file, or the file says why not

A `.cs` file declares ONE top-level type, and takes its name. A second type riding behind the
first one's closing brace is invisible — to a reader who looks for it by file name, and to any tool
that moves code by member. `RealizedElement`, the web realizer's only output shape, lived at the
tail of a 2,666-line `WebRealizer.cs` and was DROPPED for one build when that file was split,
because the range check driving the split stopped at the last member of the class instead of at the
end of the file. The compiler caught it; the point is that it could go missing at all.

The exceptions are a LIST rather than a category, in
`tests/eQuantic.UI.Compiler.Tests/Coverage/one-type-per-file.baseline.txt`, which may ONLY SHRINK.
Each entry carries the count it was measured at and why the file is the unit: an interop header
transcribed in one place, a closed hierarchy whose cases ARE the type, one protocol's record set,
one vendor's options object — or the honest `not looked at yet`. A category the test waves through
("interop is exempt") hides a careless second type inside it; a named entry stays visible and stays
reducible, and the count is what stops a listed file quietly growing one more.

A new file gets no entry. Split it, or add the entry BY HAND with its reason — the regenerator
(`EQ_UPDATE_ONE_TYPE_BASELINE=1`) exists for a REMOVAL: it carries every reason across and never
writes the sentence that would justify a new one.

## One concept is written once, or the pair says why not

A change to a concept should find ONE place. Two files that carry the same six consecutive lines of code (blank
lines, comments and imports left out, and the names of locals compared by where they first appear) are a concept
written twice: the runtime's public entry listed every export its internal aggregator lists, a node's configuration
type copied the members of its wire shape one by one, and the sortable list and the drop zone each wrote the same pointer
carry and keyboard carry (#2198). Fixing it is making the two places ONE implementation that both use.

`NoRepeatedCodeTests` (`tests/eQuantic.UI.Web.Tests/Coverage/Repetition`) measures the runtime's hand-written TypeScript
and the C# the transpiled twins are written from, never the twins themselves, whose repetition is their C#'s. What the
tree still repeats is `repeated-code.baseline.txt`, one line per pair of files with the count of windows they share, and
it may only SHRINK: a pair that is new or has grown fails naming both places by file and line, and regenerating
(`EQ_UPDATE_REPEATED_CODE_BASELINE=1`) writes a removal and refuses a copy. A pair that is two things which happen to
read alike is added BY HAND with its reason, the way the one-type-per-file list is.

## Authoring: the declarative surface

Trees are written with FACTORIES, never `new`: `Column(gap: Space.S3, children: [ Text(…),
Button(…) ])`. The SDK puts `eQuantic.UI.Components.UI` in scope in every file, and a source
generator (`eQuantic.UI.Generators`, or `eQuantic.UI.Native.Generators` in a Photon app) writes the
same surface for the APP's own components, so a screen composes both identically.

- A factory is named EXACTLY like its type and mirrors a constructor parameter-for-parameter; no
  overloads (the twin is JavaScript). Containers take a trailing `children`.
- The generator mirrors the WIDEST constructor — the rule the emitter already applies to
  overloads — unless one is elected with `[UiFactory]`. Diagnostics: EQ3101 (two elected), EQ3102
  (two components share a name).
- A factory SHADOWS its type for types reached by `using` (the framework's, not the app's own):
  `Spacer.Fixed(34)` → use `Gap(34)`, `Badge.AsDot(v)` → `DotBadge(v)`. A conformance test fails
  naming any new one. An app's component that declares a static member gets a `global using` alias
  from the generator, so `ProductEditor.Toggled(…)` reads from any namespace (#1781), except where a
  file imports another type of its name, which the alias would capture.
- A factory class is a static class that holds no state, and eqc writes such a class as FUNCTIONS (#2196): one
  module per method, exporting `Class$method` (`UI$button`), and one per constant. A call imports the
  function it calls, so a page that writes `Button(…)` reaches `Button` and not the whole surface, in the
  SDK's `UI` and `ChartsUI`, the app's generated `AppUI` and any static class of the app's own or a
  referenced project's. A class with a static field, a property, an event, a static constructor or a type
  parameter keeps one class (`StaticFunctions`, decided by the symbol, whether it is source or a reference).
- eqc reads FILES, so generated sources must be on disk (`EmitCompilerGeneratedFiles`) and scoped
  to the configuration being built (`--generated`), or types arrive twice and resolve to neither.
  eqc takes that list from `ProjectCompilationHelper.GetCompilationUnits` and walks for nothing
  itself, and the SDK removes a generated file its generator stopped emitting after a compile that
  RAN, never after one that was skipped (#253).

## Component Types

1. **StatelessComponent** - Functional components depending only on props
2. **StatefulComponent** - Components with persistent internal state (`SetState`)
3. **HtmlElement** - Low-level primitives mapping to HTML tags

## Server Actions

Server Actions are C# methods invoked directly from browser via RPC:

```csharp
[Page("/todos")]
public class TodoList : StatefulComponent
{
    [ServerAction]
    public async Task<List<Todo>> LoadTodos()
    {
        using var db = new AppDbContext();
        return await db.Todos.ToListAsync();
    }
}
```

**Compiles to:**
```javascript
async loadTodos() {
    return await this._serverActions.invoke("MyApp.Pages.TodoList/LoadTodos", []);
}
```

**How long the browser waits:** 30 seconds, then the call is abandoned and the page's `await` throws.
A slow but bounded action states its own, read at build time as a constant and handed to the stub
(#1881); 0 or none keeps the 30, and a value below 0 or above 600 is EQ2017:

```csharp
[ServerAction(TimeoutSeconds = 120)]
public async Task<Report> BuildReport(int year) { ... }
// → invoke("MyApp.Pages.Reports/BuildReport", [year], { timeoutMs: 120000 })
```

**Security:**
- Only `[ServerAction]` methods are callable (whitelist)
- `[Authorize]` enforces RBAC before execution
- Payload size limits and type whitelisting

## Styling System

Styling is TYPED C#, CSS-free at the authoring level: components declare `BoxStyle`
values (colors as `ColorToken`, spacing via `Space`/`EdgeInsets`, type via `TypeRole`) and each
realizer turns them into its native form — deduplicated atomic CSS classes on the web, GPU paint
on Photon. Theming is providing a `Primitives.IAppTheme` (select it with `AddUI(...).UseTheme(...)`;
`MaterialTheme.FromSeed(...)` rebrands in one line). Variants (`Primitives.Variant`) resolve
through `IAppTheme.Colors(variant)`.

- **Escape hatch**: raw HTML/CSS via `HtmlElement`/`DynamicElement` and `ClassBuilder` — web-only,
  for pages that need hand-written markup. Any external CSS a consumer brings is their own build
  concern; the framework ships exactly one styling engine.

## Server Integration

```csharp
builder.Services.AddUI(options => {
    options.ScanAssembly(typeof(Program).Assembly)
           .ConfigureHtmlShell(shell => shell.Title = "App");
});

app.UseStaticFiles();
app.MapUI();  // SPA routing, and the endpoints the browser calls: the Server Actions, the uploads, the server events
```

`AddUI` may be called again by a library and builds one configuration; `MapUI` maps the Server Actions
after every middleware the app wrote, wherever it put `UseAuthentication` and `UseAuthorization`.

## SEO & Metadata

Components implement `IHandleMetadata` for dynamic SEO:

```csharp
public class BlogPostPage : StatelessComponent, IHandleMetadata
{
    public void ConfigureMetadata(SeoBuilder seo)
    {
        seo.Title("Blog Post Title")
           .Description("Summary...")
           .Canonical("https://example.com/post")
           .OpenGraph("type", "article");
    }
}
```

## Testing

- **.NET Tests**: xUnit with FluentAssertions (`tests/eQuantic.UI.Compiler.Tests`, `tests/eQuantic.UI.Server.Tests`)
- **TypeScript Tests**: Vitest (`src/eQuantic.UI.Runtime/src/**/*.spec.ts`), run with `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`

## Version Management

Global version is defined in `Directory.Build.props` — ONE line, which is the whole bump.

A release is: commit the bump as `🔧 chore: <version>`, then tag `v<version>` and push the tag —
the tag is what triggers publication to nuget.org. Never bump on your own initiative: choosing to
release is Edgar's call, and a version number in the tree that nobody released is worse than none.
(Do not quote the current version here; it changes every release and a stale number in the docs is
how a reader is misled — read `Directory.Build.props`.)
Once nuget.org restores the release, the company site, equantic.tech, moves to it in a pull request
of its own, with what the release lets it show (the Workflow's "Documentation and the ledger").

**A stable major waits for the architecture review (#2355).** Before the tag of a release that opens a
stable major line (1.0.0, then 2.0.0 and each major after it), the architecture review runs from
`.claude/skills/architecture-review`, once the release's coordinator says every delivery that shapes a
contract is on `main`. It files every contract finding as an issue under the review's feature, in the
release's milestone, and the tag waits while one of them is open. A minor of a stable line does not wait
for it.

**And it goes out with no known defect on what it promises (#2811).** Before that same tag, run

```bash
./scripts/check-known-defects.sh 1.0.0
```

It reads every open bug (an issue of type Bug, or one labelled `bug` with no type), whatever its milestone,
names each one that holds the release and fails while there is one. A bug nobody has read holds it too: on 2026-12-23, 88 bugs of the web and the
compiler were open outside the 1.0.0 milestone, and nothing would have said so on the day of the tag. Three
labels are the reasons a bug does not hold it: `native`, which only the native track meets, experimental in
1.0 (#324), `tooling`, which no app meets, and `known limitation`, which the owner accepted in words of
their own on the issue. No session puts that last label on its own judgment, and the release's notes name
every limitation it stands for. Both jobs of `ci.yml` that publish wait for the same script, and
`publish-release.yml` runs it before it logs in to nuget.org, so a tag pushed too early publishes nothing. A preview, a minor and a patch pass at once.

**What a release promises, and to which assembly (#899).** Every project that ships an assembly has
a surface class, derived in `Directory.Build.targets` from its name and written into the assembly as
`[assembly: AssemblyMetadata("eQuantic.Surface", …)]`:

- `contract`: what an app compiles against, and what the compatibility promise covers from 1.0. The
  vocabulary, the components, the charts, the web realizer, the server, the integrations and the
  icon packs, and every new project unless it says otherwise.
- `tool`: the SDK's own tools, `eQuantic.UI.Compiler`, `eQuantic.UI.Codegen` and `eQuantic.UI.Design`, the
  design engine. A package publishes them (the site's playground compiles C# through the compiler's, an
  editor or a server composes the design engine), and their surface serves the SDK's tools, so it is
  never promised and its removals are free at any version. The packages' descriptions say so.
  eqc, eqicon, eqphoton, the MSBuild tasks inside the SDKs and the two source generators ship inside
  packages without declaring an API, and each sets `_EqSurface` to `tool` itself. `scripts/check-package-surface.cs`,
  in CI's packaging job, reads every assembly of this repository in every package and fails on one
  with no class.
- `experimental`: the native track, `eQuantic.UI.Native.*`, which 1.0 does not promise yet (#324).
  Each assembly carries .NET's `[Experimental("EQX0001")]`, so a project that uses one fails until it
  says it means to, and the analyzer declares its API with the `[EQX0001]` prefix. An app built with
  `eQuantic.UI.Sdk.Native` chose the track by choosing the SDK, so the SDK suppresses the id and the
  app writes nothing. Inside this repository three projects use the track without its SDK on
  purpose, the native tests, eqicon and the Photon design host, and each says so in its own project
  file. Any other one that reaches a native assembly meets EQX0001, as an app's would.

The release notes split their breaks by the class: a contract break is the one an app meets.

**A publish that stops halfway is finished, never recut.** The tag's `publish-nuget` job pushes with
`scripts/publish-packages.sh`: it skips what nuget.org already lists, goes on to the next package
when a push fails, tries the failed ones again together after a wait, and fails at the end naming
what is still owed. When it
does fail for a reason outside the tree (nuget.org answering 500, a runner killed), do not bump, and
do not rerun the job: a rerun replays the workflow as it was at the tag, from the top of the list.
Run the `Publish a release` workflow by hand, with the tag run's id and the tag:

```bash
gh workflow run publish-release.yml -f run-id=<the tag's run> -f tag=v<version>
```

It publishes, from that run's own `nupkgs` artifact, every package nuget.org does not list yet (or
the ids given in `-f packages="…"`), then writes the release page from the tag's annotation, which
`release-github` could not do. Running it twice changes nothing. The loop is proven outside a
release by `scripts/check-publish-packages.sh`, which CI runs against a stub on every pull request
(#759).

**No key is stored (#1224).** Both workflows log in to nuget.org through trusted publishing: in
the `nuget` environment, `NuGet/login` exchanges the run's OIDC token for a key that lives an hour,
under a policy on nuget.org for each workflow file (owner `eQuantic`, packages `eQuantic.UI.*`).
A stored key expired under `0.2.0-preview.66` and every push met a 403. A login that is refused
means the policy and the workflow disagree, about the file's name, the environment or a package's
id, and the fix is on nuget.org's Trusted Publishing page, never a key in the secrets:
`check-publish-packages.sh` fails a pull request that brings one back.

**The release's list of BREAKS is not written from memory — the build already has it.** Every
project that ships an assembly declares its public surface in `PublicAPI.Shipped.txt`, and
`Microsoft.CodeAnalysis.PublicApiAnalyzers` fails the build of any change that is not declared:
RS0016 names a signature that appeared, RS0017 one that went. So the third step of a release, after
the bump and before the tag, is:

```bash
./scripts/public-api.sh ship
```

which folds every `PublicAPI.Unshipped*.txt` of each project, its own and each change's (#1489), into
its `Shipped.txt`, and removes the changes' files — an addition moves across, a `*REMOVED*` line
cancels the entry it names. THOSE `*REMOVED*` LINES ARE THE BREAKS, and
`git diff v<previous>..v<this> -- '**/PublicAPI.Shipped.txt'` is the whole change of surface,
retirements and additions together. Copy them into the annotated tag's message and the wiki's
[Upgrading](https://github.com/eQuantic/equantic-ui/wiki/Upgrading) page (both languages); write
the migration line from what an app upgrading actually met, because the analyzer says WHAT moved
and never what to write instead. A break missing from the notes is now a build that failed and was
made to pass without reading the diff — `./scripts/public-api.sh update` prints
"Read the diff before committing it — that IS the API review" for exactly that reason.

**And the release's entry in the Changelog.** Once the tag is pushed, `## <version>` goes at the top
of the wiki's [Changelog](https://github.com/eQuantic/equantic-ui/wiki/Changelog), which is written
in English alone, beside the release's `## To <version>` in Upgrading: its date, the links to its
Upgrading entry and its release page, and the summary it is published with, the first paragraph of
the annotated tag's message after its version line. Upgrading says what the release asks of an
app's code and the Changelog what it brought, and the documentation site's tests fail without the
entry once the site is built from that release: the releases from .76 to .80 wrote Upgrading alone
(#2181). The Workflow's "Documentation and the ledger" shows the entry's shape.

The analyzer holds C# signatures and nothing else, and the product principle puts the rest of what an
app writes in its csproj, its appsettings and its `dotnet new` line. That surface is
`tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt` — every `Eq…`/`Eqc…` property
and item metadata the two SDKs define or read, every configuration section the source binds (all under
the root `Eq`), every template parameter and choice — pinned by `DeveloperSurfaceContractTests` and regenerated with
`EQ_UPDATE_DEVELOPER_SURFACE=1`. A line that leaves it is a break an app meets as a setting silently
ignored, so it goes in the notes beside the `*REMOVED*` lines: `git diff v<previous>..v<this> --
tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt` is the rest of the change of surface.

**The same step folds the ledger.** An event since the last release is a file of its own under
`docs/ledger/` (the Workflow section says why), and the release is the chronology's one writer:

```bash
./scripts/fold-ledger.sh
```

writes every waiting entry into the chronology of `docs/LEDGER.md`, in order of date, removes its
file and records the chronology in `docs/ledger/folded.json`. It writes nothing when one file is
not an entry. The line that says the release happened is an event like another: a file, written
after the tag, that the next release folds.

**And the served runtime's budget.** A change that grows or shrinks the served runtime, however little,
writes a delta of its own under `tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`, the bytes it moved it by
against the commit it is measured from and what they bought (#1489, #1922), and the release folds them into
the base in the same commit, writing each as a row of `docs/SERVED-RUNTIME-GROWTH.md`:

```bash
./scripts/fold-runtime-budget.sh
```

prints each delta with what it bought, for the notes, writes the sum into `served-runtime.json` and
removes the deltas. It writes nothing when one file is not a delta.

**And the documents'.** The size of each document the dashboard sample serves is a record per route under
`tests/eQuantic.UI.Server.Tests/Budgets/documents/`, and a page more than 1% over its budget, or more than 5% under
it, fails. A change that moves one that far writes one delta there, `changes/<branch>.json`, and no record: the bytes
every page moved by, the pages that moved by something else and what the bytes bought (#2878). Recording it
(`EQ_UPDATE_DOCUMENT_BUDGET=1` with `EQ_DOCUMENT_BOUGHT`, on `DocumentBudgetTests`) builds the commit the change starts
from and serves its pages too, which takes a few minutes. The release folds the deltas into the records in the same
commit:

```bash
./scripts/fold-document-budget.sh
```

prints each delta with what it bought and removes it. It writes nothing when one file is not a delta.

## Compiler Boundaries (Server vs Client)

**Client code** is what crosses to the browser: every member of a component its twin holds, stateful
and stateless alike, and every class, record and static class a page's module reaches.
- Allowed: UI Logic, State Management, `System.Linq`, Basic Types
- Forbidden: `System.IO`, `System.Net.Http` (direct) and sockets, OS threading and locking, processes,
  native interop, `System.Reflection.Emit`, direct database access (EQ2102–EQ2107, EQ2112), a type or
  member the build keeps on the server, the app's own `[ServerOnly]` types included (EQ2010), blocking
  `.Wait()`
- Bridge: Data fetching MUST use `[ServerAction]`. A Server Action's body, a `[ServerOnly]` member of
  any type and a `[ServerOnly]` class never cross, so they may use all of the above

**The compiler refuses these where it writes the code that crosses, before any JS is written for the
module, and reads nothing that stays on the server (#816, #823).**
