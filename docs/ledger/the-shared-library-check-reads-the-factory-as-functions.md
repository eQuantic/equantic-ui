- **2026-12-11 · The shared-library sample's check reads the factory as functions**: #2242 made the app's generated
  factory cross as one module per method, and `check-shared-library-sample.sh` still asserted `AppUI.wordmark()` and an
  `AppUI.ts`. The `samples` job runs on macOS, only in the merge queue, and #2242 left the queue before its run
  ended, so every later pull request failed there. The check now asserts `AppUI$wordmark` and its module, and reads a
  project's path with either separator, so it runs on Windows too. Each assertion was shown to fail on a copy of the
  sample with its link taken away ([#2257](https://github.com/eQuantic/equantic-ui/issues/2257)).
