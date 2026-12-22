# Proposal

Closes #2186, a Bug under #160 (Instruments that fail, not warn).

## Why

On Windows, under Git for Windows' bash, `./scripts/public-api.sh update` declared nothing and said it succeeded. Retiring a shipped member was worse: the script deleted the entry from `PublicAPI.Shipped.txt` instead of writing its `*REMOVED*` line, so the break left no trace for the release notes.

Both came from one cause. The build prints a file the way its host does, `C:\projects\...\X.cs`, and the script compares and cuts that path against `$ROOT`, which this bash spells `/c/projects/...`:

- **The declaring parser** found no project, skipped every RS0016, and counted zero.
- **The retiring parser** found no Shipped file equal to the path. It took the entry for an unshipped one and removed it from the file the build named, which was Shipped.

Measured on 2026-12-10 against a planted public member and a planted shipped entry with no member behind it. The original script declared 0, emptied the shipped entry from Shipped, wrote no `*REMOVED*` line, and exited 0.

## What Changes

- **Path conversion:** both parsers read the path the build printed as this bash names it (`cygpath -u` where Git for Windows provides it, the path itself elsewhere).
- **Retiring by file name:** the retiring parser tells Shipped from Unshipped by the file's name, never by comparing whole paths. A shipped entry is always retired with a `*REMOVED*` line and stays in Shipped until a release folds it.
- **Failing on what it cannot place:** an RS0016 or RS0017 the script cannot place in a project's declaration files is listed, and `update` fails instead of printing "Declared what changed".

For a developer using the SDK nothing changes. For a contributor on Windows, `update` now declares what the build reports, and the release notes keep every break.

## Capabilities

### Modified Capabilities

- `working-agreement`: "A change declares its public API in a file of its own" now says how a retirement is written, that the script works on every host, and that it fails on an entry it cannot place.

## Impact

`scripts/public-api.sh` alone. No public surface, no developer surface, no runtime. Principles 9 (an instrument that fails beats one that reports success) and 14 (the gap is fixed in the instrument, not worked around by hand).
