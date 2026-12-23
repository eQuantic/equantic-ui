## MODIFIED Requirements

### Requirement: The apps are checked for parity before anything is measured

The harness SHALL drive the three BenchBoard implementations through the same gestures by the same element ids, SHALL
read each app's DOM after every step as `id=value` lines in document order, once the page waits for no answer of its
server and has stopped changing, and SHALL end the run with a failure and
measure nothing when the DOM of any framework differs from the first framework's at any step. It SHALL also check that
the first item of the list is the generator's and that a valid form's reference is the shared record's.

#### Scenario: Frameworks that leave the same DOM

- **WHEN** two frameworks' steps produce the same digest at every step
- **THEN** the comparison reports no difference

#### Scenario: A framework that differs

- **WHEN** one framework's DOM differs from another's at a step
- **THEN** the run fails before any round, and the difference names the step, the first differing line and both
  frameworks

#### Scenario: An answer that takes its time

- **WHEN** a framework's server holds the answer to a step's gesture for 1.5 seconds, over HTTP or over a circuit
- **THEN** the step is read after the answer, and the comparison reports no difference

## ADDED Requirements

### Requirement: A step that could not be read is reported as that

When a call of the page has no answer within its limit, or a gesture finds nothing to act on, the parity check SHALL fail
that step by name, with the call's address and how long the page waited for it, SHALL drive the segments that follow, and
SHALL report neither the step nor the ones after it as a difference between the frameworks. A run with such a step SHALL
measure nothing.

#### Scenario: A call that is never answered

- **WHEN** a framework's server never answers the form
- **THEN** the result names the step, the request's address and the seconds waited, and lists no difference

#### Scenario: A call that keeps the page from starting

- **WHEN** a framework's page waits for a script its server never sends, so its first click never works
- **THEN** the result names the segment's opening, the script's address and the seconds waited

#### Scenario: A circuit the harness can't read

- **WHEN** a page's WebSocket carried no call the harness knows
- **THEN** the result has a failure that names the socket, and the frameworks after it are driven

### Requirement: The parity check keeps what the browser said

`parity.json` SHALL hold, for each framework, the browser's console, what the page threw, and every request that failed or
was answered with an error, each with the step it happened in.

#### Scenario: A refused form

- **WHEN** a framework's server answers the form with 413
- **THEN** `parity.json` holds the request's address and the status under that step, and the console's lines beside it
