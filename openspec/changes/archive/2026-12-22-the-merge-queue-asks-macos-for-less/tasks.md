# Tasks

- [x] 1. Move the goldens step, and the step that keeps its pictures, to `test (ubuntu-latest, rest)`
- [x] 2. Pack the macOS runtimes on Linux under the check's name
- [x] 3. Correct the specs, `CLAUDE.md` and `AGENTS.md`
- [x] 4. Bound and name each wait of the edit-to-view step on Chrome
- [x] 5. State the pointer and the rasterizer to Chrome in the goldens check, and fail naming the one it did not take

Read from the pull request's own run, and recorded there: Chrome on the Linux runner holds the goldens within the bounds
it has on macOS, and the macOS runtime packages packed on Linux hold the files the ones a Mac packed do.
