# Tasks

## 1. The measurement

- [x] 1.1 Replay every two-parent merge of the wiki's history whose two sides changed an Upgrading page, with and without `merge=union`, in each conflict style, against what the person committed
- [x] 1.2 Apply the guard's rules to every union result, and sort what is left: the person's own text, blank lines, a line kept twice
- [x] 1.3 A scratch repository: the attribute read on a merge into master and on a branch cut before it, and on a rebase

## 2. The attribute and the checkout

- [x] 2.1 The wiki's `.gitattributes` marks `Upgrading.md` and `locale/*/Upgrading-*.md` `merge=union`, on the wiki branch named like this one
- [x] 2.2 `scripts/checkout-wiki.sh` configures its merge group's clone with `merge.conflictStyle diff3`
- [x] 2.3 Its self-test merges two branches that each add an entry, cut before the attribute, through a merge group, and reads the page word for word
- [x] 2.4 The self-test fails without the attribute and without the style (two mutants of the script)

## 3. The guard

- [x] 3.1 `UpgradingPage.Offences` names a release's heading twice, a subsection heading twice in one section, an opening bold line twice above its first subsection, a heading with text right above it, a list item under text that neither opens a list nor belongs to one, and releases out of order, skipping fenced code
- [x] 3.2 `WikiUpgradingPagesTests` reads every copy of Upgrading, checks the attribute on each, and merges two branches built from the real pages in both styles, two that each add the first entry of a release just opened, and two that each add the release's heading
- [x] 3.3 Each rule fails its case when it is removed, and the bold line keyed by its whole line misses an edit (six mutants), and fenced code is skipped, indented or in tildes, and the merge cases fail without the attribute or with it on the English page alone

## 4. The agreement

- [x] 4.1 The Workflow section of `CLAUDE.md` and `AGENTS.md`, `CONTRIBUTING.md` and the docs writer's instructions
- [x] 4.2 The ledger's entry, as a file of its own under `docs/ledger/`

## 5. The proof on the real thing

- [x] 5.1 The Web suite, the wiki guards and the checkout's self-test, with `EQ_WIKI_DIR` at the wiki branch
- [x] 5.2 The wiki branches of #2347 and #2405, which conflict on Upgrading today, merged with the attribute in a scratch clone: no conflict, both entries whole, the guard green
- [x] 5.3 The same two branches, which predate the attribute, through `scripts/checkout-wiki.sh` itself as a merge group's run, onto a copy of the wiki whose master holds it: merged, and the guards green on what it checked out; onto today's master the run fails, as it did
