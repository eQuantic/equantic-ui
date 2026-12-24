# benchmarks (delta)

## ADDED Requirements

### Requirement: An app is not measured while a request of its page is refused

The parity check SHALL fail the run, and the run SHALL measure nothing, when a request of an app's page, or the handshake
of a WebSocket it opens, is answered with a status of 400 or more. The result SHALL name the framework, the first step the
answer came in, the request and the status, once for each request, and SHALL report it neither as a difference between the
frameworks nor as a step that could not be read. A request the browser gave up, with no answer, SHALL not be one. What a
worker asks for is not read, and no app of the benchmark has one.

#### Scenario: A stylesheet the app does not have

- **WHEN** a framework's page links a stylesheet its server answers with 404, and every step of it leaves the same DOM as
  the others'
- **THEN** the run fails, the result names the stylesheet's address and 404 under the segment's opening, and it lists no
  difference and no step that could not be read

#### Scenario: A socket the server refuses

- **WHEN** a framework's page opens a WebSocket its server answers with 403, and its steps leave the same DOM as the others'
- **THEN** the run fails, and the result names the socket's address and 403

#### Scenario: A refused script that keeps a page from starting

- **WHEN** a framework's server answers its page's script with 500, and no click of the page works
- **THEN** the result lists the step that could not be read, and the script's address and 500 as a request refused

#### Scenario: One request refused twice

- **WHEN** a framework's server answers the same request with 413 in two steps
- **THEN** the result names it once, under the first of the two
