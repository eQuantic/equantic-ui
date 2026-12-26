# release-publishing Specification

## Purpose
How a release's packages reach nuget.org from the run that built them: what a push that fails for
a reason outside the package does, how a release that stops halfway is finished from its own run's
packages without a new version, and how its release page is written.

## Requirements

### Requirement: A package nuget.org already lists is not pushed again

Publishing a release SHALL skip every package whose version nuget.org's package index already
lists, and SHALL push only the others.

#### Scenario: A release that stopped after 33 of 50 packages

- **WHEN** the 50 packages of a release are published and nuget.org already lists 33 of them at
  that version
- **THEN** 17 pushes are made, one for each package nuget.org does not list

### Requirement: A push that fails for a reason outside the package is tried again

When a push fails and nuget.org did not refuse the key, publishing SHALL go on to the other
packages and then try again, together, the ones that failed, after a wait, a fixed number of
times, each wait longer than the one before, and SHALL pause between one push and the next. The
waits SHALL be spent once for the whole list, so that the time publishing can wait does not grow
with the number of packages. A package the index lists by the time it is tried again SHALL NOT be
pushed again.

#### Scenario: nuget.org answers 500 and then accepts the package

- **WHEN** the push of a package fails twice with a 500 and succeeds on the third try
- **THEN** the other packages are pushed first, and that one is pushed after one wait and then a
  longer one

#### Scenario: nuget.org answers 500 to everything

- **WHEN** every push of each of three packages fails
- **THEN** the three are tried five times in turn, each wait is spent once and not once per
  package, and publishing fails naming the three

#### Scenario: nuget.org took the package before it answered 500

- **WHEN** a push fails and the index lists that package at the next round
- **THEN** the package is not pushed again and counts as published

### Requirement: Publishing goes on after a package it could not push and fails at the end

A package that still fails after the last try SHALL NOT stop the packages after it from being
pushed. Publishing SHALL then fail, naming every package it could not push.

#### Scenario: One package never goes through

- **WHEN** every try of one package fails and the packages after it succeed
- **THEN** the packages after it are pushed, and publishing exits with a failure that names that
  package

### Requirement: A push refused for the key is not tried again, and the list goes on

When nuget.org refuses a push for the key (401 or 403), publishing SHALL NOT try that package
again, since waiting changes nothing, SHALL go on to the packages after it, and SHALL fail at the
end naming each package that was refused and saying the key refused them.

#### Scenario: A key whose scope lacks one new package

- **WHEN** nuget.org answers 403 to one package and accepts the others
- **THEN** that package is pushed once, the others are published, and publishing fails naming it
  as refused for the key

#### Scenario: The key has expired

- **WHEN** nuget.org answers 403 to every push
- **THEN** each package is pushed once with no wait spent on any, and publishing fails naming all
  of them

### Requirement: Everything the run packed is published or publishing fails

Publishing a release with no package ids given SHALL refuse, before any push, a set of packages
that holds one at a version other than the release's, naming it. A package SHALL be looked for by
the release's version as NuGet writes it in a package's file name (no build metadata, three numeric
parts at least, a fourth only when it is not zero, no leading zero), and SHALL be found listed by
that same version lower-cased, as the index writes it.

#### Scenario: A package packed at another version

- **WHEN** the run's packages hold `Gamma.1.0.0.nupkg` beside the release's own
- **THEN** publishing fails naming that file, and nothing is pushed

#### Scenario: A version NuGet writes otherwise than it was given

- **WHEN** a release is given the version `1.0`, or `9.9.9-CHECK.1+build.7`, and its packages are
  `Alpha.1.0.0.nupkg`, or `Alpha.9.9.9-CHECK.1.nupkg`, as `dotnet pack` names them
- **THEN** those packages are the release's, not strays, and one the index lists at `1.0.0`, or at
  `9.9.9-check.1`, is not pushed again

### Requirement: A release that stopped halfway is finished by hand from its own run's packages

A workflow run by hand SHALL take the id of the run that built a release, the release's tag and,
optionally, the ids of the packages to publish. It SHALL refuse, before it downloads anything, a
run that is not the push of that tag at the tag's commit, since another run's packages at the same
version are other bytes. It SHALL download that run's packages and publish,
by the requirements above, the packages it was given, or every one of them nuget.org does not list
yet when it was given none, and SHALL then write the tag's release page. It SHALL refuse a package
id that the run's packages do not hold before it pushes anything, and the key SHALL be the one
nuget.org's trusted publishing issues to that run.

#### Scenario: Finishing 0.2.0-preview.61

- **WHEN** the workflow is run with run 38132878034, tag `v0.2.0-preview.61` and no package ids
- **THEN** it pushes the packages nuget.org does not list at `0.2.0-preview.61` and writes the
  release page of `v0.2.0-preview.61`

#### Scenario: A pull request's run at the same version

- **WHEN** the workflow is run with the id of a pull request's run and tag `v0.2.0-preview.61`
- **THEN** it fails saying which run it was given and which one the release's is, and nothing is
  downloaded or pushed

#### Scenario: A package id the run did not build

- **WHEN** the workflow is given the package id `eQuantic.UI.Missing`
- **THEN** it fails naming that id, and no package is pushed

### Requirement: The release page is written from the tag's annotation, whoever writes it

The release page SHALL be titled `eQuantic.UI <version>`, SHALL carry the body of the tag's
annotation (its subject line left out), SHALL be marked a pre-release when the version has a
pre-release suffix, and SHALL be edited in place, not created twice, when it exists already. The
tag's own pipeline and the workflow run by hand SHALL write it the same way.

#### Scenario: A page that exists already

- **WHEN** the release page of `v0.2.0-preview.61` exists and the page is written again
- **THEN** that page's title and body are set from the annotation, and no second page is created

### Requirement: Publishing is exercised on every pull request

The pipeline SHALL run the publishing logic on every pull request and on `main` against a stub of
the push and of nuget.org's package index, and SHALL fail when any requirement above does not hold.

#### Scenario: A change that stops publishing at the first failure

- **WHEN** a pull request makes publishing stop at the first package it cannot push
- **THEN** that pull request's checks fail, naming the requirement it broke

### Requirement: Publishing holds no key that expires

The tag's pipeline and the workflow run by hand SHALL push with a key that nuget.org's trusted
publishing issues to the run, exchanged for the run's OIDC token in the `nuget` environment right
before the push, and SHALL NOT read a key from the repository's secrets. The pipeline's checks
SHALL fail on a pull request that leaves a job pushing without that login, outside that
environment, without the grant of the token, or with a key from anywhere but the login.

#### Scenario: A stored key comes back

- **WHEN** a pull request makes `publish-nuget` push with `secrets.NUGET_API_KEY`
- **THEN** that pull request's checks fail, saying `ci.yml` reads a stored key

#### Scenario: The release a stored key stopped

- **WHEN** `Publish a release` runs with run 41999444013 and tag `v0.2.0-preview.66`, whose tag run
  met nuget.org's 403 for an expired key on all 52 packages
- **THEN** it logs in through the policy for `publish-release.yml` and publishes the packages
  nuget.org does not list at `0.2.0-preview.66`

### Requirement: A package's page draws its head

A package's readme SHALL open with a head nuget.org draws: Markdown with no HTML, saying what the head of `README.md` says,
with the same links and pictures. The rest SHALL be `README.md`.

#### Scenario: A pack

- **WHEN** a package is packed
- **THEN** its readme opens with `# eQuantic.UI` and holds no tag of the head

#### Scenario: A head that drifts

- **WHEN** a link, a picture or a word of one head changes and the other does not
- **THEN** a test fails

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

### Requirement: GitHub Packages receives a release, never a push to main

`publish-github` SHALL publish to GitHub Packages on a release's tag, once the template gate has passed, and on a run by
hand. It SHALL NOT publish on a push to main, where every version but a new one is refused as already there, and a new
one would be there before its release's gate had run.

#### Scenario: A push between releases

- **WHEN** main gets a push and the version in `Directory.Build.props` has not moved
- **THEN** nothing is pushed to GitHub Packages

#### Scenario: The version's bump reaches main

- **WHEN** the commit that bumps the version merges
- **THEN** the version is on GitHub Packages only after its tag's run has passed the template gate
