## ADDED Requirements

### Requirement: A program just written starts once nothing holds it open for writing

When Linux refuses to start a program because its file is open for writing, the build SHALL start it again until it
starts, for ten seconds at most. After that the step SHALL fail with the refusal, which names the program.

#### Scenario: A program held open for a moment

- **WHEN** a step starts a program on Linux while another process holds the program's file open for writing, and lets it
  go 300 milliseconds later
- **THEN** the program runs, and the step reports no error
