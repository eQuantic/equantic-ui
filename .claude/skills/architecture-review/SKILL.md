---
name: architecture-review
description: Review the SDK's developer surface end to end, in one pass, before a stable release - which types are sealed or open, the interfaces, dependency registration, the fluent configuration in Program.cs, naming, contracts, patterns, layering, the surface outside C# and the surface classes - with two instruments that read the built assemblies and call the registrations, and write the report whose findings become the release's issues. Use only when a person asks for it, on the release coordinator's word that every delivery shaping a contract is on main, or before a major.
argument-hint: "[version, e.g. 1.0] [the review's feature issue, e.g. 2353]"
disable-model-invocation: true
---

The review settles the shape of everything an app touches before a release promises it. From 1.0 a contract member
leaves only in a major, after a deprecation window (CLAUDE.md, "NO MEMBER SURVIVES TO KEEP AN OLD SHAPE ALIVE"), so
every rough edge left in the developer surface on the day of the tag is a break paid for later or a shape kept for
years. The aim is a surface solid enough that heavy changes land in the inner layers, which no app compiles against,
and the layer an app touches rarely moves. The SDK must read as designed, not as accumulated.

This file is the order of the work. It restates no rule: what the surface must satisfy is `CLAUDE.md` (the product
principle, the vocabulary rule, the bar for a decision) and `docs/PRINCIPLES.md`, and where this file and those differ,
those win. A person's explicit instruction wins over this file: name the conflict in one line and do as asked.

The arguments are the version the review is for and the number of the review's feature issue: `$ARGUMENTS`. Below,
`<version>` is the first and `#<feature>` the second. If either is missing, ask for it before anything else. Check both
before they reach a command, a path or a branch name: the version must match `^[0-9]+(\.[0-9]+)*(-[0-9a-z.]+)?$`
(`1.0`, `2.0.0-preview.1`) and the feature must be a number. Refuse anything else, and say why.

## 1. Before starting

- **It runs once, over the whole surface, when the surface has stopped moving.** For a release, the coordinator of that
  release says when every delivery that shapes a contract is on `main`. A review read while lanes still change the
  surface reads shapes that are about to move, and its findings conflict with the lanes. If the person cannot say the
  surface has settled, ask before starting.
- **A trial round may run earlier, when the maintainer asks for one.** It reads the same surface the same way, and its
  report says at the top that it is a trial. It lists the lanes still open, and every finding whose types one of them
  moves says "waits for #N". Every Decision line says "proposed", and nothing is filed. The round that runs after the
  trigger reads the surface again and replaces the trial's text.
- **Who runs it.** Claude Fable 5.2 at extra-high effort (`xhigh`), in one session. The person starts the session with
  that model at that level: a session cannot read its own effort level, so it does not try. If the session runs another
  model, say so and ask whether to go on. Agents may read for it (section 5); the judgments are this session's alone, so
  the report reads as one design.
- **Where.** A worktree of its own, cut from `origin/main`, on a branch named `docs/architecture-review-<version>`, and
  the issue of the review's task In progress on the board (the Workflow section of `CLAUDE.md`). Until this skill is on
  `main`, cut the worktree from the skill's own branch, `docs/the-architecture-review-is-a-skill`, so the instruments
  below are in it.
- **It changes no code.** The review writes a report and opens issues. Every fix goes through a lane, one family per
  pull request, as any other delivery does.

## 2. Gather the surface

The review's own folder is `docs/architecture-review/<version>/`. The instruments' readings are written there and
committed beside the report, so the next review diffs them against its own.

1. **Build the solution in Release.** This machine is shared: every build goes through the host's lock, which waits
   in the order the waiters arrived and says so every minute, and the build leaves no compiler server or build node
   running. So does every run of the two instruments below: compiling a script is a build, and the inventory asks
   MSBuild about any project it does not find built. One lock per step: take it for one command, never hold it while
   waiting for another. The wait can be long, so run each step in the background or with the longest timeout the tool
   allows, and never read a wait as a failure.

   ```bash
   export MSBUILDDISABLENODEREUSE=1
   python3 scripts/one-build-at-a-time.py -- dotnet build eQuantic.UI.sln --configuration Release -p:UseSharedCompilation=false
   ```

2. **Take the surface inventory.**

   ```bash
   python3 scripts/one-build-at-a-time.py -- dotnet run scripts/surface-inventory.cs -p:UseSharedCompilation=false -- --configuration Release --out docs/architecture-review/<version>/inventory.md
   ```

   It reads the assemblies the build stamped `contract` (`Directory.Build.targets`, #899) and writes what the
   signatures do not say: the classes and records an app can derive from that declare nothing to override and that
   nothing here derives from; the types open on purpose, with what a subclass overrides or uses; the unsealed types no
   app can derive from, and why: no constructor of theirs is reachable (a record's copy constructor counts), or they
   carry an abstract member that is internal or private protected, which a subclass would have to implement; the
   interfaces, with how many classes and structs implement each, through a base included, and the interfaces that
   extend each; the properties an app may set after construction, with the attributes' named arguments, the DOM escape hatch
   and the setters interfaces declare apart; the static state an app can write; the async members without a
   `CancellationToken`; the tuples in public signatures; the extension methods by the type they extend; and per
   assembly the public types no sample, template or wiki page for app authors names. Add `--experimental` to read the
   native track too, which 1.0 does not promise (#324): review it, but file its findings after the release unless the
   person says otherwise. It fails, naming them, when a contract project was not built or is older than its sources, or
   when the wiki is not there.

3. **Take the registration probe.**

   ```bash
   python3 scripts/one-build-at-a-time.py -- dotnet run scripts/registration-probe.cs -p:UseSharedCompilation=false -- --configuration Release --out docs/architecture-review/<version>/registrations.md
   ```

   It calls every public extension method on `IServiceCollection` of the contract assemblies, `AddUI` alone and every
   other one after it, on the services of `WebApplication.CreateBuilder` in Development. It writes what one call adds,
   what a second call adds and removes, whether every service resolves, and whether an app's own registration made
   first is the one resolved. Every call, `Build()` and resolution has a timeout, so a hang is reported rather than
   waited out. The probe exits 1 when a contract project was not read, an extension was not called or failed, or a
   `Build()` or a resolution hung or threw.

4. **Diff against the last review.** When a review ran before, `git diff` its folder's two readings against this one's.
   What moved since is where to look first.

5. **The signatures.** The `PublicAPI.*.txt` files are the whole list of what an app reaches, and they are too long to
   read top to bottom: about 11,200 lines for the contract projects that are not icon packs, and about 44,900 for the
   twelve icon packs. Read them in this order:
   - the instrument's lists first, since each line there is a question already asked;
   - then one assembly at a time, its `PublicAPI.Shipped.txt`, its `PublicAPI.Unshipped.txt` and every per-change
     `PublicAPI.Unshipped.<change>.txt` beside it (#1489), where a `*REMOVED*` line cancels the shipped line it names;
     where the files and the instrument disagree, the instrument read the build;
   - the icon packs for their shape only: the class that holds the glyphs, how a glyph is declared, and what the pack
     says about its upstream.
6. **What an app writes outside C#.** `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`: every MSBuild
   property the SDKs define or read, every configuration section the source binds, every template parameter. Then the
   implicit usings each SDK adds, the `<Using Include>` items of `src/eQuantic.UI.Sdk/Sdk/Sdk.props` and
   `src/eQuantic.UI.Sdk.Native/Sdk/Sdk.props`.
7. **How an app is written.** The samples' `Program.cs` and pages (`samples/`), the templates
   (`src/eQuantic.UI.Templates`), and the wiki's pages for app authors: the surface as a developer meets it, in the order
   they meet it. The wiki is the clone beside the repository, `../equantic-ui.wiki`, or the checkout `EQ_WIKI_DIR`
   names, kept on master. Its English pages are at its root. The pages for app authors are those its `_Sidebar.md`
   lists under every section but "How it works", "Internals" and "Releases". The inventory reads the same pages and
   names them, so the report says what it read.
8. **What the SDK registers.** The probe's reading first. Then every `IServiceCollection` extension of a contract
   project (`AddUI` and its siblings), every `IEndpointRouteBuilder` and `IApplicationBuilder` one (`MapUI`, which
   maps the pages, the actions' endpoint and the uploads' and events' endpoints, in one call…), and every builder an app configures (`builder.Capabilities`, `builder.Entitlements`, the
   options classes): what each registers, with which lifetime, what an app may replace, and in which order the calls
   must come. The inventory's list of extension methods names them all.

## 3. Read how the others settled it

For every question of section 4 that the surface raises, read how Flutter settled the same question first, then Blazor
(the `dotnet/aspnetcore` repository, `src/Components`), then .NET MAUI. Flutter has no answer for some questions: it has
no dependency container, no middleware pipeline and no MSBuild. The Prior art line then says "Flutter: no equivalent",
and the reading goes to Blazor and MAUI.

`docs/PRIOR-ART.md` lists the documentation and the source files, by area and, in "The developer surface", by this
review's question. `docs/FLUTTER-PARITY.md` maps our components to Flutter's. Read their CODE, not only their
documentation: which of Flutter's classes are meant to be extended and how it says so (`@protected`,
`@mustCallSuper`, a final class), how ASP.NET Core registers a library's services (`TryAdd`, the Options pattern,
`IConfigureOptions`), how MAUI's `MauiAppBuilder` chains. Be inspired, never copy: their answer is evidence for ours,
written down beside it.

Read an upstream file through the GitHub API, `gh api "repos/<owner>/<repo>/contents/<path>" -H "Accept:
application/vnd.github.raw"`. Find a file with `gh search code "<a name in it>" --repo <owner>/<repo>` before reading
it: a guessed path answers 404. A sparse clone under `.tools/reference/` is for walking a whole subsystem (PRIOR-ART.md
says how).

## 4. The questions

Ask each question of every area, from the developer's side first: what does an app write, and what does it meet?

1. **Surface class.** Is each assembly in the right class: `contract` (what an app compiles against, and what the
   release promises), `tool` (what serves the SDK) or `experimental` (what the release does not promise yet)? A project
   is `contract` unless it says otherwise, so an assembly nobody decided about (a pack generated from an upstream, a
   vendor integration) is a finding. Ask this first: it decides what the other questions are asked of.
2. **Inheritance.** Which public classes is an app meant to derive from, and does each say so (abstract, a documented
   extension point, a protected member it is meant to use)? Every other class is `sealed`: sealing after the tag is a
   break, unsealing is not. Which `virtual` members are virtual on purpose, and which only because nobody decided?
   Which records can be derived from and should not be?
3. **Interfaces.** Where would an interface let an app or its tests replace a part: a service it calls, a store, a seam
   a realizer reads? Where does a public interface leak an implementation detail, or exist with one implementation
   and no reason to be replaced? Is each interface in the assembly an app already references for it? What happens to
   whoever implements it when it gains a member?
4. **Dependency registration.** Does every `Add…` extension register with `TryAdd`, so an app's own registration wins?
   Are lifetimes right (a singleton holding nothing per request, a scoped service never captured by a singleton)? Are
   options bound through the Options pattern and validated at start, the way ASP.NET Core's own libraries do? Can an
   app call an `Add…` twice without harm?
5. **The fluent configuration in `Program.cs`.** One shape across `builder.Capabilities`, `builder.Entitlements`,
   `AddUI(options => …)`, `MapUI()` and the rest: the same verbs for the same ideas (`Use…`, `Add…`, `Configure…`,
   `Map…`, `Require…`), the same return type for a chain, the same split between what is an option and what is a call,
   and nothing an app must call in an order the API does not enforce or say.
6. **Semantics and naming.** One word for one idea across the whole surface, and no target's word outside the escape
   hatch (`CLAUDE.md`, "The vocabulary speaks NO target's language"). Names that say what a member does, nullability
   annotations that say the truth, and no two members that do the same thing.
7. **Contracts.** A value that is a value is a record, and one with identity a class. Required data goes in the
   constructor, optional data in `init`, and a property an app may set after construction is one it is meant to change.
   Exceptions an app can catch by type, `CancellationToken` on every public async member, extension methods in the
   namespace an app already imports, and the vocabulary's enums append-only (`EnumValueAbiTests`).
8. **Patterns.** Where a known pattern (builder, strategy, composite, visitor, options, factory) is applied whole,
   applied halfway, or reinvented under another name. Composition first: a capability is a node that wraps any child,
   and a ready-made component takes the developer's own content through builders and slots (#1545).
9. **Layering.** What is public only so another assembly of ours can reach it, and belongs behind `InternalsVisibleTo`
   or in a `tool` assembly. What a contract assembly references that an app then has to carry.
10. **Is each public member read by anything?** A member that no code here, no sample, no template and no wiki page
    reads is a promise kept for nobody. Start from the inventory's last list, the types nobody names, then follow each
    member to its readers in `src/`, `samples/` and the wiki. One read only inside its own assembly belongs `internal`;
    one read only by another assembly of ours is question 9.
11. **The surface outside C#.** The MSBuild properties, the configuration sections, the template parameters and the
    implicit usings an app gets. One naming rule across them, nothing the SDK sets for itself pinned as an app's
    setting, and the usings a page needs to compile.
12. **What does a developer see when they get it wrong?** A call left out, calls in the wrong order, a route or a
    setting mistyped: a silent 404, a blank page, a setting ignored, or an exception or a diagnostic that names the fix.
    Try the mistakes the samples could make, and read what the probe reports.

## 5. The order of the work, and who reads

Work in this order, since each step decides what the next one reads:

1. the surface class of every assembly (question 1);
2. the registrations: the probe's reading and the extensions it called (questions 4, 5 and 12);
3. the interfaces, from the inventory's list and its setters (question 3);
4. each assembly in turn, by the inventory's lists, then its `PublicAPI` files (questions 2, 6, 7, 8, 9 and 10);
5. the surface outside C# (question 11).

Agents may read for the session. Each takes one assembly or one upstream question, with the paths to read, changes
nothing in the tree, and writes its notes to one file under the review's folder: `notes/<assembly>.md` or
`notes/<question>.md`. An `Explore` agent cannot write a file, so it returns its notes and the session writes them; a
`general-purpose` agent told to write only that file writes it itself. A note says what the code does and where, and
never whether we should do the same. The judgments stay with the session that writes the report.

## 6. The report

Write `docs/ARCHITECTURE-REVIEW-<version>.md`, and add its row to `docs/README.md`. It opens with what was read: the
commit, the instruments' counts, the assemblies, the wiki pages, and what the round did not read and owes. Then the lanes
still open, if any; a table of every finding, with its area, whether it breaks a contract, its points, its lane and its
state; what the review confirmed as it stands; and one section per finding:

```markdown
### AR-<n>. <the finding in one line>

- **Area:** the assembly and the types.
- **Today:** the shape as an app meets it, with a line of the code an app writes.
- **Proposed:** the shape it should take, with the same line written against it.
- **Why:** the question of section 4 it answers, and what it costs an app if it stays.
- **Evidence:** what was read (the file and the member) and what was measured (the inventory's list, the probe's table,
  a program kept under the review's folder), each said as read or as measured.
- **Prior art:** what Flutter does, then Blazor and MAUI, each with the file read; "no equivalent" where one has none.
- **Breaks a contract:** yes or no, and what an app upgrading has to change.
- **Lane:** none, or "waits for #N" when a delivery still open changes the types.
- **Points:** 1, 2, 3, 5, 8 or 13, on the board's scale; a finding bigger than 13 is split.
- **Decision:** "proposed" until it is filed; "Edgar's decision" when it needs his call; then "filed as #N", or
  "answered: why it stays as it is".
```

A finding the review is unsure of says so, and asks the person rather than guessing. A finding that needs Edgar's
decision (a rename across the surface, a type that changes kind, a surface class) says so in its Decision line, and is
filed only after he decides.

The report, the instruments' readings and the notes are under `docs/`, so `DocsIndexTests` reads them, and they must
pass it before the pull request opens:

- a path to a Markdown file of another repository, written in backticks, fails: write it as a link with the full URL;
- a citation of this repository's code names the file and the member (`UIExtensions.cs AddUI`), never a line:
  `File.cs:123` is refused beside a member, and counted against a baseline that may only fall without one;
- run it on the review's branch: `python3 scripts/one-build-at-a-time.py -- dotnet test tests/eQuantic.UI.Web.Tests
  --configuration Release --filter "FullyQualifiedName~DocsIndexTests"`.

## 7. File the findings

- **A finding that changes a contract** becomes an issue under the review's feature, #<feature>, in the release's
  milestone, created with `scripts/new-issue.py`, with its points. Group the findings one pull request would fix
  together (one family, one assembly) into one issue, so the lanes take them as families. The release is not tagged
  while one of them is open.
- **A finding that is a defect an app can meet** becomes an issue of type Bug, wherever in the layers it is. An
  open Bug holds the tag of a stable major (`scripts/check-known-defects.sh`, #2811).
- **Any other finding confined to the inner layers** becomes an issue after the release.
- **A finding answered as it stands** keeps its reason in the report and opens nothing.
- A trial round files nothing (section 1).
- Tell the release's coordinator which issues the review opened: they take the lanes first, ahead of anything that is
  not contract work.

## 8. Ship the report

The report goes through the Workflow like any change: a ledger entry under `docs/ledger/`, the pull request in English
closing the review's task, the author's own review before it opens. It carries the instruments' readings beside it in
`docs/architecture-review/<version>/`. It changes no behaviour, so it carries no OpenSpec change. Then run
`python3 scripts/roadmap.py` (the `roadmap` skill) so the board's forecast counts the new issues.
