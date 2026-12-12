- **2026-12-12 · No bundle of the runtime is tracked anywhere under the Server's wwwroot**: a Bug under #2069
  ([#2277](https://github.com/eQuantic/equantic-ui/issues/2277)).
  - **What happened.** #2267 committed four build outputs to `main`: `runtime.js`, `runtime.dev.js` and their maps, at
    `src/eQuantic.UI.Server/wwwroot/`. They were leftovers of the layout before #2260 in a worktree built before it.
  - **Why nothing stopped it.** `.gitignore` ignored only the new `wwwroot/runtime/` folder, and
    `ServedRuntimeIsABuildOutputTests` asked git only about that folder.
  - **Impact.** Evaluated on `main`, the four were `None` items with no `Pack` and no copy, so nothing packed,
    embedded or served them. They were a build output that would lag the runtime's source.
  - **The fix.** The four are removed. `.gitignore` now ignores every `runtime*` name and every map under that
    `wwwroot/`. A new case fails when any tracked file there is a bundle or a map, and when the earlier layout's
    names are not ignored. Proved both ways with the four staged again.
