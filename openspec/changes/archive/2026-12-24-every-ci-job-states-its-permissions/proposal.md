# Proposal

Closes #2855, a Task.

## Why

Eight jobs of `.github/workflows/ci.yml` stated no `permissions`: `commit-messages`, `test-runtime`, `package-extension`,
`build-platform-runtimes`, `test`, `aot-windows`, `benchmark-harness` and `gate-templates`. Such a job's token may do what
the repository's settings say, which no review reads and which reach every one of those jobs at once when they change.
CodeQL reported each of them, and nothing in the tree stopped a ninth.

## What Changes

- Each of the eight states what it needs, read in its steps and in the scripts they call. Seven read the tree
  (`contents: read`), and `test` reads the pull requests of a merge group too, whose wiki branches
  `scripts/checkout-wiki.sh` merges (`pull-requests: read`), as the Mac's half of the same job already stated.
  `gate-templates` checks nothing out and installs from the run's own artifacts, so it has none (`{}`).
- `WorkflowPermissionsTests` reads every workflow and names a job whose permissions neither it nor its workflow states. The
  shorthands `write-all` and `read-all` state none: they give every scope at once, as the repository's default does.

An artifact and a package cache use the run's own token, so neither needs a permission.

## Prior art

Most workflows of `flutter/flutter`, `dotnet/aspnetcore` and `dotnet/maui` state them at the top of the file, and a job
that needs more states its own. The files of many jobs state them at the top and again on most jobs. Here one file holds
jobs that publish beside many that only read, so each job states its own, as the rest of this file did already, and the
guard accepts both.

## Capabilities

### Modified Capabilities

- `working-agreement`: a workflow's job says what its token may do.

## Impact

Nothing an app sees. A pull request's own run does not take the merge queue's half of `test`, so that half is proved by the
queue's run.
