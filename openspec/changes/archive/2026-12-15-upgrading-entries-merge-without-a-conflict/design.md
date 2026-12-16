# Design

## Prior art

Flutter, Blazor and .NET MAUI have no part to ask about: this is how the repository keeps its own
documentation, not something an app builds. The prior art is how projects keep a changelog that many
open changes write at once.

- **A fragment per change, folded at a release.** towncrier keeps one file per change in a folder
  and writes them into the changelog when a release is cut, and changesets does the same with a
  `.changeset/` folder. This repository's ledger took that shape in #892: an event is a file under
  `docs/ledger/`, and `./scripts/fold-ledger.sh` folds the files at a release. Two changes never
  write at one place, on any host, GitHub's merge included.
- **git's union driver.** `gitattributes(5)` describes `merge=union` as a three-way merge that takes
  the lines of both sides instead of leaving conflict markers, and warns that the result should be
  verified. It is read wherever git merges, and nowhere else: GitHub's merge reads no attribute
  (measured in #892).

## Context

See proposal.md. An Upgrading entry is two blocks: a bullet in the release's "What got simpler"
list, and a `###` section in the release's section, with its migration. Every pull request writes
both at the end of the same release's list and section, in English and in Portuguese.

## Goals / Non-Goals

**Goals:**

- Two wiki branches that each add an entry under the same release merge without a conflict, through
  a session's `git merge` and through the queue's checkout, each entry whole, but for the first two
  entries of a release just opened (see Risks).
- What a union gets wrong fails a guard, instead of standing on the wiki and the site.

**Non-Goals:**

- An entry written under a release that ships without its pull request. The entry then stands in the
  released version's section, and a person had to move it to the next one. This happens with or
  without a union: when the merge does not conflict, nobody looks, and the version marks guard
  catches only the entries that carry a mark. It is #2417.
- The other wiki pages. They change by section, where two pull requests rarely write at one place.

## Decisions

### The union driver, not a file per entry

A file per entry is the structural fix, and the wiki would pay more for it than the ledger did. Every
`.md` file of the wiki is a page, on GitHub and on the documentation site, which files a page no
sidebar lists under "More", so the fragments would need another extension and their own reader. The
guards that read Upgrading (the version marks, the compiled claims, the vocabulary, the conflict
markers) read pages, and each would have to read the fragments too. And the page would not show a
pending entry until a release folded it.

The union driver costs one file in the wiki, and nothing merges the wiki on GitHub, where it would
not be read. What decided it is a replay of the wiki's own history: every two-parent merge whose two
sides both changed an Upgrading page, merged again with `git merge-tree` with and without the
attribute, in each conflict style, and compared with what the person committed.

A merge counts once for each page it conflicted on.

| | page merges |
|---|---|
| Both sides changed an Upgrading page | 256 |
| ...and git, without the attribute, conflicted | 164 |
| ...of which neither side moved a release's heading | 96 |

Over those 96, within one release, with the guard below applied to what the union wrote (the wiki
as it stood on 2026-12-15, before this change):

| Union, conflict style | what the person wrote, entries perhaps in another order | the guard names it | blank lines only | the person wrote text while resolving |
|---|---|---|---|---|
| `diff3` | 76 | 9 | 5 | 6 |
| default (`merge`) | 21 | 72 | 0 | 3 |

Under `diff3` the guard names the nine where both sides had edited one line, the older
single-paragraph "What got simpler" or a `###` heading, and the union kept both versions. In five
the blank lines differ and nothing else, two of them because the person's own resolution kept "What
got simpler" twice, which the guard would have refused. In six the person added or translated text
while resolving, which no driver writes. No union result was wrong without the guard naming it. In
the default style the guard names 72: eleven where a line was kept twice, and the 61 that lost a
blank line. Across a release (68 page merges, where a heading moved) the union is wrong as often as
not, which is the non-goal above.

### The `diff3` style, and the guard for the default one

In git's default conflict style, a merge refines a conflict: lines both sides share at its edges
are written once. Two entries appended at one place both start or end with a blank line, so the union
writes that line once and the second entry's heading meets the first one's last line, which is what
61 of the 96 did. In the `diff3` style git does not refine (it caps the merge at its eager
level), and each side is kept whole. The queue's checkout configures its clone so. The working
agreement says to merge and rebase the wiki with `-c merge.conflictStyle=diff3`, and a merge that
forgets it leaves a heading with text right above it, which the guard names.

### The guard reads what nobody writes

`UpgradingPage.Offences` reads a page line by line, skipping fenced code, and names:

- a `##` heading seen before, which is two branches each adding the next release's heading;
- a `###` heading seen before in the same release's section, or an opening bold line
  (`**What got simpler.**`) seen before above the section's first `###`, where the release says
  what it brought: a line both branches edited, kept twice. Below it, a bold opening such as
  `**Nothing breaks.**` belongs to its entry, and two entries of one release may each have one;
- a heading with text right above it, the default style's trace;
- a list item under a line of text that neither introduces a list (a line ending in a colon, or
  "What got simpler." alone) nor belongs to one, which is the first two entries of a release just
  opened (see Risks);
- a release older than or equal to the one above it, since the releases go newest first.

The pages on master today hold none of them, so the guard starts green and only a merge can redden
it.

## Risks / Trade-offs

- A branch cut before the attribute reached master conflicts once more when it merges master,
  because git reads the attribute from the branch's own working tree. A merge into master, as the
  queue's checkout does, reads master's.
- Two branches that each add the next release's heading still need a person, after a release: the
  union keeps the heading twice, and the guard says so. Before, the merge conflicted.
- The first two entries of a release just opened also need one. While the release's list of what got
  simpler is empty, an entry's bullet and its section are written at one place, so the union keeps the
  first entry's two blocks before the second's, and the second bullet stands under the first entry's
  text. The guard names it. Once the release holds one entry, the two places are apart.
- An edit both branches make to the same prose line, other than a heading or the release's opening
  bold line, is kept twice without a word. The replay found none within a release.
