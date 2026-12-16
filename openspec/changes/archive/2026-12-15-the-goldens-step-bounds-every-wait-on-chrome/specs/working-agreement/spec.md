## MODIFIED Requirements

### Requirement: A hung samples job ends within its limit

The `samples` job SHALL stop at 60 minutes wherever it builds the samples, its edit-to-view step at 15 and its
cross-target goldens step at 10, so a measurement that hangs on the macOS runner fails the merge group within a known
time rather than holding the runner, and the queue behind it, until the runner dies. On a tag, where it builds nothing
and reads its commit's proof on Linux, it SHALL stop at the proof reader's 240 minutes.

#### Scenario: The edit-to-view step hangs

- **WHEN** the edit-to-view step does not end
- **THEN** it is stopped 15 minutes after it started, and the job fails with the step's log

#### Scenario: The cross-target goldens step hangs

- **WHEN** the cross-target goldens step does not end
- **THEN** it is stopped 10 minutes after it started, the job fails with the step's log, and the step after it keeps
  every picture the browser had drawn

#### Scenario: The runner cannot end its own step

- **WHEN** the runner is too starved to stop the step at its limit
- **THEN** GitHub's service stops the job 60 minutes after it started

#### Scenario: A tag's samples waits for its commit's run

- **WHEN** a tag's `samples` reads a run of its commit that does not end
- **THEN** the reader fails at its own deadline, and GitHub's service stops the job 240 minutes after it
  started at the latest

## ADDED Requirements

### Requirement: The cross-target goldens check bounds every wait on the browser

`scripts/check-cross-target-goldens.cs` SHALL bound every wait it makes on Chrome and on the dashboard, and SHALL fail
naming the wait that ran out and the time it was given. Its run SHALL have a limit of its own, under the step's, that
bounds the waits together. A DevTools socket that closes SHALL fail every command still waiting on it at once, by name.
Every picture the browser draws SHALL be written the moment it is taken, so a run cut short leaves what was drawn.

#### Scenario: Chrome stops answering

- **WHEN** Chrome does not complete the socket's handshake, or does not answer a navigation, a capture or a script
- **THEN** the run fails at that wait's bound with `Gave up waiting <time> for <the wait>`, and stops the browser

#### Scenario: Every wait is slow

- **WHEN** each answer comes just inside its own bound, so the run as a whole outlasts its limit
- **THEN** the run fails at its limit, naming the wait it was in

#### Scenario: A run is cut short

- **WHEN** a wait runs out, or the step's limit stops the run, after some scenes were photographed
- **THEN** those pictures are in the output folder, and the step after it keeps them

#### Scenario: The check of the waits fails itself

- **WHEN** the self-check every run makes first holds a wait on work that never ends
- **THEN** the wait fails at its bound and at the run's limit, by name, and a wait that held instead fails the
  self-check within 5 seconds rather than hanging it
