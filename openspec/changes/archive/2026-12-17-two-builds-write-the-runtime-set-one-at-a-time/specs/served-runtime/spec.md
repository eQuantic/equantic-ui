## ADDED Requirements

### Requirement: Two builds of the runtime's set write it one at a time

A run of `eqc runtime-set` SHALL hold each folder it writes, its scratch folder and the served one, for its whole run,
through a lock the system releases when the process ends, so that two builds of the Server from one checkout, in any
two configurations, never read or remove each other's files. A run that cannot hold a folder within its patience SHALL
fail with a message naming the folder and the process holding it.

#### Scenario: Two configurations at once

- **WHEN** two runs of `eqc runtime-set` start together into the same scratch folder and the same served folder
- **THEN** both succeed, and the served folder holds every file the set's manifest names

#### Scenario: A run that waits

- **WHEN** a run starts while another build holds the served folder
- **THEN** it writes nothing until that build lets go, says that it waits, and then writes the set

#### Scenario: A holder that never lets go

- **WHEN** a run cannot hold a folder within its patience
- **THEN** it fails, naming the folder and the process holding it, and says so when that process has ended
