## Why

The Benchmarks run of the tag `v0.3.0-preview.4` failed at its first build, so the release has no published benchmark.
The compiler refuses, since #3318, an ordering by a key of a type parameter, and the benchmark's grid ordered through a
generic helper. No job compiles that app before a tag does, and `benchmarks/run.sh` threw away what the build said
(#3385).

## What Changes

- The grid orders each column where the key's type is known.
- CI builds the benchmark's eQuantic.UI app on every change of the code.
- A build that fails in `benchmarks/run.sh` prints what it said.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `benchmarks`: the framework's app builds with every change of the code, and a build that fails says why.

## Impact

- `benchmarks/apps/equantic-ui/Pages/GridPage.cs`, `benchmarks/run.sh` and `.github/workflows/ci.yml`.
- No package changes, and nothing an app writes does.
