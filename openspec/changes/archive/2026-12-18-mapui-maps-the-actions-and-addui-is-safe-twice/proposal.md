# MapUI maps the Server Actions, AddUI is safe to call twice, and members nothing reads leave

Closes #2366, a sub-issue of #2353 ("The SDK's developer surface is reviewed end to end before 1.0 is tagged"). It
carries three findings of the 1.0 architecture review's trial round (#2354): AR-3, AR-6 and the contract half of AR-1.
The defect half of AR-1 is bug #2383, fixed in its own pull request; this change builds on it (design.md, "How this
meets #2383").

## Why

An app's `Program.cs` holds a line nothing enforces, orders or misses (`app.UseServerActions()`), four public members
that do nothing an app can see (`[Page(SsrCacheDuration = …)]`, two `MapScriptJs`, a public `MapPages` that `MapUI`
already calls), and an `AddUI` that builds a second configuration when a library or a test host calls it again. Each one
is a line that can never be removed after the tag, so it goes now, while the version carries a prerelease label.

## What Changes

- **BREAKING** `app.MapUI()` maps the Server Actions' endpoint (`POST /api/_equantic/actions`), as it already maps the
  uploads' and the server events'. `UIExtensions.UseServerActions` goes, and so does the public `ServerActionsMiddleware`
  (its work becomes an internal endpoint handler). The endpoint runs after every middleware the app wrote, wherever it
  wrote `UseAuthentication`, `UseAuthorization` and `UseRequestLocalization`; it is anonymous to ASP.NET Core's
  authorization middleware, and each action is decided by the SDK's own rule, as today, the app's fallback policy
  included. Migration: delete the line `app.UseServerActions();`.
  What an app sees besides the deleted line, measured (design.md): under a fallback policy that requires a signed-in
  user, an `[AllowAnonymous]` action posted anonymously was answered 401 through the wiki's own pipeline, because
  ASP.NET's middleware challenged the shell's fallback endpoint before the actions' middleware ran; it now runs, as the
  `server-actions` spec always said. A signed-in caller of an app that wrote the line before `UseAuthentication` was
  answered 401; it now runs. An action naming no requirement is still answered 401 under that policy.
- **BREAKING** `PageAttribute.SsrCacheDuration` goes: nothing reads it, and every page is answered
  `Cache-Control: no-store` (#1288). Migration: delete the named argument.
- **BREAKING** `ScriptEndpointExtensions` and its two `MapScriptJs` overloads go: nothing calls them, and their answer
  carries no nonce a strict policy admits. Migration: an app that wrote JavaScript at an address writes
  `app.MapGet(path, …)` itself, which is what the method did.
- **BREAKING** `UIExtensions.MapPages` becomes internal: `MapUI` calls it, and an app that called both mapped every page
  twice. Migration: delete the call; `MapUI` maps the pages.
- `AddUI` is safe to call twice, as ASP.NET Core's own `Add…` are: a second call finds the `UIOptions` the first one
  registered and runs its lambda on that one object, runs only the package registrations that lambda added, and adds no
  second registry, header filter, policy or decorator. Every registration an app may replace is `TryAdd` or
  `TryAddEnumerable`, so an app's own registration wins whether it is written before or after `AddUI`.

What a developer writes after it:

```csharp
builder.Services.AddUI(options => options.ScanAssembly(typeof(Program).Assembly));
builder.Services.AddPartnerPages();   // a library that calls AddUI(o => o.ScanAssembly(its own)): one configuration
…
app.UseStaticFiles();
app.UseAuthentication();              // wherever the app puts them: the actions run after both
app.UseAuthorization();
app.MapUI();
```

## Capabilities

### New Capabilities

- `server-setup`: the two calls an app writes for the server, `AddUI` and `MapUI`: one configuration however many times
  `AddUI` is called, an app's own registration winning over the SDK's, and `MapUI` mapping everything the browser calls.

### Modified Capabilities

- `server-actions`: the Server Action endpoint is mapped by `MapUI`, runs after the app's whole pipeline, and is decided
  by the SDK's rule under the app's fallback policy, anonymous to the authorization middleware.

## Impact

- **Parts reached:** `eQuantic.UI.Server` (`UIExtensions.AddUI`, `MapUI`, `MapPages`, `UseServerActions`,
  `ServerActionsMiddleware`, `ScriptEndpointExtensions`, `NavigationAuthorizationResultHandler`, `UIOptions`),
  `eQuantic.UI.Primitives` (`PageAttribute`), the `equantic-app` template, the samples `DefaultUIDashboard` and
  `SharedLibrary.Web`, `benchmarks/apps/equantic-ui`, `tests/HydrationSite`, the Server tests, CLAUDE.md, the wiki.
  Not reached: eqc, the runtime (the client posts to the same address), the web realizer, Photon, the SDKs' MSBuild.
- **Public surface moves** (contract class, `PublicAPI.Unshipped.txt`): in `eQuantic.UI.Server`, `*REMOVED*` lines for
  `UseServerActions`, `MapPages`, `ScriptEndpointExtensions` and both `MapScriptJs`, and `ServerActionsMiddleware` with
  its constructor and `InvokeAsync`; in `eQuantic.UI.Primitives`, `PageAttribute.SsrCacheDuration` get and set. Nothing
  is added.
- **Developer surface** (`tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`): does not move. No MSBuild
  property, configuration section or template parameter changes; the template's `Program.cs` loses a line, which is
  content, not a parameter.
- **Migration lines** (the wiki's Upgrading page, English and Portuguese, the two it is written in): delete
  `app.UseServerActions();`; delete `SsrCacheDuration = …` from `[Page]`; replace `MapScriptJs(path, f)` with
  `MapGet(path, …)`; delete `MapPages()`.

## Principles

- Follows **9** (the structural fix and the mechanism .NET already has): the order is enforced by routing, which ASP.NET
  Core already runs, instead of a sentence in the wiki; `TryAdd` and one options object are how ASP.NET's own `Add…`
  are idempotent.
- Follows **13** (in preview, break freely and leave nothing behind): five members leave with no forwarder and no
  `[Obsolete]`, every call site in the tree is fixed, and the breaks go to the Upgrading page.
- Follows **3** (the experience is .NET's own): an `Add…` safe to call twice and an endpoint ordered by routing are what
  a .NET developer already expects.
- Follows **1** (a developer never writes a platform artifact) by removing a pipeline incantation whose order only the
  wiki stated.
- Bends none.
