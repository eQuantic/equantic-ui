## ADDED Requirements

### Requirement: The build lock says what it was waited for

Every run through the host's build lock SHALL leave in a record the command, the folder it ran in, when it was asked
for, when it had the lock, when it ended, its exit code and how many waited before it, whatever becomes of the process
that asked for it. A summary SHALL say, from the record alone and over all of it or its last hours, how long the lock was held
and waited for and which runs the waits were spent behind, naming as unknown what was spent behind a run the record does
not hold. The record SHALL be readable by its owner alone, and a record that cannot be written SHALL NOT change what the
command answers.

#### Scenario: A run's caller is killed

- **WHEN** a session kills the process that asked for a build while the build holds the lock, and the build then ends with 3
- **THEN** the record holds that run with exit code 3 and the time it held the lock

#### Scenario: Two runs waited behind one

- **WHEN** a suite holds the lock for 300 seconds, and a build and a script wait 200 and 100 of them
- **THEN** the summary says 300 seconds were waited behind the suite

#### Scenario: The disk refuses the record

- **WHEN** the record cannot be written and the command exits with 5
- **THEN** the run says it was not recorded, and exits with 5
