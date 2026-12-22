# Spec Delta

## ADDED Requirements

### Requirement: A change to the framework reads what the company site says of it

The Workflow section of `CLAUDE.md` and `AGENTS.md` SHALL say, in both copies alike, that the company's site, equantic.tech, built from `eQuantic/equantic-web` and checked out at `../equantic-web`, describes the framework and shows code written against it. It SHALL also say that:

- a pull request that changes what the framework does, or what an app writes to use it, SHALL search that site's `src/` on its `origin/main` for what it changes;
- its body SHALL name either the site's pull request that corrects it, or say that the site says nothing it changes;
- a sentence the change makes false SHALL be corrected at once, in a pull request of the site opened beside this one;
- what the site can show only once the change is on nuget.org SHALL wait for the site's bump to that release, which follows every release in a pull request of the site's own.

Version Management SHALL name the site's bump as a step after a release. The pull request template SHALL carry the search as a checklist item.

#### Scenario: A session reads the agreement

- **WHEN** a session reads "Documentation and the ledger" in `CLAUDE.md` or in `AGENTS.md`
- **THEN** it finds the company site, where its repository sits, the search a pull request makes, and what waits for the site's bump

#### Scenario: One copy says the rule and the other does not

- **WHEN** a commit adds or changes the rule in one copy of the Workflow section only
- **THEN** `WorkflowSectionTests` fails, naming the first line that differs

#### Scenario: A change makes a sentence of the site false

- **WHEN** a pull request renames, replaces or withdraws what the site describes or shows
- **THEN** the search finds the sentence or the example on the site, and the site's pull request that corrects it is opened beside this one and named in this one's body

#### Scenario: A change the site says nothing of

- **WHEN** the search finds nothing the change alters on the site
- **THEN** the pull request's body says so, and no pull request of the site is opened

#### Scenario: A capability the site can show only after a release

- **WHEN** a pull request adds an API or a capability that the site's pinned release does not have
- **THEN** the site shows it in its bump to the release that ships it, and not before, because the site restores the SDK from nuget.org
