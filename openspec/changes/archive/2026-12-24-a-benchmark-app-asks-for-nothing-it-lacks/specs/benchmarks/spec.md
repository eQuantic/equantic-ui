# benchmarks (delta)

## ADDED Requirements

### Requirement: An app is not measured while a request of its page is refused

The parity check SHALL fail the run, and the run SHALL measure nothing, when a request of an app's page is answered with
a status of 400 or more, gets no answer because its connection is dropped, or asks for a WebSocket that never opens. The
result SHALL name the framework, the first step it happened in, the request, and the status or, where the browser gives
none, what it says, once for each request, and SHALL report it neither as a difference between the frameworks nor as a
step that could not be read. A request the page gave up, or a WebSocket it closed before it opened, SHALL not be one. A
step SHALL be read once every WebSocket the page asked for has opened or been refused. This check SHALL be a run's
first, since a page that does not start stops the others without a name. What a worker asks for is not read, and no app
of the benchmark has one.

#### Scenario: A stylesheet the app does not have

- **WHEN** a framework's page links a stylesheet its server answers with 404, and every step of it leaves the same DOM as
  the others'
- **THEN** the run fails, the result names the stylesheet's address and 404 under the segment's opening, and it lists no
  difference and no step that could not be read

#### Scenario: A stylesheet whose connection is dropped

- **WHEN** a framework's server drops the connection its page asks a stylesheet over
- **THEN** the run fails, and the result names the stylesheet's address and the browser's reason

#### Scenario: A socket the server refuses

- **WHEN** a framework's page opens a WebSocket its server answers with 403, and its steps leave the same DOM as the others'
- **THEN** the run fails, and the result names the socket's address and 403

#### Scenario: A socket refused with no status to read

- **WHEN** the server answers the handshake with 401, of which the browser gives no status
- **THEN** the run fails, and the result names the socket's address and says it was refused

#### Scenario: A refused script that keeps a page from starting

- **WHEN** a framework's server answers its page's script with 500, and no click of the page works
- **THEN** the result lists the step that could not be read, and the script's address and 500 as a request refused

#### Scenario: One request refused twice

- **WHEN** a framework's server answers the same request with 413 in two steps
- **THEN** the result names it once, under the first of the two
