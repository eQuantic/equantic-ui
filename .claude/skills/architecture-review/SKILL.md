---
name: architecture-review
description: Review the SDK's developer surface end to end, in one pass, before a stable release - which types are sealed or open, the interfaces, dependency registration, the fluent configuration in Program.cs, naming, contracts, patterns and layering - and write the report whose findings become the release's issues. Use only when a person asks for it, on the release coordinator's word that every delivery shaping a contract is on main, or before a major.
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

## 1. Before starting

- **It runs once, over the whole surface, when the surface has stopped moving.** For a release, the coordinator of that
  release says when every delivery that shapes a contract is on `main`. A review read while lanes still change the
  surface reads shapes that are about to move, and its findings conflict with the lanes. If the person cannot say the
  surface has settled, ask before starting.
- **Who runs it.** Claude Fable 5.2 at extra-high effort (`xhigh`), in one session. If this session runs another model,
  say so and ask whether to go on. Agents may READ for it (section 3); the judgments are this session's alone, so the
  report reads as one design.
- **Where.** A worktree of its own, cut from `origin/main`, on a branch named `docs/architecture-review-<version>`, and
  the issue of the review's task In progress on the board (the Workflow section of `CLAUDE.md`).
- **It changes no code.** The review writes a report and opens issues. Every fix goes through a lane, one family per
  pull request, as any other delivery does.

## 2. Gather the surface

1. **Build the solution in Release**, then take the instrument's reading of it:

   ```bash
   dotnet build --configuration Release
   ```

   ```bash
   dotnet run scripts/surface-inventory.cs -- --configuration Release
   ```

   It reads the assemblies the build stamped `contract` (`Directory.Build.targets`, #899) and prints what the
   signatures do not say: the classes and records an app may derive from that declare nothing to override and that
   nothing here derives from, the types open on purpose and their extension points, the interfaces and how many types
   implement each, the properties an app may set after construction, and the static fields it can write. Add
   `--experimental` to read the native track too, which 1.0 does not promise (#324): review it, but file its findings
   after the release unless the person says otherwise. The instrument fails, naming them, when a project was not built.
2. **The signatures.** Every contract project's `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`: the whole list of
   what an app reaches, abstract and virtual members marked.
3. **What an app writes outside C#.** `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`: every MSBuild
   property the SDKs define or read, every configuration section the source binds, every template parameter.
4. **How an app is written.** The samples' `Program.cs` and pages (`samples/`), the templates (`src/eQuantic.UI.Templates`),
   and the wiki's pages for app authors (`equantic-ui.wiki`, English): the surface as a developer meets it, in the
   order they meet it.
5. **What the SDK registers.** Every `IServiceCollection` extension of a contract project (`AddUI` and its siblings),
   every `IEndpointRouteBuilder` and `IApplicationBuilder` one (`MapUI`, `UseServerActions`…), and every builder an app
   configures (`builder.Capabilities`, `builder.Entitlements`, the options classes): what each registers, with which
   lifetime, what an app may replace, and in which order the calls must come.

## 3. Read how the others settled it

For every question of section 4 that the surface raises, read how Flutter settled the same question first, then Blazor
(the `dotnet/aspnetcore` repository, `src/Components`), then .NET MAUI. `docs/PRIOR-ART.md` lists the documentation and
the source files by area, `docs/FLUTTER-PARITY.md` maps our components to Flutter's. Read their CODE, not only their
documentation: which of Flutter's classes are meant to be extended and how it says so (`@protected`,
`@mustCallSuper`, a final class), how ASP.NET Core registers a library's services (`TryAdd`, the Options pattern,
`IConfigureOptions`), how MAUI's `MauiAppBuilder` chains. Be inspired, never copy: their answer is evidence for ours,
written down beside it.

An agent may read for you, with one narrow question and the paths to read (an `Explore` agent, or a `web-fetch` agent
for a page), and answers with what the code does and where. It never answers whether we should do the same.

## 4. The questions

Ask each question of every area, from the developer's side first: what does an app write, and what does it meet?

1. **Inheritance.** Which public classes is an app meant to derive from, and does each say so (abstract, a documented
   extension point, a protected member it is meant to use)? Every other class is `sealed`: sealing after the tag is a
   break, unsealing is not. Which `virtual` members are virtual on purpose, and which only because nobody decided?
   Which records can be derived from and should not be?
2. **Interfaces.** Where would an interface let an app or its tests replace a part: a service it calls, a store, a seam
   a realizer reads? Where does a public interface leak an implementation detail, or exist with one implementation
   and no reason to be replaced? Is each interface in the assembly an app already references for it?
3. **Dependency registration.** Does every `Add…` extension register with `TryAdd`, so an app's own registration wins?
   Are lifetimes right (a singleton holding nothing per request, a scoped service never captured by a singleton)? Are
   options bound through the Options pattern and validated at start, the way ASP.NET Core's own libraries do? Can an
   app call an `Add…` twice without harm?
4. **The fluent configuration in `Program.cs`.** One shape across `builder.Capabilities`, `builder.Entitlements`,
   `AddUI(options => …)`, `MapUI()` and the rest: the same verbs for the same ideas (`Use…`, `Add…`, `Configure…`,
   `Map…`, `Require…`), the same return type for a chain, the same split between what is an option and what is a call,
   and nothing an app must call in an order the API does not enforce or say.
5. **Semantics and naming.** One word for one idea across the whole surface, and no target's word outside the escape
   hatch (`CLAUDE.md`, "The vocabulary speaks NO target's language"). Names that say what a member does, nullability
   annotations that say the truth, and no two members that do the same thing.
6. **Contracts.** A value that is a value is a record, and one with identity a class. Required data goes in the
   constructor, optional data in `init`, and a property an app may set after construction is one it is meant to change.
   Exceptions an app can catch by type, `CancellationToken` on every public async member, extension methods in the
   namespace an app already imports, and the vocabulary's enums append-only (`EnumValueAbiTests`).
7. **Patterns.** Where a known pattern (builder, strategy, composite, visitor, options, factory) is applied whole,
   applied halfway, or reinvented under another name. Composition first: a capability is a node that wraps any child,
   and a ready-made component takes the developer's own content through builders and slots (#1545).
8. **Layering.** What is public only so another assembly of ours can reach it, and belongs behind `InternalsVisibleTo`
   or in a `tool` assembly. What a contract assembly references that an app then has to carry.

## 5. The report

Write `docs/ARCHITECTURE-REVIEW-<version>.md`, and add its row to `docs/README.md`. It opens with what was read (the
commit of `main`, the instrument's counts, the assemblies) and a table of every finding, then one section per finding:

```markdown
### AR-<n>. <the finding in one line>

- **Area:** the assembly and the types.
- **Today:** the shape as an app meets it, with a line of the code an app writes.
- **Proposed:** the shape it should take, with the same line written against it.
- **Why:** the question of section 4 it answers, and what it costs an app if it stays.
- **Prior art:** what Flutter does, then Blazor and MAUI, each with the file read.
- **Breaks a contract:** yes or no, and what an app upgrading has to change.
- **Decision:** filed as #N, or answered: why it stays as it is.
```

A finding the review is unsure of says so, and asks the person rather than guessing. A finding that needs Edgar's
decision (a rename across the surface, a type that changes kind) says so in its Decision line, and is filed only after
he decides.

## 6. File the findings

- **A finding that changes a contract** becomes an issue under the review's feature (for 1.0, #2353), in the release's
  milestone, created with `scripts/new-issue.py`, with its points. Group the findings one pull request would fix
  together (one family, one assembly) into one issue, so the lanes take them as families. The release is not tagged
  while one of them is open.
- **A finding confined to the inner layers** becomes an issue after the release.
- **A finding answered as it stands** keeps its reason in the report and opens nothing.
- Tell the release's coordinator which issues the review opened: they take the lanes first, ahead of anything that is
  not contract work.

## 7. Ship the report

The report goes through the Workflow like any change: a ledger entry under `docs/ledger/`, the pull request in English
closing the review's task, the author's own review before it opens. It changes no behaviour, so it carries no OpenSpec
change. Then run `python3 scripts/roadmap.py` (the `roadmap` skill) so the board's forecast counts the new issues.
