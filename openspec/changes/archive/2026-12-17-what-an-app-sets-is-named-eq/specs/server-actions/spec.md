## MODIFIED Requirements

### Requirement: An app allows the origins its pages are served from

An app SHALL allow named origins in `Eq:ServerActions:AllowedOrigins` and with
`UIOptions.AllowServerActionOrigins`, and an action posted from an allowed origin SHALL run. An
allowed origin that is not an absolute `http` or `https` URI with a host and nothing else SHALL stop
the app at start, naming the value.

#### Scenario: An allowed origin

- **WHEN** `https://admin.example` is allowed and an action is posted with that `Origin` to the host `api.example`
- **THEN** it runs

#### Scenario: A malformed origin

- **WHEN** `https://admin.example/login` is allowed
- **THEN** the app does not start, and the error names `https://admin.example/login`

### Requirement: The Server Action endpoint keeps to its contract

The endpoint SHALL refuse with 415 a body that is not JSON, SHALL read every body through the cap
`Eq:ServerActions:MaxRequestBodySize` sets and refuse one past it with 413, SHALL answer a refusal
without the requirements it failed or the id it was given, SHALL log the caller's id without its line
breaks, SHALL answer malformed arguments with 400, SHALL refuse an `UploadedFile` anywhere but an action's
own parameter, and SHALL write a result as the type the action declares.

#### Scenario: A body that is not JSON

- **WHEN** an action is posted as `text/plain`
- **THEN** the answer is 415 and the action does not run

#### Scenario: A result declared as its base

- **WHEN** an action declared to return `Summary` returns a `Detail` with a `Secret`
- **THEN** the response carries the summary's fields and not the secret
