- **2026-12-18 · `MapUI` maps the Server Actions, and `AddUI` builds one configuration however many times it is called**:
  the Server Actions are an endpoint `MapUI` maps, `POST /api/_equantic/actions`, anonymous to ASP.NET Core's
  authorization middleware and decided by the SDK's own rule, so `app.UseServerActions()` goes with the public
  `ServerActionsMiddleware`, and the actions run after the app's whole pipeline, wherever it wrote `UseAuthentication`
  and `UseAuthorization`. Measured through the app's own pipeline, the old order answered an `[AllowAnonymous]` action
  401 under a fallback policy, and a signed-in caller of an `[Authorize]` action 401 when the line stood before
  `UseAuthentication`; both now run as the `server-actions` spec always said, and an action that names no requirement is
  still answered 401. `AddUI` finds the `UIOptions` an earlier call registered and runs its lambda on that one object,
  runs only the package registrations no earlier call ran, and registers every service an app may replace with
  `TryAdd`, so a library's second call brings its pages, topics and origins to the app's one configuration and adds no
  second registry, header filter, policy or decorator. The probe of the registrations showed a second call adding 16
  descriptors before and none after.
  A `Use…` method an app and a library both call writes what it writes once: the same endpoint or registration callback,
  head tag, upload policy and Google Tag Manager container; an explicit asset provider wins over a scanned one in any
  order; and the authorization result handler is decorated by every call, so a handler the app registered between a
  library's call and its own still answers a refused navigation 401 or 403. The endpoint resolves the app's authorization
  service from each request's services.
  `PageAttribute.SsrCacheDuration`, `ScriptEndpointExtensions` (both `MapScriptJs`) and the public `MapPages` leave: nothing
  read the first, nothing called the second, and `MapUI` already calls the third. The migration is in the wiki's
  Upgrading page. The defect half of the review's finding on `AddUI`, a second call hanging the handler's resolution, is
  [#2383](https://github.com/eQuantic/equantic-ui/issues/2383). Proposed and archived through OpenSpec
  (`openspec/specs/server-setup`, `openspec/specs/server-actions`), [#2366](https://github.com/eQuantic/equantic-ui/issues/2366).
