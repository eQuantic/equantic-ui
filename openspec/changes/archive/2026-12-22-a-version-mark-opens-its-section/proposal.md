# Proposal

Closes #2619, a Bug under #2498.

## Why

The documentation site gives a whole section of a wiki page to the last version mark in it, wherever in
the section that mark sits, and tells a reader pinned to an older release that the section is not in
theirs. The working agreement says a mark goes on the line under its heading, and nothing held it there.
Sixty-three marks sat further down, in each of the five languages, on eighteen pages.

Two of those shapes told a reader something false:

- a section with more than one mark took the last one. The page on Photon documents `Canvas`, which
  ships since 0.2.0-preview.46, with a paragraph on a cancelled press, new in 0.3.0-preview.2, and the
  site said the whole of it is new in 0.3.0-preview.2;
- a mark above the one new part of a section covered the older text over it too. WriteOnceComponents
  documents what a component that throws leaves on the page, true since 0.2.0-preview.2, and the site
  said it is new in 0.2.0-preview.55, the release that contained a component that builds itself.

## What Changes

- `WikiMarkPlaceTests` reads every page of the wiki, in every language, and fails naming the page, the
  line and the heading of each mark that is not the first thing under its heading, and of each second
  mark in one section. A mark over a page's first section covers the page and may follow the page's own
  words. What a fence holds is an example.
- The wiki's pages follow it: a mark over text of one release moves up to its heading, and what a later
  release added to a section becomes a subsection of its own, with its own heading and mark, the older
  text left as it was. Home, under "For contributors", says where a mark goes and what the test refuses.
- The Workflow section of `CLAUDE.md` and `AGENTS.md` names the guard beside the rule.

For a developer who uses the SDK: the documentation of a release they are pinned to no longer calls an
older feature new. Nothing that ships changes (not eqc, the runtime, a realizer, a shell, an SDK or a
template), and neither the public surface nor the developer surface moves.

## Principles

- An instrument that fails beats one that warns: the rule was written, and sixty-three marks a language
  broke it without a word.
- One source for the rule: the guard reads the mark the site reads, the comment, whose words are the
  same in every language.
