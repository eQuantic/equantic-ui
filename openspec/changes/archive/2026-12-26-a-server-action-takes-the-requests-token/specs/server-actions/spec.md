# server-actions Specification Delta

## ADDED Requirements

### Requirement: A Server Action's cancellation token is the request's

An action's parameter of type `CancellationToken`, nullable or not and wherever it stands in the signature, SHALL be
handed the request's token, `HttpContext.RequestAborted`, and SHALL never be read from the request. The stub SHALL
take the token as C# does, SHALL leave it out of the arguments it sends, and cancelling the one a caller passes SHALL
end the request and throw at the caller's `await` an `OperationCanceledException` that carries it. A token cancelled
before the call SHALL send nothing. A call that ends with a cancellation, or with a read or a write of a closed
connection, once its request is gone SHALL be logged as no failure, whether the action or its authorization was running.
The cancellation SHALL leave the endpoint, as any endpoint's does, so where the app gives its requests a time of their own,
with `UseRequestTimeouts` or with a middleware it wrote, whose end cancels the same token, that middleware answers the
caller.

#### Scenario: A page that passes none

- **WHEN** a page calls `Find("tea")` over `Task<string> Find(string word, CancellationToken cancellationToken = default)`
- **THEN** the request's arguments are `["tea"]`, and the action runs with a token that can be cancelled

#### Scenario: A token before another parameter

- **WHEN** an action declares `First(CancellationToken cancellationToken, string word)` and is posted `["tea"]`
- **THEN** `word` is `tea`

#### Scenario: The page cancels

- **WHEN** a page cancels the source whose token it passed, while the action works
- **THEN** the request ends, the page's `await` throws an `OperationCanceledException` whose token is that one, and the
  token the action holds is cancelled

#### Scenario: Beside a stated timeout

- **WHEN** an action states `TimeoutSeconds = 120` and takes a token
- **THEN** its stub hands both, and a wait that runs out first still says the action timed out

#### Scenario: The action stops because its caller left

- **WHEN** a request is aborted and its action throws an `OperationCanceledException`
- **THEN** nothing is logged at warning or above

#### Scenario: The caller leaves while the call is authorized

- **WHEN** a request is aborted while the app's authorization waits on its token
- **THEN** nothing is logged at warning or above, and the action does not run

#### Scenario: The action gives up with its caller waiting

- **WHEN** an action throws an `OperationCanceledException` and its request is not aborted
- **THEN** the answer is 500, and the failure is logged as an error

#### Scenario: The request runs out of the app's own time

- **WHEN** an app calls `UseRequestTimeouts` with a policy of 200 ms and an action works for longer, with a token or
  without one
- **THEN** the answer is 504, as an endpoint of ASP.NET Core's own gives, and no failure is logged

### Requirement: A Server Action's optional parameter keeps its default

The stub SHALL write each parameter with the default C# gives it, a partial method's being the one its definition states,
so a call that leaves the parameter out sends the default. A request that holds fewer arguments than the action takes
SHALL have the default of each one it lacks, no elements for a `params` array, and SHALL be refused with 400, the action
not run, where one of those has none.

#### Scenario: An argument left out

- **WHEN** a page calls `Find("tea")` over `Find(string word, int page = 1, string? sort = "name")`
- **THEN** the request's arguments are `["tea", 1, "name"]`

#### Scenario: A partial action

- **WHEN** an action's definition states `int page = 1`, the half with its body states none, and a page leaves it out
- **THEN** the request's arguments hold 1 for it

#### Scenario: A default that is a constant of the server's

- **WHEN** an action states `int least = Least`, a constant of a `[ServerOnly]` class it reads under `using static`
- **THEN** the page builds, and a call that leaves it out sends the constant's value

#### Scenario: A request without its arguments

- **WHEN** `Delete(int id)` is posted `[]`
- **THEN** the answer is 400 and the action does not run
