- **2026-12-27 · An answer reaches the test that asked for it**: a Bug under #3142
  ([#3143](https://github.com/eQuantic/equantic-ui/issues/3143)). The process has one UI dispatcher and a host a test
  mounts leaves it armed, so a native test that handed the code editor a provider beside it had the answer posted to a
  frame that never came. One put #3093 out of the merge queue. Twelve classes ran so, and they run alone now, with a guard
  that names the next one.
