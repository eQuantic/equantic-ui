# working-agreement (delta)

## ADDED Requirements

### Requirement: A workflow's job says what its token may do

Every job of every workflow under `.github/workflows/` SHALL state its `permissions`, or its workflow SHALL state them for
all of its jobs, and each SHALL be what the job's steps use, scope by scope: `write-all` and `read-all` state none. A job
that reads nothing SHALL state an empty set.

#### Scenario: A job states none

- **WHEN** a workflow whose top states no `permissions` holds a job that states none
- **THEN** the suite fails, naming the workflow and the job

#### Scenario: A job takes every scope at once

- **WHEN** a job states `permissions: write-all`, or its workflow does and the job states none of its own
- **THEN** the suite fails, naming the workflow and the job

#### Scenario: A workflow states them once

- **WHEN** a workflow states `permissions` at its top and its jobs state none
- **THEN** the suite passes

#### Scenario: The tests in the merge queue's run

- **WHEN** the `test` job runs for a merge group
- **THEN** its token reads the pull requests of the group, whose wiki branches the docs guards read
