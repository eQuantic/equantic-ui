# Proposal

Closes #2615, a Task under #160 (Instruments that fail, not warn).

## Why

`./scripts/public-api.sh update` built every project that declares an API, one after another, with `-t:Rebuild`, twice a
round (once for each diagnostic) and at least two rounds. `-t:Rebuild` cleans and builds a project's references too, so
one sweep of the 45 projects is 209 project builds and one `update` is at least 836, for a change to one project. It
holds the host's build lock all along: on 2026-12-21, 19 builds of other sessions waited behind one.

## What Changes

- **`update` reads the projects the change touched**: those with a changed file in their folder, against where the branch
  left main, committed or not, and those that link one from another folder. A changed file every project imports (the
  root's `Directory.*`, `.editorconfig`, `global.json`, `nuget.config`) widens it to every project, and so does
  `update --all`. It prints which projects it read.
- **One build a round gives both diagnostics.** The projects read are built together through a solution filter, each once,
  and only they are compiled again: MSBuild's own `CustomAdditionalCompileInputs` runs a project's compile without
  cleaning what it references.
- **A project whose surface moved no longer hides the ones that reference it.** RS0016 and RS0017 are warnings in the
  projects that build reads, so it goes on to the rest. Every other build says them as errors.
- **A run that stops leaves nothing unsaid**: the projects it read are marked as changed, so their next build compiles
  again and fails on what is undeclared.

For a developer using the SDK nothing changes. A contributor who changes a public signature waits for the projects of the
change, and not for all of them.

## What it does not read, and what does

A project's surface can move with no file of its own changed: a type it exposes moves to another namespace that both
projects import. That project is outside the change, so `update` does not read it, and it fails its own next build and
CI's with RS0016, as it did before anyone ran `update`. `update --all` declares it.

## Capabilities

### Modified Capabilities

- `working-agreement`: "A change declares its public API in a file of its own" says which projects `update` reads.

## Impact

`scripts/public-api.sh`, one item and two properties in `Directory.Build.targets` that act only when the script asks, and
`scripts/check-release-folds.sh`, which CI runs. No public surface, no developer surface, no runtime. Principles 9 (an
instrument that fails beats one that reports success) and the mechanism .NET already has (a solution filter, MSBuild's
own compile input) before one of our own.
