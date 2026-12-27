# Tasks

## 1. The change

- [x] 1.1 `update` reads the projects the change touched, `--all` and a file every project imports read every one, and it
      prints which
- [x] 1.2 One build a round, through a solution filter, whose output both parsers read
- [x] 1.3 `Directory.Build.targets` compiles the projects named in `EqReadApiOf` again, with RS0016 and RS0017 as warnings
- [x] 1.4 A run that stops marks the projects it read as changed

## 2. Proof

- [x] 2.1 `scripts/check-release-folds.sh`: a new file, a committed file, a file moved between projects, a linked file, a build file, a change that
      touches no declared API, `--all`, a project that does not compile, an error with no code, and a platform this host
      cannot build. Without the scope, the linked files or the mark, it fails naming the case
- [x] 2.2 On the real tree, a planted type with a member in two projects, one exposing the other's, and an entry with no
      member in a Shipped and in an Unshipped file: what the new script writes is, line for line, what the old one writes
- [x] 2.3 The time of an `update` over that change, on the maintainer's Mac on 2026-12-21, the build lock held: 31 s for the
      two projects it touched and 92 s for every project, in two rounds each, with the same 14 lines written. The old
      script took about 26 minutes that day for a change to one project's API

- [x] 2.4 After the independent review: a machine that speaks Portuguese, a sentence the script does not read, each file every
      project reads, and a repository with no main, each failing without its rule. `PublicApiUpdateReadsAgainTests` holds
      what MSBuild answers when the script names a project, which the stub cannot

## 3. Documentation

- [x] 3.1 `CONTRIBUTING.md`, and one ledger entry under `docs/ledger/` citing #2615
