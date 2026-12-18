## ADDED Requirements

### Requirement: MapUI maps the Server Actions after the app's whole pipeline

`MapUI` SHALL map the Server Action endpoint, `POST /api/_equantic/actions`, and an app SHALL write no other call for
its actions to be answered. The endpoint SHALL run after every middleware the app wrote, in whatever order the app
wrote it, so the request's user, culture and every other middleware's work are what the action sees. The endpoint SHALL
be anonymous to ASP.NET Core's authorization middleware, so each action is decided by the SDK's rule alone (the app's
fallback policy standing for an action that names no requirement), and an app that wrote no `UseAuthorization` SHALL
have its actions answered without an error. A request to the address with another method SHALL be answered as an
unknown route is.

#### Scenario: AddUI and MapUI, and nothing else

- **WHEN** an app writes `AddUI(o => o.ScanAssembly(…))` and `app.MapUI()`, and a page posts one of its actions
- **THEN** the action runs and the answer is 200 with its result, where a pipeline without the former
  `UseServerActions` answered 404 with the app's shell

#### Scenario: Authentication written after where the actions were

- **WHEN** an app writes `UseAuthentication` and `UseAuthorization` after every other line of its pipeline, and a
  signed-in caller posts an action marked `[Authorize]`
- **THEN** the action runs for that caller

#### Scenario: The fallback policy, through the app's own pipeline

- **WHEN** the app's fallback policy requires a signed-in user, the app writes `UseAuthentication` and
  `UseAuthorization`, and an anonymous caller posts an action marked `[AllowAnonymous]` and one that names no
  requirement
- **THEN** the first runs and the second is answered 401, by the SDK's rule

#### Scenario: No authorization middleware

- **WHEN** an app with no authentication, no fallback policy and no `UseAuthorization` posts an action that names no
  requirement
- **THEN** the action runs and nothing throws

#### Scenario: The app's antiforgery middleware

- **WHEN** an app writes `UseAntiforgery` and posts an action
- **THEN** the action runs: the endpoint carries no antiforgery metadata, and refuses another site by its origin

#### Scenario: Another method

- **WHEN** a caller sends `GET /api/_equantic/actions` to an app with no fallback policy
- **THEN** the answer is the app's 404 page, as for any unknown route

#### Scenario: A scoped authorization service

- **WHEN** an app registers its `IServerActionAuthorizationService` as scoped, or with a scoped dependency, in an
  environment whose host validates scopes, and posts an action
- **THEN** the action runs: the endpoint resolves the service from the request's services, never once from the root
