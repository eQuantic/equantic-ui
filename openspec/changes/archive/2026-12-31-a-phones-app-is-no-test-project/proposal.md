# A phone's app is no test project

## Why

The test jobs run every project found under `tests/`. #302 put an app there that builds for Android alone, and `dotnet test` cannot build it
without the Android workload, so `rest` failed on Linux and Windows with every test passing (#3429). Both checks are required, so no pull
request could merge through the queue.

## What Changes

- The list of test projects leaves out a project whose every target framework is a phone's. One that targets .NET beside the phone stays.
- The self-test of `scripts/test-groups.sh` has one of each in its tree.

## Impact

- `scripts/test-projects.sh`, which the Linux, Windows and macOS test jobs read.
- `working-agreement`: the requirement on the test groups.
- An app a developer writes is not affected.
