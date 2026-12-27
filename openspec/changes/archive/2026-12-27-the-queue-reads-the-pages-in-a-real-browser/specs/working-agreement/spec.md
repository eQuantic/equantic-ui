## ADDED Requirements

### Requirement: The merge queue reads the pages in a real browser

CI SHALL run every spec of `tests/e2e` in one Linux job, `browser`, on a merge group, on a run by hand and on a push to main the
merge queue did not prove, against the dashboard sample and the hydration site of this repository, built from the change and
served as they ship. The job SHALL be skipped by its own condition on a pull request's run, on a tag and on a change the
classifier says touches no code, and it SHALL NOT be a matrix, so that a skip reports under its name.

Which site and which engines a spec needs SHALL be written in the spec, on a line of its own with the reason, and SHALL be read
from there by the configurations: a spec that says nothing runs on the dashboard in Chromium. Every spec SHALL run in exactly
one configuration. A spec that edits the sources of a site SHALL run while no other spec does.

A case that fails SHALL fail the job, which SHALL keep the failure's trace. A case that passes only when run again SHALL be
named on the run's page.

#### Scenario: A page that stops with its chapter behind the bar

- **WHEN** a change stops the runtime from correcting where a page opened at a bookmark comes to rest
- **THEN** `browser` fails in the merge queue's run, naming the chapter that stands behind the bar

#### Scenario: A repair that only works where the page scrolls at once

- **WHEN** a change retires that correction a number of frames after the page loaded, whether or not it still moves
- **THEN** the case of the page that scrolls smoothly fails, and the one that scrolls at once passes

#### Scenario: A canvas that draws and hears nothing

- **WHEN** a change lets a canvas with a handler inherit that its layout takes no pointer
- **THEN** `browser` fails, naming what the browser finds under the pointer instead of the canvas

#### Scenario: A page in Production that asks for rebuilds

- **WHEN** a change opens the hot reload's stream without asking the server whether it streams rebuilds
- **THEN** `browser` fails, naming the path the page asked for

#### Scenario: A pull request's own run

- **WHEN** a push to a pull request runs the CI
- **THEN** `browser` reports as skipped, and no runner is taken for it

#### Scenario: A new spec

- **WHEN** a spec is added to `tests/e2e/tests` and nothing else changes
- **THEN** the queue's run runs it, on the dashboard in Chromium

#### Scenario: A new spec of the hydration site

- **WHEN** a spec whose line says `// On the hydration site: ` and what it reads there is added
- **THEN** the queue's run runs it against the hydration site, and the dashboard's configuration does not
