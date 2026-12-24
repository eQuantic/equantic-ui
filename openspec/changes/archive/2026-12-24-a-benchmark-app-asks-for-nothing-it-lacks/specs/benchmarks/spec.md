# benchmarks (delta)

## ADDED Requirements

### Requirement: An app is not measured while its server refuses its own page

The parity check SHALL fail the run, and the run SHALL measure nothing, when an app's server answers a request of that
app's page with a status of 400 or more. The result SHALL name the framework, the first step the request was made in, the
request and the status, once for each request, and SHALL report it neither as a difference between the frameworks nor as a
step that could not be read. A request the browser gave up, with no answer, SHALL not be one.

#### Scenario: A stylesheet the app does not have

- **WHEN** a framework's page links a stylesheet its server answers with 404, and every step of it leaves the same DOM as
  the others'
- **THEN** the run fails, the result names the stylesheet's address and 404 under the segment's opening, and it lists no
  difference and no step that could not be read

#### Scenario: One request refused twice

- **WHEN** a framework's server answers the same request with 413 in two steps
- **THEN** the result names it once, under the first of the two
