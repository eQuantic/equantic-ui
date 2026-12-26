- **2026-12-22 · What the server loaded stays with its component**: a Bug under #2498
  ([#2677](https://github.com/eQuantic/equantic-ui/issues/2677)). The server names what a component loaded by its
  position, and the browser asked by position on every build of a fresh instance, so a list of stateless loaders showed
  the wrong rows as soon as it changed, with a `Key` or not: a removed first row stayed on the page, a reversed list did
  not move, and an argument the page changed never showed, the server's value being written over it. The element that
  takes the data now keeps it, as Flutter's keeps a `State`, and a key moves both. A component handed what another one
  was loaded with takes that one's data, which covers a list with no keys and a component that leaves and returns, and
  what a parent hands wins over what the server saw
  (`openspec/specs/hydration-contract`).
