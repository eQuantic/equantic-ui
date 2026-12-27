# working-agreement

## MODIFIED Requirements

### Requirement: A wiki page is written the way the documentation site reads it

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, how a wiki page is
written for the documentation site that `eQuantic/equantic-ui-web` builds from the wiki and one release
of the SDK:

- a section a release brings SHALL carry, on the line under its heading, the version mark of the release
  it ships in, which an italic summary SHALL NOT replace, and a change to what a section already
  documents SHALL be a subsection of its own under its own mark, leaving the older section's text and
  example as they were. A mark SHALL be the first thing under its heading and the only one in its section,
  since the site gives a section to the last mark in it, and `WikiMarkPlaceTests` SHALL read every page in
  every language and fail naming the page, the line and the heading of each mark that is not. A mark over
  a page's first section covers the page, and SHALL be the only one there;
- each release, once tagged, SHALL add its entry to the Changelog, which is written in English alone:
  `## <version>` above the previous release's, its date, its links to Upgrading and to its release page,
  and the summary it is published with, the first paragraph of its annotated tag's message after the
  version line, while Upgrading keeps what the release asks of an app's code;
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

#### Scenario: An italic summary in the mark's place

- **WHEN** a section opens with an italic line that summarises it and no `*Since …*` line with its
  `eq:since` comment, as Components' "A style of your own" sections for .73, .74 and .76 did
- **THEN** the section has no mark: the site shows it to a reader of any release, and compiles its
  example against the release the site is built from

#### Scenario: The same section under the mark of the release it ships in

- **WHEN** the section carries `*Since **0.2.0-preview.N***` with its `eq:since` comment, N later than
  the release the site is built from
- **THEN** the site skips its example until it is built from N, and compiles it from then on

#### Scenario: A documented behaviour changes

- **WHEN** a release changes what a section already documents, as 0.2.0-preview.78 changed an upload's
  refusal
- **THEN** the change is a subsection under the mark of that release, and a reader who pins an earlier
  release on the site reads the older text and example as they were

#### Scenario: A mark halfway down a section

- **WHEN** a section holds text and then a mark, as Photon's "Drawing your own pixels" held one for each of
  three releases
- **THEN** `WikiMarkPlaceTests` fails, naming the page, the mark's line, the section's heading and the line
  its text starts on, and naming a second mark in the section with the line of the first

#### Scenario: A mark that shares its line

- **WHEN** a mark stands at the end of a line of text under its heading, or on the heading's own line, which
  the site gives to the section before that heading
- **THEN** `WikiMarkPlaceTests` fails, naming the page, the line and the heading

#### Scenario: A mark over a page's first section

- **WHEN** a page carries its mark after its opening words and before its first section, as Uploads does
- **THEN** the mark covers the page, and `WikiMarkPlaceTests` passes

#### Scenario: A release writes Upgrading and no Changelog entry

- **WHEN** a release adds its `## To <version>` to Upgrading and, once tagged, no `## <version>` to the
  Changelog
- **THEN** the site's `ChangelogPageTests` fails once the site is built from that release, naming the
  missing entry
