## 1. The checks

- [x] 1.1 `build-packages` and the template gate look for `boot` as the bundle exports it
- [x] 1.2 The pattern finds the minified Release bundle and an unminified one, and refuses a bundle with no `boot` and one that exports only `rebootLater`
- [x] 1.3 `build-packages` passes in a run of this branch (`gh workflow run ci.yml --ref`)
