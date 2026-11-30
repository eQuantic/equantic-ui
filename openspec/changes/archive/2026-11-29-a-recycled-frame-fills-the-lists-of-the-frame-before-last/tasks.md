# Tasks

## 1. The lists

- [x] 1.1 A recycling host hands the frame before last to the next frame, which empties and fills its region lists
- [x] 1.2 `Realize` takes the discarded frame; the live frame's lists are never touched

## 2. The guard

- [x] 2.1 The pressed frame is read steady: a warm-up to the JIT's final tier, the least of five batches
- [x] 2.2 Its ceiling is set against the steady value with a stated margin

## 3. Proof

- [x] 3.1 The third frame fills the first frame's lists, never the second's, and a host that keeps its frames shares none
- [x] 3.2 A press many frames in runs the control it lands on
- [x] 3.3 Without the reuse the guard and the recycling test fail; a frame that rebuilds every card fails the guard
- [x] 3.4 Twenty runs on the Linux runner, all under the ceiling

## 4. Documentation

- [x] 4.1 One entry under `docs/ledger/`
