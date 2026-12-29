# Proposal

Closes #286.

## Why

Six defects reached the people who use the SDK that no check here could see, because each lived in time or in geometry: a
canvas that drew and never heard a press (#97), a bookmark that never scrolled on a hydrated page (#100), a page opened at a
chapter that stopped behind its header (#115, then #237), a spinner that pulsed instead of turning (#102), and a page in
Production that asked for the hot reload's stream (#240). A person in a browser found every one.

Since then the repository grew the instrument and nobody runs it. `tests/e2e` holds fifty-four files of Playwright cases over
two sites of this repository, and its own README says CI runs none of them, so a case fails only when someone thinks of
running it. Pull requests that changed what a page draws said by hand which of them they ran.

## What Changes

- **A job named `browser` runs every case of `tests/e2e` in the merge queue**, on one Linux runner, in Chromium and, where a
  spec says so, in Firefox. A pull request's own run skips it, a run by hand on a branch takes it, and so does a push to main
  the queue did not prove. A change of documents skips it, as it skips the build.
- **The three defects the issue names get their cases first**, each proved against the code as it was before its fix: a
  bookmark stops under the pinned bar, on a page opened at it and by a link, with the page scrolling at once and smoothly; a
  canvas that listens is what the pointer finds, as the server drew it and once hydrated; and a page in Production asks for
  no rebuild.
- **A spec says where it runs**, on a line of its own with the reason, and the configurations read it. Two lists of names in
  two files said it before, and a name missing from one of them was a spec that ran twice or never.
- **Four files run at once in CI**, which takes the dashboard's cases from 20 minutes to 9.

Nothing an app meets changes, and neither the public surface nor the developer surface moves.

## Impact

- `.github/workflows/ci.yml` and `scripts/mac-asks.sh`, whose self-test holds what main's last job waits for.
- `tests/e2e`: its configurations, three new specs, and the line each spec that needs more than the dashboard in Chromium
  carries. `tests/HydrationSite`: two pages, `/chapters` and `/dial`.
- `ROADMAP.md`, `docs/ELEMENT-TREE-PLAN.md`, `docs/PROVING.md` and `tests/e2e/README.md`, which said no job runs them.
- Spec: `working-agreement`.

PRINCIPLES: an instrument that fails beats one that warns, and a set is derived and never listed.

What this does not do by itself: the ruleset names the checks a merge waits for, and `browser` is not one until its owner
adds it. Until then a red `browser` is seen in the queue's run and stops nothing.
