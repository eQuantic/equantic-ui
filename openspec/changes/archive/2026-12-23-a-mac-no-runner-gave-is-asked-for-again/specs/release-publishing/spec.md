# release-publishing Specification Delta

## MODIFIED Requirements

### Requirement: A tag's run asks macOS only for what it builds

On a `v*` tag the CI SHALL take a macOS runner only for the macOS leg of `gate-templates`. The packages SHALL be built on
Windows, by the job that builds them in the merge queue, and SHALL be checked on Linux before anything can publish them. No
package SHALL carry the launcher of the machine that packed it. `test (macos-latest)` and
`samples` SHALL run on Linux under their own names, and SHALL pass only when a CI run of the same commit, on
a push to main, in the merge queue or by hand on any ref but the tag, and never the tag's own run, passed the
job of the same name in its latest attempt. While such a run is not completed they SHALL wait and read again. Once every such run has
ended without the job passing, they SHALL read on for a grace in which a rerun can start, starting it over
whenever a run starts again, and then fail. They SHALL fail, naming every run they read, when the commit has
no such run, when the grace or their own deadline runs out, and when a read fails other than with a 5xx,
which they SHALL try again a bounded number of times. They SHALL NOT pass on reading nothing. `publish-nuget`
SHALL run on Linux. The reader SHALL be exercised on every pull request against a stub of the API.

#### Scenario: The merge queue proved the commit

- **WHEN** a tag is pushed on a commit whose merge queue's run passed `test (macos-latest)` and `samples`
- **THEN** both jobs of the tag's run pass on Linux at their first read, and the tag's run takes one macOS
  runner at most

#### Scenario: A run by hand gives a commit its proof

- **WHEN** a newer push took the place of main's push run of the tag's commit, and the CI is run by hand on a
  branch whose head is that commit and passes `test (macos-latest)`
- **THEN** the tag's `test (macos-latest)` passes on that run, and a run by hand on the tag itself is never
  read as its proof

#### Scenario: main's run of the commit is still going

- **WHEN** the tag's `samples` starts while main's push run of the same commit is building the samples
- **THEN** it reads again a minute later, and passes once main's run has passed `samples`

#### Scenario: No runner took main's job, and nothing ran it again

- **WHEN** main's push run of the tag's commit ended with `test (macos-latest)` cancelled as not acquired, as
  run 48575871151 did, and no rerun started within the grace
- **THEN** the tag's `test (macos-latest)` fails, naming run 48575871151 and the job's conclusion, and nothing
  publishes

#### Scenario: A rerun within the grace

- **WHEN** main's run ended without the job and is run again before the grace runs out
- **THEN** the tag's job waits for the rerun and passes on its success

#### Scenario: A commit of documents

- **WHEN** a tag points at a commit whose change was documents alone, so the queue's run of it skipped the macOS jobs
  and main's repeated nothing
- **THEN** both jobs fail once the grace passes, naming those runs, until the CI is run by hand on a branch at that commit

#### Scenario: A commit main never ran

- **WHEN** a tag points at a commit with no CI run on a push to main or in the merge queue
- **THEN** both jobs fail at their first read, saying nothing proves them

#### Scenario: A pass that is not the job's

- **WHEN** the commit's run passed `samples (macos-13)` and skipped `samples`
- **THEN** the tag's `samples` does not pass

#### Scenario: publish-nuget on Linux

- **WHEN** the tag's template gate passes
- **THEN** `publish-nuget` runs on an Ubuntu runner in the `nuget` environment, logs in through trusted
  publishing and publishes with `scripts/publish-packages.sh`, as `Publish a release` does

### Requirement: A job no runner took runs again on its own

When a CI run of a push or of a run by hand fails, its failed jobs SHALL be run again on their own only when
all of these hold: every job that failed (failure, cancelled or timed out) carries the annotation that no
runner acquired it, GitHub's own or the one a job on Linux writes for it, which the job that reads the asks for a Mac does
when none of them got one, and `build-packages` does when no runner took the job that builds the packages, while an ask that
no runner took is no failure of the run and one that a runner took and that did not pass is; no job that publishes (`publish-nuget`, `publish-github`, `release-github`) ran, each being
absent or skipped; the run is below its fourth attempt; and a run of a push to main is of main's head, since
main's runs share a concurrency group in which a rerun of an older head can cancel a newer run that waits. A run on a tag
or by hand has a group of its own, and the last rule does not bind it. A pull request's run and a merge
group's run SHALL NOT be run again. When a rule does not hold the helper SHALL say which and pass; a read it
cannot make, or a rerun GitHub refuses, SHALL rerun nothing and fail. Every rule SHALL be exercised on every
pull request against a stub of the API.

#### Scenario: The tag no runner took

- **WHEN** a tag's run fails with two jobs cancelled as not acquired and
  nothing published, as 48576014993's first attempt did
- **THEN** its failed jobs run again, as attempt 2

#### Scenario: Every ask for a Mac went without

- **WHEN** main's push run of main's head ends with the five asks of `samples` cancelled and `samples` failed for it
- **THEN** the failed jobs run again, the asks among them

#### Scenario: No runner took the packages

- **WHEN** a tag's run fails because no runner took the Windows job that builds the packages
- **THEN** `build-packages` fails in GitHub's own words, and both jobs run again

#### Scenario: An ask that went without in a run red for something else

- **WHEN** a push run's first ask of `samples` got no runner, the second passed, and a test failed in another job
- **THEN** the helper names the test's job alone, and nothing runs again

#### Scenario: A red test whose reader no runner took

- **WHEN** a push run's first ask of `test (macos-latest)` fails for a test, and no runner takes the Linux job that reads it
- **THEN** nothing runs again, and the helper names the ask that failed

#### Scenario: A red test

- **WHEN** a run fails with a job a runner took and failed, beside a starved one
- **THEN** nothing runs again, and the helper names the job that failed

#### Scenario: main moved on

- **WHEN** main's push run of a commit fails with its macOS jobs starved, and main's head is already another
  commit
- **THEN** nothing runs again, and the helper says main moved on

#### Scenario: A publish that ran

- **WHEN** a tag's run fails after `publish-nuget` ran
- **THEN** nothing runs again: the release is finished by hand with `Publish a release`

#### Scenario: The fourth attempt

- **WHEN** a run at its fourth attempt fails with its jobs starved
- **THEN** nothing runs again
