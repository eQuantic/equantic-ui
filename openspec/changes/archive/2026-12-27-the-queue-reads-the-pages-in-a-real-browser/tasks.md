# Tasks

## 1. The instrument

- [x] 1.1 Measure the cases on one Linux runner: one file at a time, three and four, the hot reload's apart.
- [x] 1.2 `support/specs.ts` reads where a spec runs from the spec, and the three configurations ask it.
- [x] 1.3 Check that every spec runs in one configuration and only one, and that Firefox reads the specs it read before.

## 2. The first three cases

- [x] 2.1 `/chapters` and `bookmark-landing.spec.ts`.
- [x] 2.2 `/dial` and `canvas-pointer.spec.ts`.
- [x] 2.3 `production-page.spec.ts`, and the same path asked for in Development by `hot-reload-code.spec.ts`.
- [x] 2.4 Prove each on a runner: it passes on the tree, fails on the code as it was before the fix, and the bookmark's fails on
  the half repair as well.

## 3. The job

- [x] 3.1 `browser` in `ci.yml`, and in what `main-ran-whole` waits for, with `scripts/mac-asks.sh` holding the same.
- [x] 3.2 Each configuration keeps its failures in a folder of its own, since a run empties its folder as it starts.
- [x] 3.3 Run the job's own steps on a runner, whole, and record its time.

## 4. The cases pass the first time

- [x] 4.1 Run the suite with no retries, whole and repeated, until each case that needed a second try has its cause corrected.

## 5. What the change says

- [x] 5.1 `ROADMAP.md`, `docs/ELEMENT-TREE-PLAN.md`, `docs/PROVING.md` and `tests/e2e/README.md`.
- [x] 5.2 The ledger's entry. The wiki and the company site say nothing of it.
