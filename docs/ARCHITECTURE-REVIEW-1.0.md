# Architecture review for 1.0: the developer surface

> **Trial round, 2026-12-14.** This report was written before the trigger the review's skill asks for
> (`.claude/skills/architecture-review/SKILL.md`, section 1): deliveries that shape the contract were
> still open when it read the tree. It has two purposes, to try the skill and its instrument, and to
> find the developer-surface problems early. Every Decision line says "proposed": nothing here is
> filed, and a finding whose types a lane still moves says which lane it waits for. The round that
> runs after the trigger reads the surface again and replaces this text.

The review asks one thing of everything an app touches: is this the shape 1.0 should promise? From 1.0
a contract member leaves only in a major ([CLAUDE.md](../CLAUDE.md), "NO MEMBER SURVIVES TO KEEP AN OLD
SHAPE ALIVE"), so each finding says what an app writes today, what it would write, and whether fixing
it after the tag would be a break.

## What was read

- **The tree.** The branch `docs/architecture-review-1.0`, cut from `main` at `e3a1baa86` (the commit
  of #2336, "a feature is designed after reading how Flutter, Blazor and MAUI built it"), with the
  skill's own commit on top. `main` had moved to `47ebd34c4` by the time the report was written, and
  nothing after `e3a1baa86` was read.
- **The build.** `eQuantic.UI.sln` in Release: 0 warnings, 0 errors.
- **The instrument.** `scripts/surface-inventory.cs --configuration Release` read 27 assemblies stamped
  `contract` and 835 public types (435 classes, 123 enums, 71 interfaces, 123 records, 81 record
  structs, 2 structs). It listed 63 classes open to derivation with nothing to override, 29 types open
  on purpose, 71 interfaces, 85 types with a property an app can set after construction, and no static
  field an app can write. Three contract assemblies were built and not read: the FontAwesome packs
  (see "What the trial found about the instrument").
- **The signatures.** `PublicAPI.Shipped.txt` and every `PublicAPI.Unshipped*.txt` of the 18 contract
  projects that are not icon packs: 11,215 lines, 32 of them `*REMOVED*` lines waiting for a release.
  The twelve icon packs add about 44,900 lines, read only for their shape.
- **Outside C#.** `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`: 36 MSBuild properties
  across the two SDKs, 6 configuration sections, 9 template lines.
- **As a developer meets it.** `Program.cs` of the three samples and the two templates, the templates'
  pages, the wiki's Getting Started page, and the wiki's English pages searched for every name a
  finding relies on.
- **What the SDK registers.** `AddUI`, `UseServerActions`, `MapUI`, `MapPage`, `MapPages`, and the
  extensions of the Gtm, Images, Lottie, ApexCharts and ChartJs packages, each read whole, and `AddUI`
  called twice by a scratch program against the Release assemblies (AR-1).
- **Prior art.** Flutter first, then Blazor, then .NET MAUI, each in its source through the GitHub API.
  Every finding names the files it read.

**Not read in this round**, so the round after the trigger owes them: the experimental native track
(`--experimental`), beyond the two native samples' `Program.cs`; the engines of `eQuantic.UI.Code`,
`eQuantic.UI.Sheet`, `eQuantic.UI.Sheet.Formulas` and `eQuantic.UI.Spreadsheets` beyond the
instrument's lists; `eQuantic.UI.Email`, `eQuantic.UI.Masking` and `eQuantic.UI.Material`; nullability
annotations, which no instrument here measures; and the shape of each node's and component's
constructor, which the lanes of #2122, #2349 and #1545 are still changing.

## The lanes that were still moving

A finding says "waits for #N" when the types it touches are under one of these:

- the knobs: #2122 and #2349, through the slices #2143 to #2150, #2350 and #2265, with the pull
  requests #2347 and #2348 open;
- the blocks of #190 in flight: #1558 (header slivers), #1559 (a value that animates), #1897 (focus);
- #2086 (`ListDetail`'s titles);
- what is open of #1545: #1547, #1548 and #1550.

The pull request #2352 was open on `src/eQuantic.UI.Server/UIExtensions.cs` (the shell's body, not the
registration). The Server findings do not collide with it, and a fix there rebases over it.

## The findings

Points are an estimate on the board's scale (1, 2, 3, 5, 8, 13).

| | Finding | Area | Breaks a contract | Points | Lane |
|---|---|---|---|---|---|
| AR-1 | A second `AddUI` builds a second configuration, and six registrations do not use `TryAdd` | Server | no | 3 | none |
| AR-2 | What varies per environment is bound from configuration for five options classes and written in code for three | Server, Gtm, Images | no | 3 | none |
| AR-3 | `UseServerActions()` is a call nothing enforces, orders or misses | Server | yes | 5 | none |
| AR-4 | One setting has two members and one idea has five verbs, on `UIOptions` and `HtmlShellOptions` | Server | yes | 3 | none |
| AR-5 | An integration is installed through three doors, and two of them do nothing or act after the app is built | ApexCharts, ChartJs, Lottie, Images | yes | 2 | none |
| AR-6 | `PageAttribute.SsrCacheDuration` and `MapScriptJs` are promised and read by nothing, and `MapPages` maps what `MapUI` maps | Primitives, Server | yes | 1 | none |
| AR-7 | `Build` and `AdoptConfig` are public, so the tree's own calls are every caller's | Primitives | yes | 2 and 8 | none, but every component file |
| AR-8 | Eleven catalog components have no factory, and 44 knobs of `CodeEditor` and `CodeDiff` sit behind `set`, where no guard reads | Components | yes | 8 | waits for #2349, #2350, #1547, #1548 |
| AR-9 | The SDK's implicit usings stop one namespace short of a page that compiles | Sdk, Sdk.Native | one property | 2 | none |
| AR-10 | `IHandleMetadata` lives in the server's assembly, and its two siblings in the vocabulary | Server, Primitives | yes | 5 | none |
| AR-11 | A Server Action that fails throws an error with no type | Primitives, Runtime | no | 3 | none |
| AR-12 | The device capabilities were written one at a time, and say the same things five ways | Primitives | yes | 5 | none |
| AR-13 | An interface that gains a member breaks whoever implements it, and nothing in the build says so | every contract assembly | no | 3 | none |
| AR-14 | The seams the realizers and hosts read are promised to apps | Primitives, Web, Server | yes | 13 | waits for #1897 and #1559 for their types |
| AR-15 | 67 types can be derived from and offer nothing to override | Server, Web, Primitives, the integrations | yes | 3 | none |
| AR-16 | The product's own name is written `UI` in eight names and `Ui` in five | Primitives, Server, Components | yes | 5 | none |
| AR-17 | The company's name is in what an app writes outside C#, and two internal switches are pinned as its surface | Sdk, Sdk.Native, Server | yes | 5 | none |
| AR-18 | The icon packs are `contract`, and their upstreams remove glyphs | the twelve packs | no | 3 | none |
| AR-19 | The vendor charts and Lottie are DOM components in the 1.0 contract | ApexCharts, ChartJs, Lottie | yes | 2 | none |

## What the review confirmed

Asked and answered as it stands. Each opens nothing.

- **The vocabulary is closed by construction.** `VisualNode`, `SingleChildNode`, `FlexNode`, `Element`,
  `GestureRecognizerFactory`, `Pattern`, `ArtworkPattern` and `OpacityGradient` have `private protected`
  constructors, and the two
  seams an app derives from are `UiComponent` and `InheritedComponent`. No node can be added from
  outside `eQuantic.UI.Primitives`.
- **The extension points that are open are open on purpose.** `StatefulComponent` (`SetState` protected,
  `OnMount`, `OnUnmount` and `OnDependenciesChanged` protected virtual), `InheritedComponent`
  (`UpdateShouldNotify` protected internal), `GestureRecognizer`, `MultiChildLayoutDelegate`,
  `SingleChildLayoutDelegate`, `Sliver`, `CurlyBraceLanguage`, `TableSpans`, `PickedFile`, `Upload`,
  `UploadedFile`, `MetaTag` and `HtmlElement` each declare what a subclass overrides.
- **`IAppTheme` grows without breaking a brand theme.** Every member added since the first slots is a
  default interface member that answers null or derives from the required ones, and
  `OverriddenTheme` forwards each one.
- **Records are values.** Every public record is sealed, but for the four asset records of AR-15, and no
  record has a public setter that is not `init` (cross-checked against the API files).
- **Lifetimes are right.** A page and a Server Action's component are built from the request's services
  (`ActivatorUtilities.CreateInstance(context.RequestServices, …)`), and the singletons that answer per
  request (`SsrThemeController`, `SsrConsent`) read it through `IHttpContextAccessor`.
- **The options an app's deployment changes are bound and checked at start**, for server actions, frame
  hosts, server events, uploads and the content security policy: `BindConfiguration`, an
  `IValidateOptions` and `ValidateOnStart`. AR-2 is the three that are not.
- **Server events, uploads and the content security policy split a builder from its options the same
  way**: a builder for what the code says, an options class for what the environment says.

---

## Findings

A Lanes line is added to the skill's shape for this round, since every finding had to say whether a
lane holds it.

### AR-1. A second `AddUI` builds a second configuration, and six registrations do not use `TryAdd`

- **Area:** `eQuantic.UI.Server`: `UIExtensions.AddUI`, `UIOptions`, `NavigationAuthorizationResultHandler`.
- **Today:** `AddUI` makes a `UIOptions`, runs the app's lambda on it and registers that instance with
  `services.AddSingleton(options)`. A second call, from a library that ships pages or from a test host,
  makes another. Measured on the Release build, with a probe that calls it twice:
  - two `UIOptions` are registered, and `GetRequiredService<UIOptions>()` answers the second, while
    `ServedFonts`, `ShellResources` and `IThemeController` were registered with `TryAdd` factories that
    closed over the first: the pages are drawn from one configuration and the stylesheet from the other;
  - two `IServerActionRegistry` are registered (`AddSingleton`), so the second call's scanned assemblies
    replace the first's;
  - `PoweredByHeader` is in the startup filters twice (`AddTransient`), where `ResponseCompressionFirst`,
    registered with `TryAddEnumerable`, is there once;
  - `NavigationAuthorizationResultHandler.Decorate` wraps the handler it finds, and on the second call
    it finds its own wrapper. In an app that registered an `IAuthorizationMiddlewareResultHandler` of
    its own, resolving the handler after the two calls never returned: the probe sat at 0% of a
    processor until it was stopped. That is the service the authorization middleware asks for.

  `ContentSecurityPolicy`, `SecurityHeaders` and `ServerTopicAuthorizer` are `Add…` too. The method's
  own comment promises more than it holds: "Once, however many times AddUI is called", said of the
  compression filter alone.

  ```csharp
  builder.Services.AddUI(options => options.ScanAssembly(typeof(Program).Assembly));
  builder.Services.AddPartnerPages();   // a library that calls AddUI(o => o.ScanAssembly(its own))
  ```

- **Proposed:** the same two lines, and one configuration. `AddUI` finds the `UIOptions` already in the
  collection and runs the lambda on it, as `UseServerEvents` and `UseUploads` already do inside one
  `UIOptions` ("One builder however many times this is called"). Every registration is `TryAdd` or
  `TryAddEnumerable`, and the decoration is made once.
- **Why:** question 3 (can an app call an `Add…` twice without harm, and does its own registration win).
  If it stays, a library cannot bring its pages by calling `AddUI`, and the failure is a page styled by
  another configuration with nothing thrown, or a request that never answers.
- **Prior art:** Flutter has no container; its one global set-up is idempotent by construction,
  `WidgetsFlutterBinding.ensureInitialized()` creating a binding only when there is none
  (`packages/flutter/lib/src/widgets/binding.dart`). Blazor's
  `AddRazorComponents` registers every service with `TryAdd…` and hands its options to
  `services.Configure`, so a second call adds nothing and both lambdas run on one options object
  (`src/Components/Endpoints/src/DependencyInjection/RazorComponentsServiceCollectionExtensions.cs`).
  MAUI's builder registers its defaults with `TryAdd` and `TryAddEnumerable`
  (`src/Core/src/Hosting/MauiAppBuilder.cs`).
- **Breaks a contract:** no. An app that calls `AddUI` once sees nothing change.
- **Lanes:** none.
- **Decision:** proposed. The probe is a scratch program outside the repository; the fix's first test is
  the same two calls. Not measured: the same resolution in an app with no handler of its own, which the
  code reads as the same wrapper resolving itself.

### AR-2. What varies per environment is bound from configuration for five options classes and written in code for three

- **Area:** `eQuantic.UI.Server` (`UIOptions`), `eQuantic.UI.Gtm` (`GtmOptions`), `eQuantic.UI.Images`
  (`ImageOptimizationOptions`).
- **Today:** five sections are read from `appsettings` and checked at start (`EQuantic:ServerActions`,
  `EQuantic:FrameHost`, `EQuantic:ServerEvents`, `EQuantic:Uploads`, `EQuantic:ContentSecurityPolicy`).
  Three options classes hold settings of the same kind and can only be set in `Program.cs`:
  `UIOptions.HotReload`, `EnableSsr` and `DisablePoweredByHeader`; `GtmOptions.EnvironmentAuth` and
  `EnvironmentPreview`, which are Google Tag Manager's own per-environment parameters; and
  `ImageOptimizationOptions.CacheDirectory`, `MaxCacheSize` and `CacheTtlSeconds`. The cache's default
  is `obj/eQuantic/image-cache`, a path under the project folder that a published app does not have.
  `ImageOptimizationOptions` is also registered as an instance (`services.AddSingleton(options)`) and
  validated by a method of its own, outside the Options pattern the other five use.

  ```csharp
  options.UseGtm("GTM-XXXXXXX", gtm =>
  {
      if (builder.Environment.IsStaging()) { gtm.EnvironmentAuth = "…"; gtm.EnvironmentPreview = "env-5"; }
  });
  ```

- **Proposed:** the three classes bind a section and validate at start, as the five do, and the code's
  lambda runs over what configuration said.

  ```json
  { "EQuantic": { "Gtm": { "EnvironmentAuth": "…", "EnvironmentPreview": "env-5" } } }
  ```

- **Why:** question 3 (options bound through the Options pattern and validated at start) and the product
  principle: `appsettings.json` and the standard binder are where what varies per environment goes. If
  it stays, a deployment setting needs a build.
- **Prior art:** Flutter has no equivalent to read: its per-environment values are compile-time
  definitions. Blazor's options are a plain sealed class handed to `services.Configure`, which any
  configuration source can bind (`RazorComponentsServiceOptions.cs`). MAUI's builder is an
  `IHostApplicationBuilder` with the host's `Configuration` (`MauiAppBuilder.cs`).
- **Breaks a contract:** no. It adds three configuration sections to the developer surface.
- **Lanes:** none. The sections' names depend on AR-17.
- **Decision:** proposed.

### AR-3. `UseServerActions()` is a call nothing enforces, orders or misses

- **Area:** `eQuantic.UI.Server`: `UIExtensions.UseServerActions`, `ServerActionsMiddleware`, `MapUI`.
- **Today:** every app writes three lines in an order the wiki states and the API does not:

  ```csharp
  app.UseStaticFiles();
  app.UseServerActions();   // "Before MapUI", and after UseAuthentication and UseAuthorization
  app.MapUI();
  ```

  Server Actions are a middleware that matches one path, `/api/_equantic/actions`. Nothing in `src/`
  looks for the call: the only two places there that name `UseServerActions` are its declaration and
  the template. An app that leaves it out has every action answered by the fallback, a 404 with the app's
  shell (read from `MapUI`'s fallback and the runtime's `server-actions.ts`, not run). An app that puts
  it before `UseAuthentication` has an action that reads no user, which is why the wiki's sign-in page
  states the order. Uploads and
  server events, written later, are endpoints that `MapUI` maps by itself when the app asked for them.
- **Proposed:** `MapUI()` maps the actions' endpoint, as it maps the uploads' and the events', and
  `UseServerActions` goes.

  ```csharp
  app.UseStaticFiles();
  app.MapUI();
  ```

  As an endpoint, the action is ordered by routing with the app's authentication and authorization, and
  takes what ASP.NET Core gives an endpoint: rate limiting, CORS, conventions. The per-action
  `[Authorize]` stays the SDK's own check, and the endpoint is `AllowAnonymous` for the reason the
  uploads' is.
- **Why:** question 4 (nothing an app must call in an order the API does not enforce or say). If it
  stays, the first Server Action of an app that forgot one line fails in the browser with "failed with
  HTTP 404" and a page of HTML for a message, and the line can never be removed after the tag.
- **Prior art:** Flutter has no pipeline to order. ASP.NET Core does not leave this order to a guide:
  an endpoint that carries authorization, CORS or antiforgery metadata throws when the middleware for it
  did not run, naming the missing call (`src/Http/Routing/src/EndpointMiddleware.cs`,
  `ThrowMissingAuthMiddlewareException` and its two siblings), which is how Blazor's own endpoints say
  that `UseAntiforgery` is missing. MAUI has no request pipeline.
- **Breaks a contract:** yes. `UseServerActions` leaves, and every app deletes one line.
- **Lanes:** none.
- **Decision:** proposed. To check before it is filed: what an app's fallback authorization policy does
  to the new endpoint, which the uploads' endpoint already answers.

### AR-4. One setting has two members and one idea has five verbs, on `UIOptions` and `HtmlShellOptions`

- **Area:** `eQuantic.UI.Server`: `UIOptions`, `HtmlShellOptions`, `AssetBuilder`.
- **Today:** three settings have two doors each: `EnableSsr` and `WithSsr(bool)`;
  `DisablePoweredByHeader` and `WithoutPoweredByHeader()`, whose own comment calls it the "Fluent
  spelling of" the property; `HtmlShell` and `ConfigureHtmlShell(…)`. `HtmlShellOptions` repeats it:
  `Title` and `SetTitle`, `HtmlClass` and `SetHtmlClass`. `HotReload` has a property and no method.
  Turning something on or off is said five ways: `UseThemeCookie(…)`, `WithoutThemeCookie()`,
  `WithSsr(false)`, `DisablePoweredByHeader = true`, `HotReload = false`. A list is added to three ways:
  `AllowServerActionOrigins(…)`, `WithAssetProvider<T>()`, and
  `AllowedDeserializationAssemblies.Add(…)` on a `HashSet` the class exposes. Four getters only read
  back what the app said (`CultureRoutes`, `AlternateUrl`, `AlternateCultures`, `DeclaredRoutes`, the
  last a list of tuples), for the Server's own use. And one idea has two types:
  `HtmlShellOptions.AddScript(Uri)` beside `AssetBuilder.AddScript(string)`.

  ```csharp
  options.WithSsr(false).WithoutPoweredByHeader().WithoutThemeCookie();
  options.HotReload = false;
  ```

- **Proposed:** one rule, written in the class's summary and held by a test over its members:
  - a feature is chosen with `Use…` (`UseTheme`, `UseLayout<T>`, `UseServerEvents`, `UseUploads`);
  - a list is added to with `Add…` or `Allow…`, never by handing out the collection;
  - a nested object is configured with `Configure…(Action<T>)` and has no getter beside it;
  - a switch is a property, bound from configuration (AR-2), with no method that spells it again;
  - what the Server reads back is internal.

  ```csharp
  options.ServerRendering = false;          // or "EQuantic:UI:ServerRendering": false
  ```

- **Why:** questions 4 and 5 (the same verbs for the same ideas; no two members that do the same thing).
  A developer who learned `Use…` for the theme cannot guess `WithSsr`, and each pair is two members to
  keep for a major.
- **Prior art:** Flutter has no fluent configuration: a knob is one named constructor argument, which is
  the decision already taken here for nodes ("a knob has one door", #2122). Blazor's
  `RazorComponentsServiceOptions` is properties only, one door each. MAUI was read for its builder
  (`MauiAppBuilder.cs`), which exposes `Services` and `Build()` and leaves the verbs to extension
  methods this round did not read.
- **Breaks a contract:** yes: `WithSsr`, `WithoutPoweredByHeader`, `SetTitle` or `Title`'s setter, and
  the others chosen to go.
- **Lanes:** none.
- **Decision:** proposed, and Edgar's to take: it is a rename across the configuration an app writes
  first.

### AR-5. An integration is installed through three doors, and two of them do nothing or act after the app is built

- **Area:** `eQuantic.UI.Charts.ApexCharts`, `eQuantic.UI.Charts.ChartJs`, `eQuantic.UI.Lottie`,
  `eQuantic.UI.Images`.
- **Today:** each package offers the door the wiki shows, `options.UseApexCharts()` inside `AddUI`, and
  two more. `AddApexCharts()`, `AddChartJs()` and `AddLottie()` are public and their body is
  `return services;`. `UseApexCharts(this WebApplication)` and `UseChartJs(this WebApplication)` fetch
  the `UIOptions` singleton from the built app and add head tags to it, after the container is built.
  `UseImageOptimization` exists on `UIOptions` and on `WebApplication`, with `AddImageOptimization`
  beside them. The three on `WebApplication` take the concrete class where the Server's own take
  `IApplicationBuilder` and `IEndpointRouteBuilder`. None of the extra doors is named in the wiki's
  English pages.

  ```csharp
  builder.Services.AddApexCharts();   // does nothing
  app.UseApexCharts();                // changes the options of an app already built
  ```

- **Proposed:** one door for each, the one inside `AddUI`, as `UseGtm` already has.

  ```csharp
  builder.Services.AddUI(options => options.UseApexCharts());
  ```

- **Why:** questions 3 and 4. A public method that does nothing is promised for a major, and a call that
  changes a singleton after `Build()` works only until something reads the options first.
- **Prior art:** Flutter has no registration step. Blazor hangs a package's services on the builder its
  `Add` returns (`IRazorComponentsBuilder`, returned by `AddRazorComponents`), one door per package.
  MAUI's extensions were not read for this.
- **Breaks a contract:** yes. Seven methods leave.
- **Lanes:** none. AR-19 decides whether three of these packages are in the promise at all.
- **Decision:** proposed.

### AR-6. `PageAttribute.SsrCacheDuration` and `MapScriptJs` are promised and read by nothing, and
`MapPages` maps what `MapUI` maps

- **Area:** `eQuantic.UI.Primitives` (`PageAttribute`), `eQuantic.UI.Server` (`ScriptEndpointExtensions`,
  `UIExtensions.MapPages`).
- **Today:** `[Page("/", SsrCacheDuration = 60)]` compiles and is documented as "Cache duration in
  seconds for SSR output". The property's declaration is the only place in the tree that names it, and
  the shell writes `Cache-Control: no-store` on every page (#1288). `MapScriptJs` has two public
  overloads that map an endpoint whose body is a string of JavaScript the app writes; no source, sample,
  test or wiki page calls either, and its answer carries no nonce a strict policy would admit.
  `MapPages()` is public, and `MapUI()` calls it, so an app that writes both maps every page twice.

  ```csharp
  [Page("/pricing", SsrCacheDuration = 300)]   // accepted, and nothing is cached
  ```

- **Proposed:** `SsrCacheDuration` and `MapScriptJs` are removed, and `MapPages` becomes internal.
- **Why:** question 5 (names that say what a member does). A setting that is accepted and ignored is the
  worst kind: the developer learns it did nothing from production.
- **Prior art:** none read. The question is this tree's own, and the answer is a search.
- **Breaks a contract:** yes. Four members leave, none of which a sample or a documented app uses.
- **Lanes:** none.
- **Decision:** proposed.

### AR-7. `Build` and `AdoptConfig` are public, so the tree's own calls are every caller's

- **Area:** `eQuantic.UI.Primitives`: `UiComponent.Build`, `UiComponent.AdoptConfig`.
- **Today:** a component's lifecycle is protected where it was decided (`SetState`, `OnMount`,
  `OnUnmount`, `OnDependenciesChanged`, and `InheritedComponent.UpdateShouldNotify`, which is
  `protected internal`) and public where it was not. `AdoptConfig` is `public virtual` and is called
  from one place in the tree, inside `eQuantic.UI.Primitives`; 25 components override it. `Build` is
  `public abstract`; outside the vocabulary's own element tree it is called directly in two places,
  both in the email realizer. Any component can therefore write the call the element tree exists to
  own:

  ```csharp
  public override VisualNode Build(ComponentContext context) =>
      Column(children: [ _header.Build(context) ]);   // compiles; the header has no position, state or dependencies
  ```

- **Proposed:** in two steps, since their costs differ.
  1. `AdoptConfig` becomes `protected internal virtual`, as `UpdateShouldNotify` is. An override changes
     one word.
  2. `Build` becomes `protected internal abstract`, and the email realizer builds through a
     `BuildOwner`, as the other realizers do.

  ```csharp
  protected override VisualNode Build(ComponentContext context) => …;
  ```

- **Why:** question 1 (which members are meant for a subclass, and does each say so). If it stays, a
  call that skips the tree is legal forever, and the two members can never be narrowed.
- **Prior art:** Flutter marks every one of these for subclasses only: `build` is `@protected` on
  `StatelessWidget` and on `State`, `setState` is `@protected`, and `initState`, `didUpdateWidget`,
  `dispose` and `didChangeDependencies` are `@protected @mustCallSuper`
  (`packages/flutter/lib/src/widgets/framework.dart`). Blazor's `ComponentBase` declares
  `BuildRenderTree`, the `On…` methods, `ShouldRender` and `StateHasChanged` protected
  (`src/Components/Components/src/ComponentBase.cs`). MAUI was not read for this.
- **Breaks a contract:** yes. Step 1 changes 25 overrides here and each app's own. Step 2 changes the
  modifier of every component: 90 in `src/`, 59 in the samples and templates, every app's, and the
  wiki's examples in five languages.
- **Lanes:** none holds the two members, but step 2 edits every file the slices of #2122 and #2349 edit,
  so it goes after them.
- **Decision:** proposed. Step 1 is cheap. Step 2 is Edgar's to take: it is the widest break in this
  report, and what it buys is a fence, not a feature. The review is unsure it is worth its cost, and
  says so.

### AR-8. Eleven catalog components have no factory, and 44 knobs of `CodeEditor` and `CodeDiff` sit
behind `set`, where no guard reads

- **Area:** `eQuantic.UI.Components`: `Accordion`, `CodeBlock`, `CodeDiff`, `CodeEditor`, `DataTable`,
  `FormInput`, `FormSubmit`, `List`, `PullToRefresh`, `SwipeableRow`, `Table`; `UI`.
- **Today:** "Trees are written with FACTORIES, never `new`" is held for the vocabulary's nodes
  (`EveryVocabularyNode_IsReachableThroughTheSurface` reads `eQuantic.UI.Primitives`) and for nothing
  in the catalog. These eleven components have no method in `UI`, and the samples write them with
  `new`. Two of them escape the knob rule as well: `EveryInitOnlyKnob_IsReachedByItsFactory` reads
  properties whose setter is `init`, and `CodeEditor` declares 29 with a plain `set`, `CodeDiff` 15,
  because `AdoptConfig` cannot write an `init`. So the two widest components of the catalog are in
  neither baseline and in no slice of #2122 or #2349.

  ```csharp
  new CodeEditor(Source, "csharp") { ReadOnly = true, ShowLineNumbers = false }
  ```

- **Proposed:** the eleven get a factory that mirrors their constructor, the factory rule reads the
  catalog's assembly too, and the knob rule reads every public setter, not only `init`. `CodeEditor` and
  `CodeDiff` take their knobs as constructor arguments, as #2349 decided for every other type, and keep
  the fresh instance whole in `AdoptConfig` (the shape `StatefulComponent`'s own summary recommends).

  ```csharp
  CodeEditor(Source, "csharp", readOnly: true, showLineNumbers: false)
  ```

- **Why:** questions 6 and 7 (a property an app may set after construction is one it is meant to change;
  a pattern applied whole). A factory parameter added after the tag is free, but a `set` that becomes a
  constructor argument is a break, and so is a factory whose name an app's own type already took.
- **Prior art:** Flutter gives every knob one door, a named parameter of its `Widget`'s constructor, which
  [FLUTTER-PARITY.md](FLUTTER-PARITY.md) and #2122 already follow. Blazor and MAUI set parameters as
  properties and have no factory surface to compare.
- **Breaks a contract:** yes, for the 44 knobs. The eleven factories are additions.
- **Lanes:** waits for #2349 and #2350, whose mechanism this is, and for #1547 (`PullToRefresh`) and
  #1548 (`FormInput`, `FormSubmit`), which still change those constructors. `CodeEditor`, `CodeDiff`,
  `CodeBlock`, `Accordion`, `DataTable`, `Table`, `List` and `SwipeableRow` are in no open lane.
- **Decision:** proposed, as a slice of #2349 so each type is touched once.

### AR-9. The SDK's implicit usings stop one namespace short of a page that compiles

- **Area:** `eQuantic.UI.Sdk` and `eQuantic.UI.Sdk.Native`: `Sdk.props`.
- **Today:** the SDK puts the factories in scope (`using static` for `UI`, `ChartsUI` and
  `SpreadsheetsUI`), the whole `eQuantic.UI.Masking` namespace, with the stated reason that "an app
  writes no `using` for them", and two aliases, `StatefulComponent` and `StatelessComponent`, "so a page
  reads identically on both targets". It does not put `eQuantic.UI.Primitives` in scope, where
  `VisualNode`, `ComponentContext`, `[Page]`, `Space` and `TypeRole` live. So all 58 files in the
  samples and templates that declare a `Build` open with the same line, the aliases save nothing, and
  the wiki's promise of factories "with no `new` and no `using`" holds for the factory and not for its
  arguments.

  ```csharp
  using eQuantic.UI.Components;
  using eQuantic.UI.Primitives;
  ```

- **Proposed:** the SDK adds `eQuantic.UI.Primitives` and `eQuantic.UI.Components` as global usings, and
  `eQuantic.UI.Server` in the web SDK for `Program.cs`. The two aliases and the property that turns them
  off (`EQuanticImplicitComponentAliases`) go.
- **Why:** question 6 (extension methods and types in the namespace an app already imports) and the
  product principle's csproj: the SDK already decides what is in scope. Every page pays two lines today.
- **Prior art:** Flutter's whole vocabulary arrives with one import, and Blazor's with the template's
  `_Imports.razor`: neither was read as a file in this round, and MAUI's SDK folder holds an
  `AutoImport.props` that is empty on its default branch. The precedent that decides it is this SDK's
  own, for the mask types (#1970).
- **Breaks a contract:** one line of the developer surface leaves (`EQuanticImplicitComponentAliases`).
  Adding the usings can make a name ambiguous in an app that declares a type called `Text` or `Image`
  and imported the namespace nowhere, which no sample does.
- **Lanes:** none.
- **Decision:** proposed. Not compiled without the usings in this round.

### AR-10. `IHandleMetadata` lives in the server's assembly, and its two siblings in the vocabulary

- **Area:** `eQuantic.UI.Server.Metadata` (`IHandleMetadata`, `SeoBuilder`), `eQuantic.UI.Primitives`
  (`IHandleStatus`, `IServerPrefetch`).
- **Today:** a page says three things to the server by implementing an interface: its status
  (`IHandleStatus`), its data (`IServerPrefetch`) and its title and description (`IHandleMetadata`). The
  first two are in `eQuantic.UI.Primitives`. The third is in `eQuantic.UI.Server`, the assembly that
  references ASP.NET Core. A page in a class library that references the vocabulary alone, as
  `samples/SharedLibrary` does, or in an app built with `eQuantic.UI.Sdk.Native`, cannot name it. No
  sample page implements it.

  ```csharp
  using eQuantic.UI.Server.Metadata;   // a write-once page now needs the web server's assembly

  public sealed class PricingPage : StatelessComponent, IHandleMetadata
  {
      public void ConfigureMetadata(SeoBuilder seo) => seo.Title("Pricing");
  }
  ```

- **Proposed:** the interface and the neutral half of what it sets (a title, a description) move to
  `eQuantic.UI.Primitives`. What only a web document has (`Canonical`, `OpenGraph`, `Twitter`, `Robots`)
  stays in the Server, reached from the neutral builder by an extension method.

  ```csharp
  public sealed class PricingPage : StatelessComponent, IHandleMetadata   // no using beyond the vocabulary's
  {
      public void ConfigureMetadata(PageMetadata page) => page.Title("Pricing");
  }
  ```

  `PageMetadata` is a name for the example, not a decision.
- **Why:** question 2 (is each interface in the assembly an app already references for it). If it stays,
  a page that names itself is a page that cannot be written once.
- **Prior art:** Flutter's `Title` is in the target-neutral layer and each embedder decides what a title
  is (`packages/flutter/lib/src/widgets/title.dart`). Blazor's `PageTitle` is a component of
  `Microsoft.AspNetCore.Components.Web`, the assembly a page already references
  (`src/Components/Web/src/Head/PageTitle.cs`). MAUI was not read for this.
- **Breaks a contract:** yes. A namespace and an assembly change for every page that implements it.
- **Lanes:** none.
- **Decision:** proposed, and Edgar's to take: whether a title is a thing the vocabulary knows is a
  design question, and the review does not know what Photon should do with it.

### AR-11. A Server Action that fails throws an error with no type

- **Area:** `eQuantic.UI.Primitives` (`ServerValidationException`), the runtime's `server-actions.ts`.
- **Today:** an action the server refuses for its arguments throws `ServerValidationException`, which a
  page catches by type. Every other failure throws a plain error whose only content is its message: not
  signed in, forbidden, the action threw, the timeout `[ServerAction(TimeoutSeconds = …)]` states, a
  body too large, no network. The contract assemblies declare two exception types in all, this one and
  the testing package's. A page that wants to send a signed-out visitor to the sign-in page reads a
  string:

  ```csharp
  try { await LoadNotes(); }
  catch (Exception refused) when (refused.Message.Contains("HTTP 401")) { Navigator.Of(context).Go("/sign-in"); }
  ```

- **Proposed:** one `ServerActionException` in the vocabulary, with what a page can act on (why it
  failed, as an enum, and the status), which `ServerValidationException` derives from.

  ```csharp
  catch (ServerActionException refused) when (refused.Reason == ServerActionFailure.Unauthorized) { … }
  ```

- **Why:** question 6 (exceptions an app can catch by type).
- **Prior art:** Flutter's failures across its platform bridge are typed and carry a code a caller
  switches on (`PlatformException`, `MissingPluginException`, in
  `packages/flutter/lib/src/services/message_codec.dart`). MAUI derives its own from .NET's, so a caller
  catches either (`PermissionException : UnauthorizedAccessException`, `FeatureNotSupportedException`,
  in `src/Essentials/src/Types/Shared/Exceptions.shared.cs`). Blazor declares `NavigationException` for
  the one failure a component must tell apart.
- **Breaks a contract:** no. A page that catches `Exception` still does. The base of
  `ServerValidationException` changes, which is cheapest before the tag.
- **Lanes:** none.
- **Decision:** proposed.

### AR-12. The device capabilities were written one at a time, and say the same things five ways

- **Area:** `eQuantic.UI.Primitives`: the capability interfaces an app resolves with `GetService<T>()`
  (27 read, and `ICameraSession`, which one of them hands back).
- **Today:** the same idea has several spellings across them.
  - **Asynchronous members.** `IFilePicker.PickFileAsync(…, CancellationToken)` returns a `ValueTask`.
    `IFileDialogs.PickFile(…)`, `PickFiles`, `PickFolder` and `PickSavePath` return a `Task`, have no
    `Async` suffix and take no token. `ITextClipboard.ReadAsync()` returns a `Task` and takes no token.
    `IUrlLauncher.OpenUrlAsync` and `Navigator.OpenAsync` and `DownloadAsync` take none. Of the 74 public
    members of the contract assemblies that return a task, 30 take no token.
  - **Being there.** Nine capabilities have `IsAvailable`. `ITextClipboard`, `IFileDialogs`,
    `IWorkspace`, `IAppStorage` and `ISecretStore` have none, and `IUrlLauncher` says `CanOpen`.
  - **Hearing a change.** Seven have a `Subscribe`. `IClock` says `Every`, `IFrameTicker` says
    `OnFrame`, and `IServerEvents` says both `Subscribe` and `OnConnectionChanged`.
  - **The value now.** `Current` (`IAppLifecycle`, `INetworkStatus`), `State` (`IConsent`), `Mode`
    (`IThemeController`), `Connection` (`IServerEvents`); `Permission` as a property on `ICamera` and
    `ILocation`, and `GetPermissionAsync()` on `IPhotoLibrary`.
  - `IAnalytics.Track` takes a `Dictionary<string, object?>`, a class a caller must build, where every
    other list here is an `IReadOnlyList`.

  ```csharp
  var path = await dialogs.PickFile();                    // IFileDialogs
  var file = await picker.PickFileAsync(cancellationToken: token);   // IFilePicker
  ```

- **Proposed:** one shape, written down once and held by a test that reads the interfaces: a member that
  awaits ends in `Async`, returns a `ValueTask` and takes a `CancellationToken` last; a capability a
  target may lack has `IsAvailable`; a change is heard through `Subscribe`; the value now is `Current`.

  ```csharp
  var path = await dialogs.PickFileAsync(cancellationToken: token);
  var file = await picker.PickFileAsync(cancellationToken: token);
  ```
- **Why:** questions 5 and 6. An interface is the shape that can change least after the tag: renaming a
  member breaks the apps that call it and every shell and test double that implements it.
- **Prior art:** Flutter's platform contracts are abstract classes that implementers must extend, so a
  method can be added with a default (`packages/plugin_platform_interface/lib/plugin_platform_interface.dart`,
  in `flutter/packages`); their shape per plugin was not read. Blazor has no device capabilities. MAUI's
  Essentials are the nearest thing, and they show the cost of not settling it: `IClipboard`,
  `IFilePicker` and `IGeolocation` all end their awaiting members in `Async`, and only
  `IGeolocation.GetLocationAsync` takes a token (`src/Essentials/src/Clipboard/Clipboard.shared.cs`,
  `FilePicker/FilePicker.shared.cs`, `Geolocation/Geolocation.shared.cs`,
  `Accelerometer/Accelerometer.shared.cs`).
- **Breaks a contract:** yes: the four members of `IFileDialogs`, `ITextClipboard.ReadAsync`,
  `IUrlLauncher.OpenUrlAsync`, `IClock.Every`, `IFrameTicker.OnFrame`, the properties renamed to
  `Current`, and `IAnalytics.Track`. Each shell and each `AbsentCapabilities` class follows.
- **Lanes:** none. The native shells that implement them are experimental, and change with it.
- **Decision:** proposed. Which word wins where two are in use (`Current` or `State`) is Edgar's to take.

### AR-13. An interface that gains a member breaks whoever implements it, and nothing in the build says so

- **Area:** the 71 public interfaces of the contract assemblies.
- **Today:** the build refuses a removal at a stable version (`EqStableVersionRemovesNoContractMember`)
  and the API analyzer records an addition as an addition. For a class that is right. For an interface
  it is half right: a member added without a default body stops every implementation from compiling.
  The instrument counts 11 interfaces that no assembly here implements, which only an app fills
  (`IServerPrefetch`, `IHandleStatus`, `IHandleMetadata`, `IAppIcon`, `IComponentAssetProvider<T>`,
  `IServerEventHandler`, and five `ICode…Provider`), and more that an app implements beside the SDK
  (`IAppTheme`, `ICanvasPainter`, `ITextInputFormatter`, `ICodeLanguage`, `IUploadStorage`,
  `IServerEventBackplane`, `IServerActionAuthorizationService`, and every capability a test doubles).
  `IAppTheme` already grows the safe way, by default members. Nothing holds the others to it.

  ```csharp
  public interface IServerEventHandler
  {
      ValueTask OnConnectedAsync(ServerEventConnectionContext connection);
      // a fifth member added in 1.1 fails every app that implements the four
  }
  ```

- **Proposed:** a guard beside the removals' guard: at a stable version, a member added to a public
  interface of a contract assembly has a default body, or the build fails naming it. The interfaces the
  SDK alone implements leave the question with AR-14.
- **Why:** question 2, and the bar for a decision: an instrument that fails beats a rule someone
  remembers.
- **Prior art:** Flutter's answer is in its packages repository: a platform interface is a class that
  implementations must extend, checked at run time by a token, so that a method added with a default
  body breaks nobody (`plugin_platform_interface.dart`). .NET's own answer is the default interface
  member, which `IAppTheme` uses. Blazor and MAUI were not read for this.
- **Breaks a contract:** no. It is a guard and a sentence in the release rules.
- **Lanes:** none.
- **Decision:** proposed.

### AR-14. The seams the realizers and hosts read are promised to apps

- **Area:** `eQuantic.UI.Primitives`, `eQuantic.UI.Web`, `eQuantic.UI.Server`.
- **Today:** `eQuantic.UI.Primitives` declares no friend assembly, and `eQuantic.UI.Web` none for the
  Server. So everything one SDK assembly needs from another is public, and at 1.0 it is contract. Three
  groups, each checked by reading who names the type:
  - **Server.** `HtmlTemplateEngine`, `TemplateContext` and `TemplateVariablesExtensions` are named by
    `UIExtensions.cs` and the Server's tests alone, and the last one adds `Set`, `SetIf` and `SetOrEmpty`
    to every `Dictionary<string, string>` of an app that imports `eQuantic.UI.Server`.
    `HotReloadService`, `ServerActionsMiddleware`, `ServerActionRequest`, `ServerRenderingService`,
    `SsrConsent`, `SsrCultureController`, `SsrThemeController`, `SsrUiDispatcher` and the static field
    `UIExtensions.BuildId` are named by no sample, template or wiki page.
  - **Web.** `ServerDataRounds`, `LoadedComponentState`, `ComponentIdentity`, `CultureFormatBridge`,
    `FontFaceRules`, `ThemeBridge`, `ThemeVarMap`, `AdaptiveGates`, `IAdaptiveGated`, `IPseudoStyled`
    and `IScrolledStyled` are named only by other SDK assemblies, and `ComponentExpansionScope` exposes
    `FieldsOf(Type)`, a list of `FieldInfo`.
  - **Primitives.** The element tree (`Element`, `ComponentElement`, `NodeElement`, `InheritedElement`,
    `BuildOwner` with 19 members, `ElementIds`), `ComponentBoundary`, the gesture arena
    (`GestureArena`, `GestureArenaEntry`, `GestureRouter`, `IGestureArenaMember`), `ILayoutChildren`,
    the relays (`AppLifecycleRelay`, `DeepLinkRelay`, `AbsentMotionSensor`), `ZonePlacement`,
    `VisualNode.Accept` and `NodeKind`, and the three visitors. `IVisualNodeVisitor<TState, TResult>` has
    64 methods and gains one with every node, by design, "so every implementation stops compiling until
    it has an answer": after the tag that sentence describes a break. Three static properties are
    writable from anywhere, `CapabilityScope.Current`, `UiDispatcher.Current` and
    `DevelopmentNotices.Sink`, each a door for a host.

  ```csharp
  var headers = new Dictionary<string, string>();
  headers.Set("x", "y");   // offered by IntelliSense in every Program.cs: the shell template's helper
  ```

- **Proposed:** the seam leaves the promise, by one of two mechanisms .NET already has.
  - **Friend assemblies.** The types become internal and the SDK's own assemblies are named with
    `InternalsVisibleTo`, as `eQuantic.UI.Components` already names `eQuantic.UI.Spreadsheets`. They
    leave the API files. The price: a realizer written outside this repository becomes impossible, and
    the packages must be pinned to one exact version of each other, which the SDK does for an app and a
    bare `PackageReference` does not.
  - **A surface class per type.** The types stay public and carry `[Experimental]` with an id of their
    own, as the native track's assemblies carry `EQX0001`; the SDK's projects suppress it, an app that
    names one is told, and the removals' guard skips them. A realizer from outside stays possible.

  The review proposes the first for the Server and the Web, whose seams serve only this repository, and
  leaves the choice for `eQuantic.UI.Primitives` open.
- **Why:** question 8. This is the finding the review's aim turns on: heavy changes are meant to land
  where no app compiles against them, and today that layer is public. If it stays, a new node, a change
  to the element tree or to the shell's template is a contract change.
- **Prior art:** Flutter keeps a library's machinery private to the library, behind a public abstract
  face (the `_WidgetState…` classes of `packages/flutter/lib/src/widgets/widget_state.dart`), and its
  [style guide](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md)
  argues for the smaller surface because of what a larger one costs to keep compatible ("Avoid exposing
  API oceans"). Blazor does both
  things proposed here: its assemblies are friends (`Microsoft.AspNetCore.Components.csproj` names
  `Microsoft.AspNetCore.Components.Web`), and the types it must leave public for its own renderers say
  they are not for use outside the framework and will change
  (`src/Components/Components/src/RenderTree/RenderTreeFrame.cs`). MAUI's core names 27 friends,
  `Microsoft.Maui.Controls` among them (`src/Core/src/Properties/AssemblyInfo.cs`).
- **Breaks a contract:** yes, in the direction that costs nothing later: types leave the promise. An app
  that named one of them has to stop.
- **Lanes:** #1897 adds a focus manager and #1559 a ticking value, both with a host seam: their types
  wait for those two. The rest is in no lane.
- **Decision:** proposed, and Edgar's to take, in two parts: which mechanism, and whether a realizer
  written outside this repository is something 1.0 promises. The lists above came from reading who names
  each type; a name nobody outside names is evidence, not proof, and each slice confirms its own list.
  Three slices: Server (3 points), Web (5), Primitives (8).

### AR-15. 67 types can be derived from and offer nothing to override

- **Area:** the instrument's first list, and four records it files elsewhere.
- **Today:** 63 public classes are neither sealed, abstract nor static, declare no virtual, abstract or
  protected member, and are derived from by nothing in this repository. In `eQuantic.UI.Server`:
  `UIOptions`, `HtmlShellOptions`, `AssetBuilder`, `AssetCollection`, `SeoBuilder`,
  `MetadataCollection`, `LinkTag`, `NameMetaTag`, `PropertyMetaTag`, `ServerActionAuthorizationService`
  and the plumbing AR-14 lists. In `eQuantic.UI.Web`: `HtmlNode`, `HtmlStyle`, `DynamicElement`,
  `RenderContext`, `ClassBuilder` and the three event argument classes. In `eQuantic.UI.Primitives`:
  the four attributes an app writes most, `PageAttribute`, `ServerActionAttribute`, `AuthorizeAttribute`
  and `AllowAnonymousAttribute`. The other 34 are the 29 classes of the vendor integrations,
  `ChartData<T>` of `eQuantic.UI.Charts` and four classes of `eQuantic.UI.Images`. Four records are open the same way:
  `InlineScriptAsset`, `InlineStyleAsset`, `ScriptAsset` and `StylesheetAsset`.

  ```csharp
  public sealed class MyPage : PageAttribute { … }   // compiles today; nothing reads what it adds
  ```

- **Proposed:** each is `sealed`, unless its slice finds a reason for it to be derived from and writes
  the reason down.
- **Why:** question 1. Sealing after the tag is a break and unsealing never is, so the default before
  the tag is sealed.
- **Prior art:** Flutter leaves classes open by the language's habit and closes by making the
  implementation private; the one class modifier in its framework file is `final class BuildScope`.
  Blazor seals what an app does not extend: `RouteAttribute`, the nearest thing to `PageAttribute`, is
  `public sealed class` (`src/Components/Components/src/RouteAttribute.cs`), and so are
  `RazorComponentsServiceOptions` and `PageTitle`. MAUI's `MauiAppBuilder` is sealed.
- **Breaks a contract:** yes for an app that derives from one, and none in the samples or the wiki does.
- **Lanes:** none. The integrations' 29 follow AR-19, and the Server's and Web's plumbing follows AR-14.
- **Decision:** proposed.

### AR-16. The product's own name is written `UI` in eight names and `Ui` in five

- **Area:** type names across `eQuantic.UI.Primitives`, `eQuantic.UI.Server`, `eQuantic.UI.Components`.
- **Today:** the namespace is `eQuantic.UI`, and the types an app writes first follow it: `AddUI`,
  `MapUI`, `UIOptions`, `UIExtensions`, the factory class `UI`, `ChartsUI`, `SpreadsheetsUI`. Five types
  do not: `UiComponent`, `IUiDispatcher`, `UiDispatcher`, `SsrUiDispatcher` and `UiFactoryAttribute`.
  One interface holds both: `ICultureController.UICulture`, named after .NET's `CurrentUICulture`, a few
  files from `IUiDispatcher`.

  ```csharp
  options.UseLayout<ConsoleLayout>();   // where TLayout : UiComponent, on UIOptions
  ```

- **Proposed:** one spelling, .NET's: `UIComponent`, `IUIDispatcher`, `UIDispatcher`,
  `UIFactoryAttribute`.

  ```csharp
  options.UseLayout<ConsoleLayout>();   // where TLayout : UIComponent, on UIOptions
  ```
- **Why:** question 5 (one word for one idea). It is small, it is on the base class of every component,
  and it is frozen at the tag.
- **Prior art:** Flutter's names are in another convention and say nothing here. .NET's design
  guidelines capitalize both letters of a two-letter acronym, with `IOStream` as the example (the
  [capitalization conventions](https://github.com/dotnet/docs/blob/main/docs/standard/design-guidelines/capitalization-conventions.md)
  of `dotnet/docs`). Blazor and MAUI
  were not read for this.
- **Breaks a contract:** yes. Four public types are renamed, with their twins in the runtime.
- **Lanes:** none, but `UiComponent` is named in every component's file: after the slices of #2122.
- **Decision:** proposed, and Edgar's to take, as every rename across the surface is.

### AR-17. The company's name is in what an app writes outside C#, and two internal switches are pinned as its surface

- **Area:** `eQuantic.UI.Sdk`, `eQuantic.UI.Sdk.Native`, `eQuantic.UI.Server`;
  `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`.
- **Today:** [PRINCIPLES.md](PRINCIPLES.md) §8 says no identifier carries the company's name, that the
  SDK's short identity is `Eq`, and that the names from before the rule "are owed a rename". They are
  still owed: 32 of the 36 pinned MSBuild properties begin with `EQuantic` (`EQuanticSourceMaps`,
  `EQuanticSigningIdentity`, `EQuanticBundleId`), beside `EqcCliPath`, `EnableEQuanticUICompilation` and
  `IsEQuanticDevMode`. Five of the six configuration sections are under `EQuantic:` and the sixth is
  `Photon`. Two of the pinned properties are not an app's to write at all: `IsEQuanticDevMode`, which
  the SDK sets when it sees its own source tree, and `EQuanticUIVersion`, which it reads from itself.
  At the tag, `DeveloperSurfaceContractTests` makes every one of these lines permanent.

  ```xml
  <EQuanticSourceMaps>external</EQuanticSourceMaps>
  ```

- **Proposed:** the rename the principle owes, in one change: `Eq…` for what an app sets
  (`EqSourceMaps`), an underscore for what is the SDK's own (`_EqDevMode`), which then leaves the pinned
  surface, and one root for the sections.

  ```xml
  <EqSourceMaps>external</EqSourceMaps>
  ```
- **Why:** question 5, and a debt the project already wrote down. After the tag it is a break an app
  meets as a setting silently ignored, the kind the baseline exists to prevent.
- **Prior art:** Flutter configures a build in another format and says nothing here. MAUI prefixes with
  the product and never the company, and marks what is internal with an underscore
  (`_MauiUsingDefaultRuntimeIdentifier`, `_SingleProjectRIDRequired`, in
  `src/Workload/Microsoft.Maui.Sdk/Sdk/Microsoft.Maui.Sdk.Before.targets`). Blazor's properties were
  not read.
- **Breaks a contract:** yes. Every app's csproj and `appsettings` that names one changes.
- **Lanes:** none. AR-2 adds sections, so the two are decided together.
- **Decision:** proposed, and Edgar's to take: the root's name (`Eq`, `EQuantic`, or the product's) is
  his.

### AR-18. The icon packs are `contract`, and their upstreams remove glyphs

- **Area:** the twelve icon pack assemblies, about 44,900 public members.
- **Today:** a pack is generated from an upstream icon set (`eQuantic.UI.SimpleIcons` "from the Iconify
  'simple-icons' set"), declares every glyph in `PublicAPI.Shipped.txt`, and is `contract` because every
  project is unless it says otherwise. The project files name no upstream version. An upstream set
  renames and removes glyphs between its own versions, a brand set more than most. After the tag,
  regenerating a pack from a newer set writes `*REMOVED*` lines the build refuses until 2.0, so a pack
  either stops following its upstream or carries every glyph the upstream dropped.

  The classes that hold the glyphs are also named by three rules: `LucideIcons`, `PhosphorIcons` and
  `IconoirIcons` add a suffix; `TablerIcons`, `BootstrapIcons`, `RadixIcons` and `SimpleIcons` are named
  exactly as their namespace's last segment; and `eQuantic.UI.Heroicons` declares `HeroIcons`, in a
  spelling its own namespace does not use.

  ```csharp
  Icon(SimpleIcons.Twitter)   // the day its upstream drops a brand: kept here until 2.0, or the pack stops updating
  ```

- **Proposed:** the packs get a surface class of their own, with the rule a generated catalog needs: a
  glyph the upstream removed leaves in a minor, listed in the release notes, and the pack records the
  upstream version it was generated from. And one rule for the class's name.
- **Why:** questions 6 and 8. The promise today covers 44,900 members nobody here authors.
- **Prior art:** not read. Flutter generates its `Icons` class too; how it treats a glyph its source
  removed is the question the real round should read, in
  `packages/flutter/lib/src/material/icons.dart`.
- **Breaks a contract:** no. It narrows what is promised before it is promised. The class rename is a
  break for `HeroIcons`.
- **Lanes:** none.
- **Decision:** proposed, and Edgar's to take: it adds a fourth surface class to #899's three.

### AR-19. The vendor charts and Lottie are DOM components in the 1.0 contract

- **Area:** `eQuantic.UI.Charts.ApexCharts`, `eQuantic.UI.Charts.ChartJs`, `eQuantic.UI.Lottie`.
- **Today:** the three packages are from the shape the SDK had before components were written once.
  `ApexChart<T>`, `ChartJs<T>` and `LottiePlayer` derive from `HtmlElement`, the web's escape hatch, so
  they exist on the web alone. With their option classes they are 29 unsealed classes, most of them
  bags of public setters, and two interfaces both named `IChart`. A chart's kind is a string,
  `"area"`. Each loads its vendor's script from `cdn.jsdelivr.net` at a version written as a string in
  the package, and ApexCharts starts from a line of JavaScript the package holds as a C# string. They
  are `contract` by default, beside `eQuantic.UI.Charts`, the chart library written once and drawn by
  both realizers.

  ```csharp
  new ApexChart<decimal> { Title = "Revenue", Options = new ApexOptions { Chart = new ChartOptions { Type = "area" } } }
  ```

- **Proposed:** a decision before any fix: the three are either held to the contract's bar (sealed,
  factories, typed options, scripts served by the app) or declared outside it, as the native track is,
  with a note on their package pages.
- **Why:** questions 7 and 8, and the product principle: an escape hatch offered as a package is still
  an escape hatch, and at the tag its 29 classes are promised as they are.
- **Prior art:** none read. The question is which of this SDK's own two answers is the product's.
- **Breaks a contract:** yes if they are rebuilt; no if they are declared outside it.
- **Lanes:** none.
- **Decision:** proposed, and Edgar's to take. AR-5 and the integrations' share of AR-15 follow it.

---

## What the trial found about the instrument

Written for the people who keep `scripts/surface-inventory.cs`. The review changed nothing in it.

- **It skips a project whose file is not named after its folder, without saying so.** It reads
  `src/<folder>/<folder>.csproj`. Three folders hold a project of another name
  (`eQuantic.UI.FontAwesome6.Solid` holds `eQuantic.UI.FontAwesome6Solid.csproj`, and so for `Brands`
  and `Regular`), so three contract assemblies were built, not read and not reported, though the script
  exists to fail when it misses one.
- **A record's copy constructor reads as an extension point.** Every unsealed record has a protected
  copy constructor, which the script prints as `protected .ctor`. So the first list can never hold a
  record, the four unsealed asset records are filed as "open on purpose", and `Pattern`,
  `ArtworkPattern` and `OpacityGradient`, which are closed by `private protected` constructors, read as
  open.
- **It cannot tell a class an app can derive from from one it cannot.** `VisualNode`, `SingleChildNode`,
  `FlexNode`, `Element` and `GestureRecognizerFactory` are listed as "Open to derivation on purpose",
  and no code outside their assembly can derive from them: each constructor is `private protected`. The question is whether a constructor is reachable, which the script
  does not ask. An abstract class's own protected constructor is printed as `protected .ctor` too, on 18 of
  the 23 abstract types listed, which says nothing by itself.
- **"Static fields an app can write (0)" hides three static properties an app can write**:
  `CapabilityScope.Current`, `UiDispatcher.Current` and `DevelopmentNotices.Sink`. They are in the
  settable list, where nothing marks them static.
- **Settable properties of interfaces are not listed**: `Web.IComponent`, the two `IChart` and
  `ISheetCalculator` declare a setter, found only in the API files.
- **What the review needed and the script does not read**: which async members take no
  `CancellationToken` (30 of 74); which public types no sample, template or wiki page names (the
  starting list of AR-14); every `Add…`, `Use…` and `Map…` extension with what it extends; public
  members whose signature holds a tuple (20); and which components have no factory (AR-8).
