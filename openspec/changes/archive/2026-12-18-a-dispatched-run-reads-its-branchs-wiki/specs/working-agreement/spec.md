## MODIFIED Requirements

### Requirement: A pull request's docs guards read its own wiki pages

CI SHALL check out the wiki for the documentation guards at the branch named exactly like the pull
request's head branch when the wiki has one and the pull request comes from this repository, at the
branch named exactly like the one a run was dispatched on when the wiki has one, and at the wiki's
default branch otherwise, a dispatch on a tag included. Each step that checks the wiki out SHALL pass
the run's event, its pull request's head repository and head branch, and its ref, and the checkout
SHALL decide the branch from them, where its self-test proves every case. In a merge queue's run, CI SHALL read the wiki's default branch
with the wiki branch of every pull request already merged whose branch still waits and whose name no
open pull request uses, and then of every pull request between the target branch's tip and the run's
head, the ones queued ahead of it that have not merged yet and then its own group's, merged onto it
in that order, leaving out a pull request from a fork. The range SHALL start at the target branch's
tip, never at the event's base, which is the queue commit of the entry ahead when that one has not
merged. The branch name SHALL be read as data and never interpolated into a command. A waiting
branch the default branch already holds SHALL merge as nothing. A waiting branch that leaves the
wiki between the listing of its branches and its fetch, as the step after a pull request lands
merges it into the default branch and deletes it, SHALL be read from the default branch fetched
again, which holds its pages, and the checkout SHALL go on. When the wiki's branches cannot be
listed, when the commits between the target branch and the run's head do not end with the pull
request its ref names, when a branch the wiki still has cannot be fetched, or when two of its wiki
branches conflict, the checkout SHALL fail and leave nothing behind, rather than read the default
branch.

#### Scenario: A pull request that carries its wiki pages

- **WHEN** the wiki has a branch named like the pull request's head branch
- **THEN** the guards read that branch's pages

#### Scenario: A run with no wiki branch of its own

- **WHEN** the wiki has no branch of that name, or the run is not a pull request, a merge group nor a
  run dispatched on a branch
- **THEN** the guards read the wiki's default branch

#### Scenario: A run dispatched on a pull request's branch

- **WHEN** a run of the workflow is dispatched on a branch, as a pull request that changes the Apple
  track asks for its macOS jobs, and the wiki has a branch of that name
- **THEN** the guards read that branch's pages, as the pull request's own run does

#### Scenario: A run dispatched on a tag

- **WHEN** a run is dispatched on a tag named like one of the wiki's branches
- **THEN** the guards read the wiki's default branch

#### Scenario: A step that does not pass the run's facts

- **WHEN** a step of the workflow that checks the wiki out does not pass one of the facts the branch is
  decided from
- **THEN** the checkout's self-test fails, naming the step and the fact

#### Scenario: A pull request from a fork

- **WHEN** a fork's pull request has a head branch named like one of the wiki's branches
- **THEN** the guards read the wiki's default branch, since that wiki branch belongs to another
  pull request

#### Scenario: A name that is only the tail of a branch

- **WHEN** the head branch is `some-change`, and the wiki has `fix/some-change` and no `some-change`
- **THEN** the guards read the wiki's default branch

#### Scenario: The wiki's branches cannot be listed

- **WHEN** listing the wiki's branches fails, though cloning it would work
- **THEN** the checkout fails and leaves no directory behind

#### Scenario: A branch name written to run

- **WHEN** the head branch's name holds `$(touch pwned)` and a backquoted command
- **THEN** nothing it names runs

#### Scenario: A merge group of two pull requests that carry pages

- **WHEN** a merge group puts two of this repository's pull requests on main, each with a wiki branch
- **THEN** the guards read the default branch with both branches merged onto it

#### Scenario: A pull request already on main whose wiki branch waits

- **WHEN** the queue merged a pull request whose wiki branch nobody has merged into master yet
- **THEN** the next group's guards read that branch's pages too

#### Scenario: An entry queued behind a pull request that has not merged

- **WHEN** a merge group's entry sits behind a pull request the queue has not merged yet, so the
  event's base is that pull request's queue commit
- **THEN** the guards read that pull request's pages too, and not those of an open pull request
  outside the queue

#### Scenario: A merge group with a fork's pull request

- **WHEN** a pull request in the group comes from a fork whose head branch is named like a wiki branch
- **THEN** that branch is not merged

#### Scenario: A merge group whose commits do not name its pull request

- **WHEN** the commits between the target branch and the run's head do not end with the pull
  request its ref names
- **THEN** the checkout fails and leaves no directory behind

#### Scenario: Two wiki branches that conflict

- **WHEN** two pull requests in the group change the same lines of a page
- **THEN** the checkout fails and leaves no directory behind

#### Scenario: A waiting branch master already holds

- **WHEN** a merged pull request's wiki branch has been merged into master and kept
- **THEN** its merge brings nothing, and the guards read master with the group's pages

#### Scenario: A waiting branch merged and deleted while the run checks the wiki out

- **WHEN** a merged pull request's wiki branch is listed, then merged into master and deleted before
  the run fetches it
- **THEN** the run fetches master again, the guards read that branch's pages from it, and the
  checkout goes on

#### Scenario: A branch the wiki still has that cannot be fetched

- **WHEN** the fetch of a wiki branch fails while the wiki still lists it
- **THEN** the checkout fails and leaves no directory behind
