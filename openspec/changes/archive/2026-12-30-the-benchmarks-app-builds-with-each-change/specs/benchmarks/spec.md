## ADDED Requirements

### Requirement: The framework's app builds with every change of the code

CI SHALL build the benchmark's eQuantic.UI app on every pull request that changes the code, against the framework of the
same commit. A build of `benchmarks/run.sh` that fails SHALL print what the build said, and SHALL end the run before
anything is measured.

#### Scenario: A change the app does not compile with

- **WHEN** a pull request makes the compiler refuse a line of the benchmark's app
- **THEN** a job of that pull request fails, naming the file, the line and the diagnostic

#### Scenario: A build that fails in a run

- **WHEN** one of the apps does not compile while `benchmarks/run.sh` builds it
- **THEN** the run ends with a failure, and its log holds the build's own output
