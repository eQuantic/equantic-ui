# Spec Delta

## ADDED Requirements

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
