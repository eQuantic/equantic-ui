- **2026-12-12 · No bundle of the runtime is tracked anywhere under the Server's wwwroot**: a Bug under #2069
  ([#2277](https://github.com/eQuantic/equantic-ui/issues/2277)). #2267 committed `runtime.js`, `runtime.dev.js` and
  their maps at `src/eQuantic.UI.Server/wwwroot/`, leftovers of the layout before #2260 in a worktree built before it,
  because `.gitignore` ignored only the new `wwwroot/runtime/` folder and `ServedRuntimeIsABuildOutputTests` asked git
  only about that folder. Evaluated on `main`, the four were `None` items with no `Pack` and no copy, so nothing
  packed, embedded or served them: they were a build output that would lag the runtime's source. They are removed,
  `.gitignore` ignores every `runtime*` name and every map under that `wwwroot/`, and a new case fails when any
  tracked file there is a bundle or a map, and when the earlier layout's names are not ignored; with the four tracked
  again it fails, and the folder's case passes, which is how they got in.
