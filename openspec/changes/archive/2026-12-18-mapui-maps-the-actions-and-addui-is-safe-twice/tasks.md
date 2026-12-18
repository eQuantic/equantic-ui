## 0. Before the first line

- [x] 0.1 Start only once #2383's fix (`fix/a-second-addui-decorates-the-handler-once`) is on `main`, and merge `main`
      into this branch: the decorator's guard and `AddUITwiceResultHandlerTests` are the bug's, and this change neither
      edits `NavigationAuthorizationResultHandler.Decorate` nor repeats its test (design.md, "How this meets #2383")
- [x] 0.2 Run `scripts/registration-probe.cs` (from `origin/docs/the-architecture-review-is-a-skill`) on the Debug build
      of that `main`, and keep its `AddUI` section as the baseline the tests of group 1 are read against: the
      descriptors one call adds, what a second call adds, and every resolution

## 1. AddUI builds one configuration (AR-1, the contract half)

- [x] 1.1 Write the tests first, in `tests/eQuantic.UI.Server.Tests/AddUITwiceTests.cs`, each failing on `main` with
      #2383 merged: the same `AddUI` twice leaves the descriptors of one call (compare the two collections' descriptors
      by service type, lifetime, key and implementation); a library's second call brings its assembly's pages and
      actions; both lambdas' `UseServerEvents` topics are subscribable and the events' services are registered once;
      `DisablePoweredByHeader` set by the second call removes the header from a real response; an origin allowed by
      the second call runs an action through a real `TestServer`; the app's `IServerActionRegistry` registered first
      resolves; the app's `IAuthorizationMiddlewareResultHandler` registered between a library's call and the app's own resolves, within a bound
      (a timeout, as #2383's test), wrapped by the SDK's, and a refused navigation is answered 401
- [x] 1.2 `AddUI` finds the `UIOptions` already in the collection (the last non-keyed descriptor's
      `ImplementationInstance`, as `AddMvcCore` finds its `ApplicationPartManager`), makes and registers one only when
      there is none, runs the lambda on it, and runs only the package registrations no earlier call ran (an internal
      record on `UIOptions` of which ran)
- [x] 1.3 The registrations that are not `TryAdd` today and cannot be (the options chains of `ServerActionsOptions`,
      `FrameHostOptions` and `ContentSecurityPolicyOptions`, `AddResponseCompression` and the compression levels,
      `AddAuthorization`, `AddHttpContextAccessor`, `AddRequestRoute`) are made by the call that made the `UIOptions`,
      and by no other; the decorator is run by every call, and leaves the SDK's handler alone while it is the last one
- [x] 1.4 `IServerActionRegistry` is `TryAddSingleton`, its factory reading `AssembliesToScan` at its first resolution
- [x] 1.5 `PoweredByHeader` is `TryAddEnumerable` and reads `DisablePoweredByHeader` when the app starts; the asset
      provider loops stay on every call, with `TryAdd`
- [x] 1.6 In the package registrations: `ContentSecurityPolicy` `TryAddSingleton`, `SecurityHeaders` `TryAddEnumerable`
      (`UIOptions.UseContentSecurityPolicy`); `ServerEventsBuilder.Register` reads its configurations, templates,
      handlers and backplane when they are resolved (`ServerTopicAuthorizer` a `TryAddSingleton` factory, one `Configure`
      reading the list, the handlers and the backplane read from the builder), so a later call's `UseServerEvents` is
      honoured; `UploadsBuilder.Register` the same for its configurations and storage; `UseCultureRoutes` adds its
      registration once and it reads `CultureRoutes` at first resolution
- [x] 1.7 Correct the comment that promised "Once, however many times AddUI is called" of the compression filter alone,
      and every XML doc of `AddUI` and `UIOptions` that says a call registers something, to say what this change makes
      true
- [x] 1.8 Prove it: each test of 1.1 fails with the change reverted and with the most plausible wrong fix (a "first call"
      flag that skips the lambda of the second call: the library's pages and topics go missing), and passes with it;
      run `scripts/registration-probe.cs` again and record that a second `AddUI` adds nothing and every service
      resolves; run the whole Server suite (`--blame-hang`)

## 2. MapUI maps the Server Actions (AR-3)

- [x] 2.1 Write the pipeline tests first, in `tests/eQuantic.UI.Server.Tests/ServerActionEndpointTests.cs`, through a
      real `WebApplication` on `TestServer`, one per scenario of the `server-actions` delta: `AddUI` and `MapUI` alone run
      an action (fails on `main`: 404 with the shell); authentication written last still reads the user (fails on
      `main` with the line written first: 401); the fallback policy through `UseAuthentication` and `UseAuthorization`
      runs `[AllowAnonymous]` and answers 401 for an action naming nothing (fails on `main` in the wiki's own order:
      `[AllowAnonymous]` answered 401); no authorization middleware runs an action and throws nothing; `UseAntiforgery`
      passes it; `GET` is the 404 page. The design's measurement table is the expected matrix, row by row
- [x] 2.2 `ServerActionsMiddleware` becomes the internal `ServerActionsEndpoint` (its body without `next`), in a file of
      its own; `ServerActionRequest`, the file's second type, moves to its own file, and the line
      `src/eQuantic.UI.Server/ServerActionsMiddleware.cs  2` leaves
      `tests/eQuantic.UI.Compiler.Tests/Coverage/one-type-per-file.baseline.txt` (regenerated with
      `EQ_UPDATE_ONE_TYPE_BASELINE=1`, a removal)
- [x] 2.3 `MapUI` maps `POST /api/_equantic/actions` to it with `AllowAnonymous()`, beside the uploads' and the events'
      endpoints, with a comment saying why it is anonymous (the SDK's rule, the fallback policy per action) and why it
      carries no antiforgery metadata
- [x] 2.4 `UIExtensions.UseServerActions` is deleted; nothing replaces it
- [x] 2.5 The tests that construct the middleware (`ServerActionScopeTests`, `ServerActionDictionaryTests`,
      `ServerActionAccessorTests`, `ServerActionHardeningTests`, `ServerActionDeserializationTests`,
      `ServerActionOriginTests`, `Authorization/ServerActionAuthorizationRuleTests`) construct the endpoint, with their
      `ILogger<ServerActionsMiddleware>` recorders retyped; the ones that call `app.UseServerActions()`
      (`ServerActionCultureTests`, `ServerActionValidationEndpointTests`, `ServerActionOriginTests` twice,
      `Uploads/UploadsApp.cs`, `Uploads/UploadsTests.cs`) call `app.MapUI()` instead, and none asserts less than it did
- [x] 2.6 Prove it: the tests of 2.1 fail on `main` and with the most plausible wrong fix (the endpoint mapped without
      `AllowAnonymous`: the fallback scenario answers 401 to `[AllowAnonymous]`), and pass; the whole Server suite and the
      `HydrationSite` browser suite pass; the dashboard sample's sign-in and an action run in a browser with the line gone

## 3. What nothing reads leaves (AR-6)

- [x] 3.1 `PageAttribute.SsrCacheDuration` deleted, with its XML doc
- [x] 3.2 `ScriptEndpointExtensions.cs` deleted
- [x] 3.3 `UIExtensions.MapPages` internal, and its doc says `MapUI` is the call
- [x] 3.4 Prove it: the tree builds with no warning; a search of source, tests, samples, benchmarks, templates and the
      wiki finds none of the three names

## 4. The public surface

- [x] 4.1 `src/eQuantic.UI.Server/PublicAPI.Unshipped.txt` gains `*REMOVED*` lines for `UIExtensions.UseServerActions`,
      `UIExtensions.MapPages`, `ScriptEndpointExtensions`, both `MapScriptJs`, `ServerActionsMiddleware`, its
      constructor and `InvokeAsync`; `src/eQuantic.UI.Primitives/PublicAPI.Unshipped.txt` for
      `PageAttribute.SsrCacheDuration` get and set; written with `./scripts/public-api.sh update` and the diff read
- [x] 4.2 `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt` does not move: run `DeveloperSurfaceContractTests`
      and confirm
- [x] 4.3 Prove it: the build of every contract project passes RS0016/RS0017, and `NoOldShapeSurvivesTests` passes

## 5. Every call site

- [x] 5.1 The template: `src/eQuantic.UI.Templates/templates/equantic-app/Program.cs` loses `app.UseServerActions();`;
      instantiate it with `dotnet new equantic-app` from the local pack and post an action in a browser
- [x] 5.2 The samples: `samples/DefaultUIDashboard/Program.cs`, `samples/SharedLibrary/SharedLibrary.Web/Program.cs`
- [x] 5.3 The benchmarks: `benchmarks/apps/equantic-ui/Program.cs` (and the `equantic-ui-benchmarks` repository, when it
      takes this release, named in the Upgrading notes)
- [x] 5.4 The tests' hosts: `tests/HydrationSite/Program.cs`, and the Server tests of 2.5
- [x] 5.5 `CLAUDE.md`, "Server Integration": the snippet loses the line, and says `MapUI` maps the actions; `AGENTS.md`
      has no such snippet (checked) and stays
- [x] 5.6 Prove it: `grep -rn UseServerActions` over the repository finds only the archived OpenSpec changes and
      the ledger entry, and `docs/SECURITY-REVIEW.md`'s quotation of a past review now names `ServerActionsEndpoint.cs`,
      where the quoted line lives, because the docs index fails a quotation of a file that is gone

## 6. Documentation

- [x] 6.1 The wiki, on a branch named `refactor/mapui-maps-the-actions-and-addui-is-safe-twice`, every page in all five
      languages it is written in: `ServerIntegration` (the pipeline snippet at the top, the `### UseServerActions`
      section, which becomes what `MapUI` maps, and the ordering snippet near the end), `SignIn` (the snippet and the
      sentence that orders `UseAuthentication` and `UseAuthorization` before `UseServerActions`: they go anywhere before
      `MapUI` runs, and the fallback policy now leaves an `[AllowAnonymous]` action open), `Architecture` (the sentence
      "`app.UseServerActions()` answers…" and the snippet), `WhereCodeRuns` (the sentence naming the call the template
      has); each as `<Page>.md` and `locale/<culture>/<Page>-<culture>.md` for `pt-BR`, `es`, `fr`, `de`
- [x] 6.2 `ServerIntegration`, in five languages: a section saying `AddUI` may be called again by a library and builds
      one configuration, and that an app's own registration wins, under the version mark of the release it ships in
- [x] 6.3 `Upgrading` (English and Portuguese, the two it is written in), under "To 0.3.0-preview.2" or the release it
      ships in: delete `app.UseServerActions();`; the actions now run after the app's whole pipeline (a middleware the
      app wrote after the call now runs before every action, and under a fallback policy an `[AllowAnonymous]` action
      is open, as the spec always said); the log category `eQuantic.UI.Server.ServerActionsMiddleware` is now the
      endpoint's; delete `SsrCacheDuration = …`; replace `MapScriptJs(path, f)` with `MapGet`; delete `MapPages()`;
      and the `*REMOVED*` lines of 4.1
- [x] 6.4 One ledger entry, `docs/ledger/mapui-maps-the-actions-and-addui-is-safe-twice.md`, citing #2366 (and #2383
      as the bug this builds on)
- [x] 6.5 Prove it: the docs guards pass with `EQ_WIKI_DIR` pointed at a worktree of the wiki branch
      (`git -C ../equantic-ui.wiki worktree add <dir> <branch>`); `./scripts/check-openspec.sh` passes; archive the change
      with `openspec archive mapui-maps-the-actions-and-addui-is-safe-twice --yes` before the merge
