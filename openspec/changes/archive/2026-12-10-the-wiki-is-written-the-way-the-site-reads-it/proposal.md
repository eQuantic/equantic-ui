# Proposal

Closes #2181, a Task under #160 (Instruments that fail, not warn).

## Why

The wiki is also the documentation site, ui.equantic.tech, which `eQuantic/equantic-ui-web` builds from
the wiki and one release of the SDK. The site reads three things a page writes besides its prose. The
version marks pin each section to the release that brought it, so a reader who chooses an older release
in the version menu reads what that release had, and they tell the site's CI which C# examples the
release it compiles against already has: `DocsSnippetTests` compiles every example against that release,
except one under the mark of a later release. The Changelog's `## <version>` headings, under
`<!-- eq:releases -->`, are the releases the version menu offers, and `ChangelogPageTests` fails when the
release the site is built from has no entry. And `_Sidebar.md` is the site's navigation, in the order a
reader needs it, with a page no sidebar lists filed under "More".

The working agreement says a page changes with the behaviour, in every language, on a wiki branch named
like the pull request's. It says nothing about any of those three, so the sessions that write the wiki at
every release keep the shape they learned before the site read it. Between wiki commits `15884f4` and
`bc2ac38`:

- Components' "A style of your own for lists, cards and tables" (wiki `300d594`, shipped in
  0.2.0-preview.76) came with no mark, and the site, built from 0.2.0-preview.75, failed its snippet
  guard on it.
- Uploads' "Drawing your own" example and its policy paragraph were rewritten in place for
  0.2.0-preview.78's `UploadRefusal` (wiki `97d4a54`), with no mark: a reader who pins .77 reads an
  example .77 does not compile, and a site built from an older release fails on it.
- Components' "A style of your own" sections for the inputs (.73), the navigation (.74) and the lists,
  cards and tables (.76) each opened with an italic summary where the mark belongs.
- Upgrading gained its `To` entries for .76 to .80, and the Changelog none: it stops at .75. The release
  wiki branches (`chore/0.2.0-preview.76`, `chore/0.2.0-preview.80`) wrote Upgrading alone, which is what
  the paragraph of Version Management on a release's breaks tells a release to do.

## What Changes

- The Workflow's "Documentation and the ledger", the same text in `CLAUDE.md` and `AGENTS.md`, says how
  a page is written the way the site reads it:
  - what a release brings carries the version mark of the release it ships in, on the line under its
    heading, pointing at the wiki's Home ("For contributors") for the syntax and for how N is read from
    git; an italic summary does not stand in for it; a change to what a section already documents is a
    marked subsection of its own, and the older text and example stay as they were;
  - once a release is tagged, its entry goes into the Changelog, which is written in English alone, in
    the shape the page's entries share, with the summary the release is published with, the first
    paragraph of its annotated tag's message, while Upgrading keeps what the release asks of an app's
    code;
  - the sidebar follows the reader's journey, its sections named in order, and a new page goes into the
    section whose reader needs it, in all five sidebars; Home's "Where to start" is the core reading
    order;
  - a guide page says what the current release does: history goes to Upgrading and the Changelog, and a
    feature keeps the one mark of the release it arrived in.
- Version Management names the release's Changelog entry beside its Upgrading entry.
- The pull request template's documentation item names the mark and the Changelog, and
  `openspec/config.yaml` names the mark in the tasks' rule and the wiki's five languages and the site in
  its context.

The wiki's own missing marks and Changelog entries are fixed on the wiki, not in this change.

For a developer who uses the SDK: nothing changes in what they write or ship. The documentation site keeps
answering "does my release have this" truthfully, release after release.

No part of the SDK is reached: no project, no public surface, no developer surface. Principle 13 of
`docs/PRINCIPLES.md`, "breaking is free; hiding is not", reaches the documentation: a change to documented
behaviour leaves the older text readable for the release that had it, instead of rewriting it away.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `working-agreement`: a wiki page is written the way the documentation site reads it, its marks, its
  Changelog entry and its place in the sidebar, and both copies of the Workflow say how.
