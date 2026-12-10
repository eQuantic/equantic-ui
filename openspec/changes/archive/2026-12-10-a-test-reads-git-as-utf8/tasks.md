# Tasks

## 1. Measured

- [x] 1.1 On a Windows 11 host with the console's code page at 437, the cases against git on real files of `CodeDiffSourceTests` (2) and `CodePatchTests` (3) fail on main. Verify: each compares a line holding "—" read once ("ΓÇö") against the same line read twice ("╬ô├ç├╢")
- [x] 1.2 `scripts/roadmap.py` on the same host. Verify: it stops with `UnicodeDecodeError` in `roadmap_board.gql`, reading `gh`'s answer in cp1252, and runs with `PYTHONUTF8=1`

## 2. The fix

- [x] 2.1 `ChildProcess.Git` runs git with both streams read as UTF-8, and every `ChildProcess.Run` of git in the suites goes through it. Verify: the five cases pass on the same host
- [x] 2.2 `scripts/roadmap_board.py` reads `gh api graphql` and `git log` as UTF-8. Verify: `scripts/roadmap.py` runs on the same host with `PYTHONUTF8=0`

## 3. The guard

- [x] 3.1 `ChildProcessTests.NoTestRunsGitButAsGitWritesIt` fails on a `ChildProcess.Run` or `ChildProcess.Started` of git in the suites, naming the file, and `TheGitGuard_FindsARunOfGitAndNothingElse` holds its reading both ways. Verify: with one call put back on `ChildProcess.Run`, the guard fails naming its file

## 4. Proof and documentation

- [x] 4.1 The classes that run git in the Web, Server and native engine suites, on Windows, and the plausible wrong fix (the console's own encoding) failing the five cases again
- [x] 4.2 One ledger entry under `docs/ledger/` citing #2172
