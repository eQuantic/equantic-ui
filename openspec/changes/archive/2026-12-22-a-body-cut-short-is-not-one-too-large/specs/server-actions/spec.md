## MODIFIED Requirements

### Requirement: The Server Action endpoint keeps to its contract

The endpoint SHALL refuse with 415 a body that is not JSON, SHALL read every body through the cap
`Eq:ServerActions:MaxRequestBodySize` sets and refuse one past it with 413, SHALL answer a body the
server could not read whole with the status the server gives it, its log saying what the server found
wrong with it and never that it was past the limit, SHALL answer a refusal
without the requirements it failed or the id it was given, SHALL log the caller's id without its line
breaks, SHALL answer malformed arguments with 400, SHALL refuse an `UploadedFile` anywhere but an action's
own parameter, and SHALL write a result as the type the action declares.

#### Scenario: A body that is not JSON

- **WHEN** an action is posted as `text/plain`
- **THEN** the answer is 415 and the action does not run

#### Scenario: A result declared as its base

- **WHEN** an action declared to return `Summary` returns a `Detail` with a `Secret`
- **THEN** the response carries the summary's fields and not the secret

#### Scenario: A body cut short

- **WHEN** a request announces 251 bytes, sends 35 and closes the connection
- **THEN** it is answered 400, and the log says that the body ended before the 251 bytes it announced

#### Scenario: A body that comes too slowly

- **WHEN** a request announces 251 bytes and stops sending until the server gives up waiting
- **THEN** it is answered 408, and the log says that it came too slowly

#### Scenario: A body past the limit that announces no length

- **WHEN** a chunked request sends more than the limit
- **THEN** it is answered 413, and the log names the limit
