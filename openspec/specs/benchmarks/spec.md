# benchmarks Specification

## Purpose
The benchmark of eQuantic.UI against Blazor's two interactive modes: the harness refuses to measure apps that behave differently or a proxy that is not HTTP/2, counts the total page on the wire, keeps every round's raw data, and is the only author of a published number. It lives in `benchmarks/`, outside the main build.

## Requirements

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

### Requirement: Bytes are the total page, with the encoding of every response

The harness SHALL count, for a load of a route, the encoded bytes of every response the browser received until the first
working click, plus the frames of every WebSocket, and SHALL keep for each response its URL, status, protocol and
`Content-Encoding`. It SHALL measure the load cold (a browser with nothing cached) and warm (the same browser, again).

#### Scenario: A response's encoding is recorded

- **WHEN** a server answers a script with `Content-Encoding: br`
- **THEN** the load's raw JSON holds that response with the encoding `br` and the bytes that crossed the wire, and a
  response with no encoding holds none

#### Scenario: The report states the encodings

- **WHEN** a report is written from a run
- **THEN** it lists, for each framework and route, how many of the cold load's responses were encoded with each encoding

### Requirement: The proxy is one, over HTTP/2 and TLS, and compresses nothing

The three apps SHALL be served behind one reverse proxy, over TLS and HTTP/2, whose own response compression is off. The
run SHALL load every app through it before measuring and SHALL fail when any response did not come over HTTP/2.

#### Scenario: A response that is not HTTP/2

- **WHEN** a response of a framework's first load came over another protocol
- **THEN** the run fails naming the framework and the URL

### Requirement: The order of the frameworks is shuffled every round

Each round SHALL run the frameworks in an order drawn from the run's seed and the round number, and SHALL record every
round's order in the run's file.

#### Scenario: Orders vary and can be replayed

- **WHEN** the order is drawn for twenty rounds from one seed
- **THEN** every round runs each framework once, at least four different orders appear, and the same seed draws the
  same order again

### Requirement: Raw data is kept, and a failure is data

The harness SHALL write one JSON file for each framework and round as the round ends, with every load, interaction, heap
and session measurement and every error, SHALL keep the first round as a warm-up that is never counted, and SHALL count
a failed round or load as a failure in the report and not as a number.

#### Scenario: A round that failed

- **WHEN** a round of a framework fails
- **THEN** its file is written with the error, the report counts it as a failed round, and no figure is taken from it

#### Scenario: The warm-up

- **WHEN** a report is written from a run of three rounds
- **THEN** the first round's figures are in the raw data and in no median

### Requirement: Every published number is written by the report writer

`REPORT.md` and the benchmark section of the root README SHALL be written by the harness's report writer from a run's raw
JSON, SHALL show the one placeholder `‹pending›` in every value when no run is published, and SHALL leave no placeholder
when a run is. The committed files SHALL equal the writer's output for the latest published run, or for none.

#### Scenario: A sample result fills every placeholder

- **WHEN** the writer publishes a sample run's raw JSON
- **THEN** neither `REPORT.md` nor the README holds a placeholder, and the headline holds the run's figures

#### Scenario: No run

- **WHEN** the writer is given no run
- **THEN** every value of the report and of the README's section is the placeholder

### Requirement: A run states its environment, and is labelled by where it ran

A run SHALL write an `ENVIRONMENT.md` with the OS, CPU, RAM and the version of the SDK, the runtime, the browser, the
automation, the proxy and eQuantic.UI, and the commit; a run that did not happen on a GitHub-hosted runner SHALL be
labelled as exploratory.

#### Scenario: A run on a person's machine

- **WHEN** a run happens outside GitHub Actions
- **THEN** its environment names the machine as a person's and as exploratory

### Requirement: The benchmark is not part of the main build

The benchmark SHALL have its own solution and its own workflow, SHALL not be listed by the repository's solution, and the
workflow SHALL run only by hand and on a release tag and SHALL commit nothing to the branch it measured.

#### Scenario: The workflow's triggers

- **WHEN** a pull request is opened
- **THEN** the benchmark workflow does not run, and its job uploads the run's results as an artifact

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

### Requirement: A full run publishes itself through a pull request

The benchmark's workflow SHALL open one pull request when a full run ends with its parity held, and SHALL open none for a
quick run, a run whose parity failed or a run that stopped before its report. The pull request SHALL hold the run's folder
without the servers' logs, and `REPORT.md`, `REPORT.json` and the README's section written by the harness's report writer
from the latest run, and nothing else, on a branch named after the run. Its body SHALL carry the README's own table and the
link of the Actions run. It SHALL go into the branch that was measured, or into `main` when a tag was, and nothing SHALL
reach `main` before a person merges it. Only the job that opens it SHALL hold write permissions, and that job SHALL build
nothing.

#### Scenario: A full run ends

- **WHEN** the workflow's full run ends with parity holding
- **THEN** a pull request is open with the run's files and the report written from them, and the run's artifact also holds
  the servers' logs and `REPORT.json`

#### Scenario: A quick run

- **WHEN** the workflow runs with its quick input
- **THEN** the run's artifact is uploaded and no pull request opens

#### Scenario: A run that started before the latest published one

- **WHEN** a run of an older start is published after a newer one was
- **THEN** its folder joins the history, the report and the README's section stay the newer run's, and the pull request says so

#### Scenario: Its checks

- **WHEN** the pull request goes into `main`
- **THEN** its body says that its checks start once a person with write access approves the workflows on its page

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
