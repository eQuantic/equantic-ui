# Design

## Prior art

The question is about none of Flutter's three trees: it is the host under them, the layer that sets the app up before
the first `Widget` is built and answers the requests a page sends.

- **Flutter** has no request pipeline to order and no container to register into. Its one global set-up is idempotent by
  construction: `WidgetsFlutterBinding.ensureInitialized()` creates the binding only when there is none
  (`packages/flutter/lib/src/widgets/binding.dart`, `if (WidgetsBinding._instance == null) WidgetsFlutterBinding();`).
  The idea taken: the set-up call finds what an earlier call made, and makes it only when nothing did. It says nothing
  about endpoints.
- **.NET MAUI** has no request pipeline either. Its builder registers its defaults with `TryAdd` and `TryAddEnumerable`
  (`src/Core/src/Hosting/MauiAppBuilder.cs`, `TryAddEnumerable(… IMauiInitializeService, MauiCoreInitializer …)`,
  `TryAdd(… ILoggerFactory, NullLoggerFactory …)`), so an app's own registration stands.
- **ASP.NET Core, the real prior art.**
  - *An endpoint, not a middleware.* Everything ASP.NET maps for a framework is an endpoint the app maps with one call:
    `MapRazorComponents<App>()`, `MapHub<T>(pattern)`, `MapControllers()`. None asks the app to place a middleware in an
    order. Routing runs every middleware the app wrote before the endpoint (`WebApplication` puts `UseRouting` first and
    the endpoints last), so the order is the framework's, not a sentence in a guide. Where order still matters, ASP.NET
    makes the mistake fail: `EndpointMiddleware` throws when an endpoint carries authorization, CORS or antiforgery
    metadata and the middleware for it did not run, naming the missing call (`src/Http/Routing/src/EndpointMiddleware.cs`,
    `ThrowMissingAuthMiddlewareException` and its two siblings). Its test of "authorization metadata" is
    `AuthorizationMetadataHelper.HasAuthorizationMetadata`: an `IAuthorizeData`, an `AuthorizationPolicy` or an
    `IAuthorizationRequirementData`. `IAllowAnonymous` is not one, so an anonymous endpoint never throws for want of
    `UseAuthorization`; and `AuthorizationMiddleware` lets an endpoint carrying `IAllowAnonymous` through without asking
    the policy or `IAuthorizationMiddlewareResultHandler` (`src/Security/Authorization/Policy/src/AuthorizationMiddleware.cs`).
  - *Mapping twice.* `MapRazorComponents` and `MapControllers` find the data source an earlier call added
    (`GetOrCreateDataSource`), and refuse to map when their `Add…` was not called (`EnsureRazorComponentServices`, a
    marker service; `MapHub` the same with `SignalRMarkerService`).
  - *Registering twice.* `AddRazorComponents` registers every service with `TryAdd…` and hands its lambda to
    `services.Configure(configure)`, so a second call adds the lambda and nothing else, and both lambdas run on one options
    object (`src/Components/Endpoints/src/DependencyInjection/RazorComponentsServiceCollectionExtensions.cs`).
    `AddMvcCore` is the exact shape this change needs, an `Add…` whose options object the app and libraries add to: it
    looks for the `ApplicationPartManager` an earlier call left in the collection (`GetServiceFromCollection<T>`, the last
    descriptor's `ImplementationInstance`), makes one only when there is none, registers it with `TryAddSingleton`, and
    every call after adds its parts to that one manager (`src/Mvc/Mvc.Core/src/DependencyInjection/MvcCoreServiceCollectionExtensions.cs`).
  - *What it costs the people who use it.* Nothing to learn: an app writes `Add…` and `Map…`, and a library may call the
    same `Add…` again. What ASP.NET still leaves to the app is the order of the middleware it writes itself
    (`UseAuthentication` before `UseAuthorization`), and that is checked where it matters.
- **What this design does differently.** It takes ASP.NET's two answers as they are: the actions become an endpoint
  `MapUI` maps, and `AddUI` finds its options object as `AddMvcCore` finds its part manager. What it adds is the reason
  the endpoint is anonymous to ASP.NET's middleware: the SDK decides each action by its own rule (a method's `[Authorize]`
  closes its component's `[AllowAnonymous]`, which ASP.NET's middleware would open), and it already applies the app's
  fallback policy per action. Measured below, this makes the app's real pipeline answer the way the
  `server-actions` spec already says it does, which today it does not.

## How it works today, measured

A file-based program (a scratch measurement, outside the repository) over the Server project built from `origin/main`
at `050774e82`, without #2383's fix, sends four
calls to one component's three actions (`[AllowAnonymous]`, nothing, `[Authorize]`) through six pipelines, the app
having a header scheme and a fallback policy that requires a signed-in user (the last pipeline has neither). The
"endpoint" pipelines map the current middleware's handler as `MapPost("/api/_equantic/actions", …).AllowAnonymous()`,
which is the shape this change gives it.

Status codes, measured on Kestrel (an anonymous caller unless "user"):

| Pipeline | anonymous, `[AllowAnonymous]` | anonymous, names nothing | user, `[Authorize]` | anonymous, `[Authorize]` | `GET` |
|---|---|---|---|---|---|
| today: `UseAuthentication`, `UseAuthorization`, `UseServerActions`, `MapUI` (the wiki's order) | **401** | 401 | 200 | 401 | 401 |
| today, the line forgotten: `UseAuthentication`, `UseAuthorization`, `MapUI` | 401 | 401 | **404** (the shell) | 401 | 401 |
| today, the line first: `UseServerActions`, `UseAuthentication`, `UseAuthorization`, `MapUI` | 200 | 401 | **401** (no user read) | 401 | 401 |
| endpoint: `UseAuthentication`, `UseAuthorization`, `UseAntiforgery`, endpoint, `MapUI` | 200 | 401 | 200 | 401 | 401 |
| endpoint, the auth middleware written after `MapPost` | 200 | 401 | 200 | 401 | 401 |
| endpoint, no fallback policy, no auth middleware written | 200 | 200 | 200 | 401 | 404 |

What it says:

- **The documented order breaks the spec today.** `server-actions` says an `[AllowAnonymous]` action "still runs" under
  a fallback policy. Through the wiki's pipeline it is answered 401: routing matched the shell's fallback endpoint for
  the actions' address, ASP.NET's `AuthorizationMiddleware` applied the fallback policy to that endpoint and challenged,
  and the middleware never ran. The spec's scenario is tested on the middleware alone
  (`ServerActionAuthorizationRuleTests` constructs it), never through `UseAuthorization`, which is how it passed. As an
  anonymous endpoint, the action is decided by the SDK's rule only, and the spec holds through the real pipeline.
- **The forgotten line** answers a signed-in caller 404 with the shell, as AR-3 read; under a fallback policy, an
  anonymous caller gets the challenge first, which hides the cause further.
- **The line written first** reads no user: a signed-in caller of an `[Authorize]` action is answered 401.
- **As an endpoint, the order of the app's middleware stops mattering**, the antiforgery middleware passes it, and an
  app with no authorization middleware of its own gets no `EndpointMiddleware` exception (it carries `IAllowAnonymous`
  only). `WebApplication` adds `UseAuthentication` and `UseAuthorization` by itself when their services are registered
  and the app wrote neither (`src/DefaultBuilder/src/WebApplicationBuilder.cs`, read), which is the last row's case.
- **A `GET`** is answered as today in every shape, by the fallback endpoint (404, or the fallback policy's 401).

`AddUI` once and twice, on a bare `ServiceCollection` with logging, the same lambda each time:

| | one call | two calls |
|---|---|---|
| descriptors | 77 | 94 (+17) |
| `UIOptions` | 1 | 2 |
| `IServerActionRegistry` | 1 | 2 |
| `IStartupFilter` | 2 | 3 (`PoweredByHeader` twice) |
| `IAuthorizationMiddlewareResultHandler` (non-keyed and keyed) | 2 | 3 |
| resolving `IAuthorizationMiddlewareResultHandler`, no handler of the app's | returns | **does not return in 5 s** (#2383) |
| the app's `IServerActionRegistry` registered first, then one `AddUI` | the SDK's resolves, not the app's | |

The review's probe (`scripts/registration-probe.cs`, on `WebApplication.CreateBuilder`'s services in Development)
counted +18 for the second call (#2383's body); where the one descriptor of difference from this bare collection comes
from is not measured. The probe is re-run as the baseline of group 1 of the tasks. For comparison, ASP.NET's own `Add…` called twice on a bare collection add: `AddRazorComponents()` 0,
`AddResponseCompression()` 0, `AddAuthorization()` 1, `AddControllers()` 3, `AddSignalR()` 6 (measured). ASP.NET does
not hold every `Add…` to "a second call adds nothing"; what all of them hold is one configuration and services that
resolve. This design takes the stricter bar `AddRazorComponents` meets, because the test of it is one comparison of two
collections and nothing in `AddUI` needs a second descriptor. That both `AddRazorComponents` lambdas run on one options
object is read from its source (`services.Configure(configure)`), not measured: the measurement resolved the options
on a bare collection without `IConfiguration` and failed before running them.

## Decisions

### D1. `MapUI` maps the actions' endpoint, and `UseServerActions` goes (AR-3)

`MapUI` maps `POST /api/_equantic/actions` beside the uploads' and the events', with `AllowAnonymous()`. The handler is
today's middleware body without `next`: an internal `ServerActionsEndpoint` (named as `UploadEndpoints` and
`ServerEventsEndpoints` are) with one method that answers the request. `ServerActionsMiddleware` and `UseServerActions`
leave the public surface; nothing is kept beside them.

Every guard of today stays in the handler, in its order, and none moves to endpoint metadata:

| Guard | Where it is today | After |
|---|---|---|
| another site refused (403), origins from `EQuantic:ServerActions:AllowedOrigins` and `AllowServerActionOrigins`, reloaded live | handler | handler, unchanged |
| JSON only (415) | handler | handler |
| body cap `MaxRequestBodySize` (413), Content-Length and the read itself | handler | handler |
| unknown id (404 JSON, id not echoed) | handler | handler |
| per-action authorization (401/403) by `IServerActionAuthorizationService`, the app's fallback policy per action | handler | handler; the endpoint is `AllowAnonymous` so ASP.NET's middleware never decides an action |
| arguments validated (400 problem) | handler | handler |
| deserialization allow-list | handler | handler |
| the request's culture | the app's `UseRequestLocalization`, wherever it was relative to `UseServerActions` | the app's `UseRequestLocalization`, always before the endpoint |

Why `AllowAnonymous` and not the endpoint's own authorization: ASP.NET's middleware lets any `[AllowAnonymous]` open an
endpoint, while the SDK's rule lets a method's `[Authorize]` close its component's `[AllowAnonymous]`
(`ServerActionAuthorizationService`), and the endpoint is one for every action, so no metadata on it can say which
action a body names. The uploads' and the events' endpoints are anonymous for the same reason (`UploadEndpoints`,
`ServerEventsEndpoints`). It also means `EndpointMiddleware` never throws for an app that wrote no `UseAuthorization`
(no `IAuthorizeData` on it), and `AuthorizationMiddleware` never resolves `IAuthorizationMiddlewareResultHandler` for
an action.

No antiforgery metadata: the endpoint takes a JSON body and refuses another content type and another site before
reading it (#678, #1291), which is the defence a form token gives a form; a `RequestDelegate` endpoint gets no
antiforgery metadata by itself, and the app's `UseAntiforgery` passes it (measured: the "endpoint" pipeline has
`UseAntiforgery`).

A `GET` to the address is answered as today, by the fallback endpoint (measured: 404, or the fallback policy's 401),
since the endpoint takes `POST` only.

### D2. `AddUI` finds the configuration an earlier call made (AR-1, contract half)

`AddUI` looks for the `UIOptions` already in the collection, as `AddMvcCore` looks for its part manager (the last
non-keyed descriptor's `ImplementationInstance`). With none, it makes one and registers it. Then it runs the call's
lambda on that one object, and runs the package registrations the lambda added that no earlier call ran (each one runs
once: `UIOptions` keeps which it has run, internally). Every service registration is `TryAdd…` or `TryAddEnumerable`, so
a second call adds no descriptor. The six the review named move:

| Registration | Today | After |
|---|---|---|
| `UIOptions` | `AddSingleton(options)`, a new one per call | found or made once |
| `IServerActionRegistry` | `AddSingleton` factory, per call | `TryAddSingleton` factory, reading the one `UIOptions.AssembliesToScan` at its first resolution |
| `PoweredByHeader` | `AddTransient<IStartupFilter>` per call, decided by `DisablePoweredByHeader` at the call | `TryAddEnumerable`, and the filter reads `DisablePoweredByHeader` when the app starts, so a later call can still turn it off |
| `ContentSecurityPolicy` | `AddSingleton` (in the package registration) | `TryAddSingleton` |
| `SecurityHeaders` | `AddTransient<IStartupFilter>` | `TryAddEnumerable` |
| `ServerTopicAuthorizer` | `AddSingleton(new …([.. _templates]))`, a copy taken at the call | `TryAddSingleton` factory reading the builder's templates at first resolution |

The options chains (`AddOptions<ServerActionsOptions>().BindConfiguration(…).Configure(…).ValidateOnStart()`, its
`FrameHostOptions` and `ContentSecurityPolicyOptions` siblings, `AddResponseCompression`, the compression levels,
`AddAuthorization`, `AddHttpContextAccessor`, `AddRequestRoute`) are registered by the call that
made the `UIOptions`, and by no other (the decorator is the exception: every call decorates, D2 below). Their `Configure` lambdas already read the one `UIOptions` when the options are
first asked for, so a later call's origins arrive without registering anything again. Rejected: rewriting each chain
as an `IConfigureOptions` class added with `TryAddEnumerable`, which is idempotent without the "which call made it"
test, but rewrites by hand what `BindConfiguration` gives (the reload token the origins test depends on) and what
`ValidateOnStart` gives. .NET's mechanism is kept; the test that gates it is the same one `AddMvcCore` makes.

The rule this gives every part of the SDK: **a registration reads the one configuration when it is first resolved,
never at the call that registered it.** The tree already holds it in places (`ServedFonts`, `ShellResources`, the
theme controller, `UploadPolicies`: "Read when the first upload arrives, after every Accept the app's AddUI made"). It
does not yet hold it in: `PoweredByHeader` (`DisablePoweredByHeader` read at the call), `ServerEventsBuilder.Register`
(its configurations, templates, handlers and backplane are copied when the first call runs it), and
`UploadsBuilder.Register` (its configurations and storage). A second call's `UseServerEvents(e => e.Topic(…))` lands in
the same builder (`UseServerEvents` keeps one builder already) and, unless the builder is read lazily, after its
registration ran. Each of these is a task, held by a test whose second `AddUI` makes the setting.

`UseCultureRoutes` adds a package registration every time it is called, with the map of that call. A library has no
business choosing an app's languages, so a second call is the app's own mistake; the registration reads
`UIOptions.CultureRoutes` at first resolution and is added once, so the last map wins in both places.

An app's own registration wins: one made before `AddUI` stands (every registration is `TryAdd`), one made after
replaces the SDK's (it is the last). The one exception is the decorator, which wraps the handler the app registered
before an `AddUI` call, in every call, and is replaced by one registered after the last (#673), and stays so.

### D3. What nothing reads leaves (AR-6)

- `PageAttribute.SsrCacheDuration`: the declaration is the only place in the tree that names it (searched: source,
  tests, samples, wiki, eqc), and every page is answered `Cache-Control: no-store` (#1288). Removed, not implemented:
  a page's document carries a per-request nonce and per-user state, so caching it is a separate design (output caching
  by the app's own `OutputCache` policy), not a property that was forgotten.
- `ScriptEndpointExtensions.MapScriptJs`, both overloads, and the class: called by nothing in the tree or the wiki; the
  answer is JavaScript the app writes as a C# string (principle 1), with no nonce a strict policy admits. Removed; an app
  that wants it writes `MapGet`, which is all the method did.
- `UIExtensions.MapPages`: internal. `MapUI` calls it; an app that called both mapped every page twice, an ambiguous
  match on every route.

### How this meets #2383

#2383 is the bug's half of AR-1, and its pull request (`fix/a-second-addui-decorates-the-handler-once`, commit
`c1f23cda2`, not on `main` when this was written) fixes it where it lives: `NavigationAuthorizationResultHandler.Decorate`
recognises its own factories (`OverTheApps`, `OverTheFrameworks`) and returns, so it never wraps itself, with
`AddUITwiceResultHandlerTests` failing by timeout on the old shape. That is the bug's: `Decorate` is idempotent by
itself.

This change's half is that a second `AddUI` leaves the decoration as one call leaves it: every call runs `Decorate`,
whose guard (#2383) returns while the SDK's handler is the last one registered, so two calls leave one decorator
descriptor and the same descriptors as one call. The change does not edit `Decorate`, does not remove its guard, and
does not duplicate its test. This change is applied after #2383 merges (tasks, group 0).

One case the design first answered the other way, and the gate review changed: an app that registers its own handler
BETWEEN a library's `AddUI` and its own. The two calls cannot be told apart by the second one, which sees an app
handler registered last. Leaving it alone (decorating only in the first call) made a handler the app registered before
ITS OWN call replace the decorator, and a refused client navigation was answered by a redirect where the SDK promises
401 or 403 (#673). Every call decorates, so the app's handler is wrapped, as one registered before the first call is,
and one registered after the last call still replaces the SDK's. The scenario is in the spec.

## Risks and trade-offs

- **Authorization order (the main one).** Today the actions answer where the app put `UseServerActions`. After, they
  answer after the app's whole pipeline, and ASP.NET's authorization middleware lets them through untouched
  (`IAllowAnonymous`), so the SDK's rule is the only one that decides an action. Measured (table above): an app that
  wrote `UseServerActions` before `UseAuthentication` answered a signed-in caller of an `[Authorize]` action 401; after,
  the user is read. An app whose fallback policy requires a signed-in user had every anonymous action challenged,
  `[AllowAnonymous]` ones included; after, `[AllowAnonymous]` runs and an action naming nothing is still answered 401,
  by the SDK's rule. Nothing that was refused for a reason the SDK's rule holds becomes open: the one thing that opens
  is an action its author marked `[AllowAnonymous]`, under a fallback policy, which the spec always said runs. The risk
  that remains is an app relying on ASP.NET's middleware to refuse an action the SDK's rule would let through, and
  there is none: with no requirement the SDK's rule applies the same fallback policy, and with a requirement it applies
  that requirement (`RequestAuthorization.DecideAsync`). The pipeline tests (tasks 2.1) hold each row, and the most
  plausible wrong fix (the endpoint without `AllowAnonymous`) fails the `[AllowAnonymous]` one. The behaviour change
  goes in the Upgrading notes.
- **A handler of the app's that succeeds for an anonymous endpoint.** The actions' endpoint carries `AllowAnonymous`
  and a policy is evaluated with the `HttpContext` as its resource, as the uploads' and the events' endpoints do. An
  app's `IAuthorizationHandler` that succeeds when the endpoint has `IAllowAnonymous` (a known workaround for a global
  requirement) now passes every `[Authorize(Policy = …)]` action. The resource is not changed here; the app with such a
  handler checks it, and the Upgrading notes say so.
- **The authorization result handler is no longer asked for an action.** Today, a refused action under the fallback
  policy was answered by `IAuthorizationMiddlewareResultHandler` (the challenge: a redirect to sign-in for a cookie
  scheme); after, the SDK answers it with its JSON 401 or 403, which is what the runtime's client reads. An app's own
  handler stops seeing actions; it still sees pages and navigations.
- **A middleware of the app's that runs after `UseServerActions` today** (a check on every `/api/*` request, a status
  code page) now runs before every action. That is the point of the change, and it is named in the notes.
- **The logger category changes** from `eQuantic.UI.Server.ServerActionsMiddleware` to the handler's name. An app that
  set its level in `Logging:LogLevel` loses it silently. Named in the Upgrading notes. It is not on the developer
  surface baseline (a category is not a section the source binds).
- **Endpoint conventions.** As an endpoint, the actions could take an app's rate-limiting or CORS policy, but `MapUI`
  returns `IEndpointRouteBuilder`, which carries no convention. Not done here (open question 1). An app's global
  limiter applies, as it applied to the middleware.
- **Two calls mapping.** `MapUI` called twice maps everything twice, as before; ASP.NET's `GetOrCreateDataSource` would
  answer it, and it is out of scope (open question 2).
- **The bug's branch moves.** If #2383's fix lands in another shape, D2's "decorator registered once" still holds; only
  the "How this meets #2383" paragraph's commit reference goes stale.

## Open questions

1. Should the actions' endpoint take the app's conventions (`RequireRateLimiting`, a CORS policy), through a
   `UIOptions` hook like `ServerEventsBuilder.ConfigureEndpoints`, or by `MapUI` returning a convention builder as
   `MapRazorComponents` does? Either is additive and can follow.
2. Should `MapUI` be safe to call twice, as `MapRazorComponents` is? Today a second call makes every route ambiguous.
3. `MapUI` without `AddUI` fails with "No service for type `UIOptions`". `MapRazorComponents` names the missing
   `AddRazorComponents`. Worth the same sentence, in a follow-up.

## Size

The issue carries 8 points. The design reads as 13: AR-3 is about 5 (the endpoint, the middleware made internal, six
pipeline tests, thirteen test files moved, five call sites, four wiki pages in five languages), the contract half of
AR-1 about 5 (the options found, the builders of the events, the uploads and the policy read lazily, seven tests), AR-6
about 1, and the Upgrading notes in two languages the rest. Splitting AR-1's half into its own pull request would bring
each under 8, at the cost the issue names: `UIExtensions.cs` touched twice.
