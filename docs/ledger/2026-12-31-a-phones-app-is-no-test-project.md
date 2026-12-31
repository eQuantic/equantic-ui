- **2026-12-31 · A phone's app is no test project**: a Bug under #3395
  ([#3429](https://github.com/eQuantic/equantic-ui/issues/3429)). The test jobs run every project found under `tests/`, and #302 put one
  there that builds for Android alone, so `rest` failed on Linux and Windows with every test passing. The list leaves out what builds
  for a phone alone, and its self-test has such a project.
