## MODIFIED Requirements

### Requirement: The report is also written for a program to read

The report writer SHALL write `REPORT.json` wherever it writes `REPORT.md`: into a run's own folder, into `benchmarks/`
when a run is published, and as the pending file when no run is. The file SHALL name the run (its id, date, commit,
release and where its raw data is), the main network profile, the frameworks and routes, and every table of the report:
the headline (per framework, over the cold loads of `/`, the bytes until the first working click, that click's time and
the first paint of the same loads), parity, the bytes per route and cache with the encodings and protocols, the first
working click with FCP and LCP, the latency per profile and gesture, the memory and the context. Each number SHALL carry
its raw value, its unit and its state, which is `pending` when no run is behind the file, `missing` when no round
produced it, `failed` with the count of failed loads when every load behind a headline figure failed, and `measured`
otherwise; a value SHALL be present only when the state is `measured`. The committed file SHALL equal the writer's
output for the latest published run, or for none.

#### Scenario: No run

- **WHEN** the writer is given no run
- **THEN** every state of the file is `pending`, and no value is a number

#### Scenario: A published sample run

- **WHEN** the writer publishes a sample run's raw JSON
- **THEN** every state of `benchmarks/REPORT.json` is `measured`, the headline holds the run's medians of the bytes,
  the first working click and the first paint, in bytes and milliseconds, and the run names its folder under `results/`

#### Scenario: A headline whose loads all failed

- **WHEN** every cold load of `/` of a framework failed
- **THEN** that framework's headline figures are `failed`, with the failed loads and their total, and no value

#### Scenario: A hand edit

- **WHEN** the committed `REPORT.json` differs from the writer's output
- **THEN** the harness's tests fail
