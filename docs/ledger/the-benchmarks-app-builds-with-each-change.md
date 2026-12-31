- **2026-12-30 · The benchmark's app builds with each change.** The tag of 0.3.0-preview.4 was the first to compile the
  benchmark's eQuantic.UI app since #3318 refused an ordering by a key of a type parameter, which its grid did, and
  `benchmarks/run.sh` threw away what the build said. The grid orders where the key's type is known, CI builds the app
  beside the dashboard on every change of the code, and a build that fails in the script prints its output
  ([#3385](https://github.com/eQuantic/equantic-ui/issues/3385)).
