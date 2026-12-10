# Spec Delta

## ADDED Requirements

### Requirement: A wiki page is written the way the documentation site reads it

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, how a wiki page is
written for the documentation site that `eQuantic/equantic-ui-web` builds from the wiki and one release
of the SDK:

- a section a release brings SHALL carry, on the line under its heading, the version mark of the release
  it ships in, and a change to what a section already documents SHALL be a subsection of its own under
  its own mark, leaving the older section's text and example as they were;
- each release SHALL add its entry to the Changelog, `## <version>` at the top, in every language the
  page is written in, linking the sections that tell it, while Upgrading keeps what the release asks of
  an app's code;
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

#### Scenario: The same section under the mark of the release it ships in

- **WHEN** the section carries `*Since **0.2.0-preview.N***` with its `eq:since` comment, N later than
  the release the site is built from
- **THEN** the site skips its example until it is built from N, and compiles it from then on

#### Scenario: A documented behaviour changes

- **WHEN** a release changes what a section already documents, as 0.2.0-preview.78 changed an upload's
  refusal
- **THEN** the change is a subsection under the mark of that release, and a reader who pins an earlier
  release on the site reads the older text and example as they were

#### Scenario: A release writes Upgrading and no Changelog entry

- **WHEN** a release's wiki branch adds its `## To <version>` to Upgrading and no `## <version>` to the
  Changelog
- **THEN** the site's `ChangelogPageTests` fails once the site is built from that release, naming the
  missing entry
