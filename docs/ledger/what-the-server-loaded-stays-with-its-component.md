- **2026-12-22 · What the server loaded stays with its component**: a Bug under #2498
  ([#2677](https://github.com/eQuantic/equantic-ui/issues/2677)). The server names what a component loaded by its
  position, and the browser asked by position on every build of a fresh instance, so a list of stateless loaders showed
  the wrong rows as soon as it changed, with a `Key` or not: a removed first row stayed on the page, a reversed list did
  not move, and an argument the page changed never showed, the server's value being written over it. The element that
  takes the data now keeps it, as Flutter's keeps a `State`, a key moves both, what a parent hands wins over what the
  server saw, and a component that leaves and returns takes its own data back
  (`openspec/specs/hydration-contract`).
