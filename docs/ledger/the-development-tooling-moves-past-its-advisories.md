- **2026-12-22 · The development tooling moves past twelve advisories**
  ([#2699](https://github.com/eQuantic/equantic-ui/issues/2699),
  [#2700](https://github.com/eQuantic/equantic-ui/issues/2700)). None was in a package an app installs. In the
  runtime's tooling `vite`, `cross-spawn`, `minimatch`, `nanoid`, `semver`, `ws` and the two `@typescript-eslint`
  packages move inside their majors, but `minimatch`, which its caller took to 11, and `terser` leaves, since nothing
  used it. `bun.lock` moved over the old lock, and `package-lock.json` records the same 225 packages. The Blazor
  benchmark app takes 10.0.16, and its published report keeps the versions it was measured with. The OpenSpec CLI stays
  at 1.13.2 with its `cross-spawn` overridden to 7.1.2, the version OpenSpec's own 2.4.2 asks for: its version 2 was
  measured first, and it brings a `tar` with high advisories of its own and refuses 112 of the 146 specs and changes,
  because a long requirement became a warning and `--strict` fails on one. The move to it, and the end of the override, is
  [#2704](https://github.com/eQuantic/equantic-ui/issues/2704).
