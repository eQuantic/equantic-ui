- **2026-12-23 · A Mac no runner gave is asked for again, inside the run**: GitHub's macOS pool gave a job no runner four
  times in ten, and one such job dropped its whole merge group from the queue with every other job green. Of the 226 runs
  of merge groups in the three days to the 23rd, 136 macOS jobs ended that way, and a group that needs three passed one time
  in five, and one in eleven on the 23rd. `test (macos-latest)` and `samples` are now asked for up to five times in one run,
  the next time only when no Mac answered the one before, which an ask says of itself: GitHub's word for such a job is not
  the same in its API and in the next job. A red test and a job out of time are answers, and nothing asks for them twice. The
  names the ruleset requires are Linux jobs that read the asks (`scripts/mac-asks.sh`), and its self-test holds the five asks
  to one shape on every pull request. The packages are built on Windows, where the iOS shell's workload installs too, and
  checked on Linux, so a group needs two Macs rather than three and a tag one. Two package sets of one commit were compared
  first, and `eQuantic.UI.Sdk` and `eQuantic.UI.Sdk.Native` no longer carry `tools/net10.0/eqc` and `eqicon`, the packing
  machine's own launchers, which nothing ran. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`,
  `openspec/specs/release-publishing`), [#2678](https://github.com/eQuantic/equantic-ui/issues/2678).
