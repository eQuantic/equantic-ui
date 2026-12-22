# Proposal

Closes #2151, a Bug under #2069.

## Why

CI's three macOS jobs ran `dotnet workload install ios android` with no version, which takes the newest workload set of the SDK's feature band. On 2026-12-09 that set moved from 10.0.404 to 10.0.405.1 (`microsoft.net.sdk.ios` 27.2.10000 to 27.2.10029, the Mono runtime packs 10.0.15 to 10.0.16), and every macOS samples build failed the iOS simulator head's code signing (`timestamps differ by 182 seconds`). The same commit, main 008f05e4c, was green on 2026-12-07 and red on 2026-12-09 (run 48309023279), and the merge queue stopped.

## What Changes

- `.github/workflows/ci.yml` writes the set once, `EQ_WORKLOAD_SET: 10.0.404` at the workflow's top, and its three `dotnet workload install ios android` steps install `--version "$EQ_WORKLOAD_SET"`. A set belongs to one feature band, so a newer SDK band fails the install loudly instead of taking a set nobody chose.
- global.json's `workloadVersion` does not carry it. Measured: with it, every build on a machine that does not have exactly that set installed fails in the SDK's workload resolver (MSB4242), a plain console project's included, which would stop the Linux and Windows jobs and every machine on another band.
- The newer set's failure on the simulator is kept as #2152, for `eQuantic.UI.Sdk.Native` to never let it reach a developer.
- Nothing a developer using the SDK writes or meets changes.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the change is in CI alone, and no requirement of the product moves, so the change sets `skip_specs`.)

## Impact

- **CI**: the `build-packages`, `test (macos-latest)` and `samples` jobs.
- **Public surface**: none. The developer surface does not move.
