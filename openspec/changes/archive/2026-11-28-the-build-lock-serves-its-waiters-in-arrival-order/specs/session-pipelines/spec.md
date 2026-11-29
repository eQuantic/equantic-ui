## MODIFIED Requirements

### Requirement: One agent of a delivery builds at a time

At most one build or test suite SHALL run on a host at any moment, whichever delivery and session it belongs to: every build and suite goes through the host's lock (`scripts/one-build-at-a-time.py`, or the person's own when named). Agents of one delivery that run in parallel SHALL only read. Waiting for the host's lock, builds and suites SHALL take it in the order they arrived, and a waiter that is gone SHALL keep no one waiting.

#### Scenario: Three hypotheses about a defect

- **WHEN** three debuggers investigate in parallel
- **THEN** none of them builds or runs a test, and the reproduction is written and run afterwards by one, alone

#### Scenario: Two deliveries build at once

- **WHEN** two deliveries, in two worktrees, each start a test suite
- **THEN** the second waits on the host's lock until the first ends, and says that it waits

#### Scenario: Several wait

- **WHEN** five builds arrive one after another while the lock is held
- **THEN** they run in the order they arrived

#### Scenario: A waiter is killed

- **WHEN** a build waiting for the lock is killed, and another arrives after it
- **THEN** the next one runs as soon as the lock is free, and the killed one never runs
