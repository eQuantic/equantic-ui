## MODIFIED Requirements

### Requirement: A program just written starts once nothing holds it open for writing

When Linux refuses to start a program because its file is open for writing, the build SHALL start it again until it
starts, for ten seconds at most. After that the step SHALL fail with the refusal, which names the program. The bun eqc
starts, for an app's bundle and for the runtime's set, and the bun a page is hydrated with in a test SHALL start the same
way.

#### Scenario: A program held open for a moment

- **WHEN** a step starts a program on Linux while another process holds the program's file open for writing, and lets it
  go 300 milliseconds later
- **THEN** the program runs, and the step reports no error

#### Scenario: A bun eqc starts while it is held open

- **WHEN** eqc bundles an app on Linux with a bun another process holds open for writing, and lets go 300 milliseconds later
- **THEN** the bundle is written, and eqc reports no error
