# Proposal

Refers to #2412, which it closes.

## Why

Between 2026-12-19 and 2026-12-22 10:00Z, 20 merge-group runs of the CI failed, and 17 of them failed for the Mac they
ran on rather than for a test:

- Nine lost the runner of `samples` in one step, the cross-target goldens, each about 50 minutes in, with "The hosted
  runner lost communication with the server" and no log. The step takes 18 to 28 seconds when it passes.
- Nine had a macOS job no runner took ("The job was not acquired by Runner of type hosted even after multiple
  attempts"), one of them beside a lost `samples`.

Each failure drops the group, and every pull request in it is built again.

Two of the things those runs asked a Mac for need no Mac. The goldens step compares a headless Chrome's pictures with
PNGs the native tests already hold on every system. The macOS `build-platform-runtimes` packs a zip that is committed.

## What Changes

- The goldens step moves from `samples` to `test (ubuntu-latest, rest)`, with the build of the dashboard it reads. A
  pull request's own run holds it too, which it never did: `samples` is skipped there.
- The check tells Chrome which pointer and which rasterizer to use, and fails naming the one it did not take. The first
  Linux run was past the bounds in six scenes of eleven: a runner has no mouse, so the page took a finger's density and
  set the lists at 13 rather than 11.5, and it has no GPU, so Chrome's software rasterizer drew the arc of a rounded
  corner up to 58/255 away from the goldens. The bounds stay as they were.
- The macOS `build-platform-runtimes` packs on Linux, back in the matrix it left when it still took a Mac (#1385), under
  the same check name. A merge group asks for three macOS jobs rather than four, against the five GitHub Free runs at
  once.
- No required check changes its name, so the ruleset stays as it is.
- `scripts/measure-edit-to-view.cs`, which drives a Chrome on the Mac in `samples`, bounds each wait on it at 30 seconds
  and names the one that ran out. Its socket's connection and each command it sent waited with no bound (#2412).

A macOS job that no runner takes still fails its group. That is left to an issue of its own.

## Prior art

None applies: this is where this repository's CI runs two steps, and it changes nothing an app meets.

## Impact

- `.github/workflows/ci.yml`, `.github/actions/pack-runtime/action.yml`,
  `scripts/check-cross-target-goldens.cs` and `scripts/measure-edit-to-view.cs`.
- Specs: `working-agreement` and `release-publishing`.
- The Workflow section of `CLAUDE.md` and `AGENTS.md`, which counted four macOS jobs.
