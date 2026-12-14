# Spec Delta

## MODIFIED Requirements

### Requirement: A change declares its public API in a file of its own

A change SHALL declare the public members it adds and the ones it retires in
`PublicAPI.Unshipped.<branch>.txt` beside each project it touches, named by the whole branch with its
`/` written as `-`. The build SHALL read every `PublicAPI.Unshipped.*.txt` beside the project's own
`PublicAPI.Unshipped.txt`. `scripts/public-api.sh update` SHALL write into that file, declare an entry
once across every file, retire an entry RS0017 names (one `PublicAPI.Shipped.txt` declares by a `*REMOVED*`
line in the change's file, leaving `Shipped` as it is, and one an Unshipped file declares by taking it out of
that file, the two told apart by the file's name), remove a change's file left with nothing but its header,
and refuse on `main` or a detached HEAD unless `EQ_API_CHANGE` names the change. `update` SHALL read the path
the build printed as the shell running it names that path, so it does the same on Windows under Git for
Windows' bash as on Linux and macOS, and SHALL fail, listing them, when the build reports an entry it cannot
place in a project's declaration files. `scripts/public-api.sh ship` SHALL fold every Unshipped file into
`Shipped` and remove the changes' files.

#### Scenario: Two changes each add a public member

- **WHEN** two pull requests each add a public member to the same project and land one after the other
- **THEN** neither conflicts with the other, since each declared its member in its own file

#### Scenario: update on main

- **WHEN** `update` runs on `main` with no `EQ_API_CHANGE`
- **THEN** it refuses and names `EQ_API_CHANGE`, writing nothing

#### Scenario: A release folds every file

- **WHEN** `ship` runs with entries in the project's own file and in two changes' files, one of them a
  `*REMOVED*` line
- **THEN** `Shipped` holds every addition and not the retired entry, the project's own file holds
  nothing but its header, and the changes' files are gone

#### Scenario: update on Windows

- **WHEN** `update` runs under Git for Windows' bash with a new public member and a shipped entry whose
  member is gone
- **THEN** the member is declared in the change's file, the entry is retired with a `*REMOVED*` line, and
  `Shipped` still holds it

#### Scenario: A diagnostic the script cannot place

- **WHEN** the build reports an RS0016 or RS0017 whose path names no project's declaration files
- **THEN** `update` lists it and exits with a failure, never printing that it declared what changed
