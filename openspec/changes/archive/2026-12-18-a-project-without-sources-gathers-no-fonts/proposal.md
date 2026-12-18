# Proposal

Closes #2519, a Bug under #2498.

## Why

A project of either SDK with no `Compile` item failed its build with MSB4184 in the Google Fonts target:
`[System.IO.File]::ReadAllText('')` cannot be evaluated. The target finds the files that mention `GoogleFont` with an item
condition batched over the candidates, and a condition batched over an empty list still runs once, with empty metadata,
so the read named no file. A project with no sources is the first shape a test, a template probe or a project that only
references others takes, and the error named a property function, not the project. The Roadmap executor met it while
proving #2375, and its test added a source file to get past it.

## What Changes

- **The read runs only over candidates.** In both SDKs' `EQuanticGoogleFonts`, the files that mention a family are read
  in an item group of their own, whose condition is that the candidate list is not empty. With no candidate, nothing is
  read, no source is found, and the fetch does not start, as for a project whose sources name no family.
- The gather itself is unchanged: a project whose sources name a family hands the fetch those files, and only them, and
  a lock left beside a project still starts the fetch that brings it in step, with or without sources.

## Capabilities

### Modified Capabilities

- `font-faces`: a project whose sources name no family and that has no lock, a project with no source file among
  them, builds without starting the fetch, and a project with no source file and a lock still brings the lock in step.
