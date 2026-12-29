# Tasks

- [x] 1.1 The reveal runs after the write (`lowering/code-surface.ts`)
- [x] 1.2 `code-caret-in-view.spec.ts`: no frame in between, once, and after the scroll a page asked for
- [x] 1.3 The editor's page of the benchmark, measured again: its jump times the line and not the caret, and shows no gain (30.4 ms and 39.6, on two machines). `code-caret-in-view.spec.ts` counts the frames, which is what this changes
