# server-actions Specification

## Purpose
What the SDK's Server Action endpoint accepts: a call the app's own pages make, and none another
site makes for them.

## Requirements

### Requirement: A Server Action refuses a request from another site

The Server Action endpoint SHALL refuse with 403, before the action runs, a request whose `Origin`
is neither the app's own host nor an origin the app allows, the opaque `null` included, and a request
without an `Origin` whose `Sec-Fetch-Site` is `cross-site` or `same-site`. A request with neither
header SHALL run. The app's own host SHALL be the request's `Host`, compared by host and port, a `Host` without a
port standing for the origin scheme's default one, and a raw `X-Forwarded-Host` SHALL NOT be read.

#### Scenario: The app's own page

- **WHEN** an action is posted with `Origin: https://app.example` to the host `app.example`
- **THEN** it runs

#### Scenario: The app's own page at an IPv6 address

- **WHEN** an action is posted with `Origin: https://[::1]:8443` to the host `[::1]:8443`
- **THEN** it runs

#### Scenario: The same host on another port

- **WHEN** an action is posted with `Origin: https://app.example` to the host `app.example:80`
- **THEN** the answer is 403 and the action does not run

#### Scenario: Another site

- **WHEN** an action is posted with `Origin: https://evil.example` to the host `app.example`
- **THEN** the answer is 403 and the action does not run

#### Scenario: An opaque origin

- **WHEN** an action is posted with `Origin: null`
- **THEN** the answer is 403 and the action does not run

#### Scenario: No origin, and the browser says cross-site

- **WHEN** an action is posted with no `Origin` and `Sec-Fetch-Site: cross-site`
- **THEN** the answer is 403 and the action does not run

#### Scenario: Not a browser

- **WHEN** an action is posted with neither `Origin` nor `Sec-Fetch-Site`
- **THEN** it runs

#### Scenario: A forwarded host the request writes itself

- **WHEN** an action is posted with `Origin: https://evil.example` and `X-Forwarded-Host: evil.example` to the host `app.example`
- **THEN** the answer is 403 and the action does not run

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

### Requirement: A Server Action is known by its symbol

A component's method SHALL be a Server Action when its symbol carries `[ServerAction]`, wherever a model
holds its tree, whichever spelling C# accepted: its body SHALL never cross, and its twin SHALL hold the stub
written from its signature. A partial method SHALL be one action.

#### Scenario: Marked through an alias

- **WHEN** `using Rpc = eQuantic.UI.Primitives.ServerActionAttribute;` marks a component's method `[Rpc]`, and
  its body reads a file
- **THEN** the build succeeds, the twin invokes `Home/Archived`, and nothing of the body crosses

#### Scenario: Named through an alias

- **WHEN** the same method is marked `[Rpc(Name = "Stored")]`
- **THEN** the twin invokes `Home/Stored`

#### Scenario: The defining half of a partial method

- **WHEN** `[ServerAction]` is written on the defining half of a partial method, and the body on the other
- **THEN** the twin holds one stub and nothing of the body

### Requirement: A Server Action runs in the culture of its page

The runtime SHALL name the page's format culture and language on every Server Action call, in the
`culture` and `ui-culture` query keys, so the app's request localization applies them ahead of the cookie
and `Accept-Language`. A culture the app does not support SHALL be refused there, and the next provider
SHALL decide. A page with no culture installed SHALL name none.

#### Scenario: A Portuguese page with an English browser

- **WHEN** a page in `pt-BR` calls an action, with `Accept-Language: en` and no culture cookie
- **THEN** the handler runs in `pt-BR`, and `1234.5.ToString("N1")` answers `1.234,5`

#### Scenario: A cookie that says otherwise

- **WHEN** a page in `pt-BR` calls an action with a culture cookie that says `es`
- **THEN** the handler runs in `pt-BR`

#### Scenario: A switch with no reload

- **WHEN** a page switches from `pt-BR` to `es` and calls an action
- **THEN** the call names `es`

#### Scenario: A culture the app does not support

- **WHEN** a call names `de`, which the app does not support, with `Accept-Language: pt-BR`
- **THEN** the handler runs in `pt-BR`

#### Scenario: A call that names no culture

- **WHEN** a call names no culture
- **THEN** the cookie and `Accept-Language` decide, as they do for any request

### Requirement: A Server Action is authorized by the rule a page is

A Server Action SHALL be authorized by the rule a page is: the SDK's `[Authorize]` and `[AllowAnonymous]`
and ASP.NET Core's alike, every one a member carries, combined into one policy, the app's
`FallbackPolicy` standing for none, the policy's authentication schemes authenticated, and the request
as the policy's resource. An action SHALL read its component's attributes and then its method's, and a
method's `[Authorize]` SHALL set aside its component's `[AllowAnonymous]`. A caller the policy does not
authenticate SHALL be answered 401, one it does not authorize 403, and the action SHALL NOT run.

#### Scenario: ASP.NET Core's attribute on the page

- **WHEN** a component marked with ASP.NET Core's `[Authorize(Roles = "Admin")]` has an action, and it is called anonymously
- **THEN** the answer is 401 and the action does not run

#### Scenario: The page's scheme

- **WHEN** a component requires the `Staff` scheme, and its action is called by a user the default scheme signed in
- **THEN** the answer is 401

#### Scenario: The fallback policy

- **WHEN** the app's fallback policy requires a signed-in user, and an action that names no requirement is called anonymously
- **THEN** the answer is 401, and an action marked `[AllowAnonymous]` still runs

### Requirement: A Server Action's id is unique by construction

A Server Action's id SHALL be its component's CLR full name and the action's name, written by eqc and
registered by the server from the same declaration. Two methods registered under one id SHALL stop the app
at start, naming both.

#### Scenario: Two components of one name

- **WHEN** two components named `Invoices`, in two types or two scanned assemblies, each have an `Export` action
- **THEN** each action has an id of its own, and a call runs the one it names

#### Scenario: Two methods under one id

- **WHEN** two methods of one component register under one id
- **THEN** the app stops at start, naming both methods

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

### Requirement: A Server Action states how long the browser waits for it

An action marked `[ServerAction(TimeoutSeconds = n)]` SHALL be invoked by its stub with `timeoutMs` set to
`n` seconds, and the browser SHALL abandon the call, throwing, only once that time has passed. An action that
states no timeout, or 0, SHALL keep the runtime's 30 seconds and its stub SHALL be written as before. The value
SHALL be read as a constant of any type C# converts to `int`, one a base of another project states included, and a value below 0 or above 600, or one the build cannot read as a constant,
SHALL be refused at build time with EQ2017, at the argument's line.

#### Scenario: An action that states two minutes

- **WHEN** a page declares `[ServerAction(TimeoutSeconds = 120)] Task<string> Run()`
- **THEN** its stub calls `invoke('<id>', [], { timeoutMs: 120000 })`, and a call still unanswered at 30 seconds goes on waiting until 120

#### Scenario: An action that states none

- **WHEN** a page declares `[ServerAction] Task<string> Load()`
- **THEN** its stub calls `invoke('<id>', [])`, and the call is abandoned at 30 seconds

#### Scenario: A constant expression

- **WHEN** an action states `TimeoutSeconds = TwoMinutes`, where `const int TwoMinutes = 2 * 60`
- **THEN** its stub hands `{ timeoutMs: 120000 }`

#### Scenario: A value the stub could not honour

- **WHEN** an action states `TimeoutSeconds = -5`, `601` or `60 * 60`
- **THEN** the build fails with EQ2017 at the line of that argument, naming the component, the action and the value

#### Scenario: A constant of a narrower type

- **WHEN** an action states `TimeoutSeconds = Wait`, where `const short Wait = 120`
- **THEN** its stub hands `{ timeoutMs: 120000 }`, where the call was abandoned at 30 seconds

### Requirement: An accessor is never a Server Action

The server SHALL register as a Server Action a component's method alone, never an accessor, whatever the
assembly carries: an event's `add` or `remove`, or a property's or an indexer's `get` or `set`, marked
`[ServerAction]` SHALL have no id, a request naming one SHALL be answered as an action that does not
exist, and its body SHALL never run. An app whose only `[ServerAction]` marks are on accessors SHALL be
an app with no Server Actions.

#### Scenario: The registry skips an accessor

- **WHEN** a component declares `public event Action Fired { [ServerAction] add …; remove …; }`,
  `public string Label { [ServerAction] get => "x"; }` and `[ServerAction] public string Load() => "ok";`, and its
  assembly is scanned
- **THEN** `<Component>/Load` is an action, and `<Component>/add_Fired` and `<Component>/get_Label` are none, where
  both were registered

#### Scenario: A request naming an accessor

- **WHEN** a request posts to `<Component>/add_Fired` with `[null]` or `[]`, or to `<Component>/get_Label` with `[]`
- **THEN** each is answered 404 and no accessor's body runs, where `add_Fired` was answered 500 and `get_Label` ran
  its body and answered its value

#### Scenario: An app whose only mark is on an accessor

- **WHEN** the only `[ServerAction]` an app's assemblies carry is on a getter
- **THEN** the app reports no Server Actions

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

#### Scenario: An authorization service that fails

- **WHEN** an app's `IServerActionAuthorizationService` throws, or cannot be built, when an action is posted
- **THEN** the answer is a JSON error with status 500, logged

#### Scenario: An authorization service that only a request can build

- **WHEN** an app registers a scoped authorization service whose dependency reads the request in its constructor, or
  can only be disposed asynchronously
- **THEN** the app starts, since `MapUI` builds no authorization service, and a posted action runs

### Requirement: A Server Action takes and answers a rectangular array

A Server Action SHALL take a rectangular array as a parameter and answer one, each as its lengths beside its elements.
A payload whose lengths are not the parameter's rank, are not lengths .NET can create, or do not count the elements sent
SHALL be refused as one that cannot be read, before an array of the size it names is created.

#### Scenario: An action that turns a grid

- **WHEN** a page calls an action that takes an `int[,]` and answers it with its rows and columns exchanged
- **THEN** the action reads the elements at their places, and the page's code reads the answer as an `int[,]`

#### Scenario: Lengths that do not count what was sent

- **WHEN** a request sends `{"lengths":[2147483647,2147483647],"items":[]}` for an `int[,]`
- **THEN** it is refused as a payload that cannot be read, and no array is created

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

### Requirement: A Server Action gives nothing back by reference

An answer carries the action's result alone, so a Server Action with a `ref` or an `out` parameter SHALL fail the build with EQ2022, at
the parameter, naming the component, the action and the parameter, and saying to answer a value that holds both. One error SHALL be
reported for each such parameter. An action that answers by reference (`ref` or `ref readonly`) SHALL fail the same way, at its return
type. A component declared inside another SHALL be charged with its own actions, and the outer one with none of them. An `in` or a `ref readonly` parameter, which the action only reads, SHALL build and SHALL be sent as
its value, a `CancellationToken` being the request's as it is by value. A `[ServerOnly]` method SHALL keep every shape C# has.

#### Scenario: An out parameter

- **WHEN** a component declares `[ServerAction] public Task<bool> TryFind(string word, out string label)`
- **THEN** the build fails with EQ2022 at `out string label`

#### Scenario: A token by reference

- **WHEN** an action declares `ref CancellationToken stop`
- **THEN** the build fails with EQ2022 at that parameter, where the stub kept the token in the browser and the server refused the call

#### Scenario: A result by reference

- **WHEN** an action declares `public ref int Count()`
- **THEN** the build fails with EQ2022 at `ref int`

#### Scenario: An action of a component inside another

- **WHEN** a component declares a nested component whose action takes `out string label`
- **THEN** the error names the nested component, and the outer one builds with its own actions

#### Scenario: A parameter that is only read

- **WHEN** an action declares `in int count`, or `ref readonly int count`
- **THEN** it builds, and its stub sends the count

#### Scenario: A method that stays on the server

- **WHEN** a `[ServerOnly]` method of the component declares `out string label`
- **THEN** it builds, and nothing of it crosses

#### Scenario: An argument passed with in, through an interface

- **WHEN** a page calls an action that takes `in int count` through an interface the component implements
- **THEN** the server receives the count, where the browser sent the object it hands an `in` argument in

### Requirement: A Server Action takes and answers a tuple and a pair

A Server Action SHALL take a value tuple or a `KeyValuePair` as a parameter, alone or in a collection, where it may take each type they hold,
and SHALL answer one. An array that has not the tuple's items, or a value that is no array, SHALL be refused as one that cannot be read. A
tuple that holds a type an action may not take SHALL be refused as that type is.

#### Scenario: An action that takes and answers them

- **WHEN** a page calls `Traded((string Word, long ID) asked, List<KeyValuePair<string, decimal>> offers)`, which answers a
  `(long Total, KeyValuePair<string, decimal> Best)`
- **THEN** the action reads each item as its type, and the page reads `Total` as a long and `Best.Value` as a decimal

#### Scenario: An array of another length

- **WHEN** a request sends `[1]` for an `(int, string)`
- **THEN** it is refused as a payload that cannot be read

### Requirement: A Server Action takes what crosses whole, and the build says what does not

A Server Action SHALL take a parameter of the app's own class, record, struct or enum, of each type of .NET's own that crosses whole from the
browser to the server and back, and of an array, a collection, a tuple or a pair of them. The types of .NET's own SHALL be one list, which the
endpoint reads before it reads an argument and the build reads where the action is declared. A parameter the server would refuse for its
type SHALL fail the build with EQ2023, at the parameter, naming the type it holds where that is what is refused. Whose a type is SHALL be
its assembly's to say and never its namespace's, in the build as on the server: the app's own types are taken whatever their namespace. A type
of .NET's base library SHALL be taken by the list alone, whatever the app opted in, and one the list does not hold SHALL fail the build,
whichever reference assembly the app compiles against names it. A type of a package, or of any other assembly of .NET's
(`System.Collections.Immutable`, `System.ObjectModel`, `System.Text.Json`), SHALL build, and be refused by the server unless the app opted its
assembly in. A generic collection, whoever declares it, SHALL be taken only where each type it is made of is, and a dictionary of .NET's that the
wire writes and never reads, an `ImmutableDictionary` or a `ConcurrentDictionary`, SHALL be refused by both, its assembly opted in or not. An
interface of the app's, a pointer, a `ref struct` and an abstract class with no converter of its own SHALL fail the build: `[JsonDerivedType]`
reads one by a discriminator, and a page writes none. What the members of a class of the app's are is not asked. A `byte[]` is the one type of the list a page's own value of which is still refused
(#2848). An argument that is no value of its type, a number out of its range among them, SHALL be refused as a payload that cannot be read.

#### Scenario: A date, a set and a queue

- **WHEN** a page calls `Taken(DateOnly day, HashSet<DateOnly> off, Queue<long> waiting)`
- **THEN** the action is handed the values the page built, and what it answers of them is what C# declares

#### Scenario: A type the server refuses

- **WHEN** a component declares `[ServerAction] Task Note(StringBuilder text)`
- **THEN** the build fails with EQ2023 at `StringBuilder text`

#### Scenario: A type held by another

- **WHEN** a component declares `[ServerAction] Task Ask((string Word, Range Part) asked)`
- **THEN** the build fails with EQ2023 at that parameter, and the message names `Range`

#### Scenario: An upload inside another value

- **WHEN** a component declares `[ServerAction] Task Keep(List<UploadedFile> scans)`
- **THEN** the build fails with EQ2023, and says to take the file as a parameter of its own

#### Scenario: A type of a package

- **WHEN** an action takes a type of a package and the app calls `AllowServerActionTypesFrom` with its assembly
- **THEN** it builds and is called, and without that call the server refuses it

#### Scenario: A type of the base library an app opted in

- **WHEN** an app calls `AllowServerActionTypesFrom(typeof(object).Assembly)` and a request reaches an action that takes a `StringBuilder`
- **THEN** the server refuses the argument, as with no assembly opted in

#### Scenario: A type of the base library the reference assemblies name elsewhere

- **WHEN** an action takes a `Vector2`, which an app compiles from `System.Numerics.Vectors`, or an `ImmutableList<int>`
- **THEN** the first fails the build with EQ2023, and the second builds and is taken once the app opts its assembly in

#### Scenario: An abstract class

- **WHEN** an action takes an abstract class of the app's, with `[JsonDerivedType]` or without
- **THEN** the build fails with EQ2023, and one with a `[JsonConverter]`, or an attribute the app derives from it, builds

#### Scenario: A collection of an assembly the app opted in

- **WHEN** an app opts in the assembly of `ImmutableList<T>`, and actions take an `ImmutableList<int>` and an `ImmutableList<object>`
- **THEN** the first builds and is called, and the second fails the build with EQ2023 and is refused by the server, naming `object`

#### Scenario: An app's type in a namespace of .NET's

- **WHEN** an app declares `record Basket(string Name)` in `Microsoft.Contoso.Shop` and an action takes one
- **THEN** it builds and is called

#### Scenario: A number out of range

- **WHEN** a request sends `["99999999999999999999"]` for a `long`
- **THEN** it is answered 400, where it was answered as the action's failure, and so is a `SortedList` whose keys have no order

#### Scenario: A later .NET

- **WHEN** a version of .NET brings a type System.Text.Json reads as one value or as a collection
- **THEN** the suite fails until the type is on the list, with a case that shows it crosses, or is listed with the reason it is not

### Requirement: A stack keeps its top across the wire

A `Stack<T>` an action takes or answers, alone, in another collection or as a member of an app's type, SHALL have on the server the order the page
gave it, and in the page the order the server gave it. System.Text.Json writes one from its top and pushes what it reads, which turned it over.

#### Scenario: A stack inside a record

- **WHEN** a page calls an action that takes `record Undo(Stack<string> Steps)` with `ccc` on top, and the action pops it and answers the record
- **THEN** the action pops `ccc`, and the page reads the one under it at the top of what it is answered

### Requirement: A mark the server registers no action for fails the build

The server registers an action for a component's public instance method alone. A `[ServerAction]` on anything else that
the browser would be given SHALL fail the build with EQ2025, once, at the mark, wherever C# takes one: a method of a type
that is no component, an interface's method whichever type takes it, a component's method that is not public, is static or
implements an interface explicitly, an operator, a conversion, a finalizer, a local function or a lambda. The message
SHALL name the type and the method and say what to write instead. A static class that crosses as functions SHALL be asked
of each method the browser is given, wherever it stands in the class. A mark in code the browser is given nothing of SHALL
say nothing: a type or a static method no page reaches, a `[ServerOnly]` type or method, and what a `[ServerOnly]` method or
an action holds. The mark is the framework's attribute, which no other SHALL derive from. Where a compiled package's interface
marks a method, the app's body that runs for a type that crosses, an heir's override included, SHALL be refused at that body,
unless it is an action itself or stays on the server, and a member the app leaves abstract SHALL say nothing. A component is
a type over the framework's `UiComponent`, whatever the app names its own classes, and one declared `file` SHALL be refused
an action, one it inherits the mark of by an override included, since the server knows it by the name C# writes for it.

#### Scenario: A class that is no component

- **WHEN** a page calls `new Store().Of()`, and `Store` is a class whose `Of` is marked `[ServerAction]`
- **THEN** the build fails with EQ2025 at the mark, naming `Store.Of()`, where the body was written into the page's code

#### Scenario: An interface's method

- **WHEN** an interface marks a method, with a body or without one, and a component or a class the page uses implements it
- **THEN** the build fails with EQ2025 at the interface's mark, once however many types take it

#### Scenario: An interface of a compiled package

- **WHEN** a package with no sources marks an interface's method, and a class or a component of the app implements it with a
  method of its own that carries no mark
- **THEN** the build fails with EQ2025 at the app's method, and builds once that method is a component's public `[ServerAction]`
  or is marked `[ServerOnly]`

#### Scenario: A base that leaves a package's method to its heirs

- **WHEN** `abstract class Shelf : StatelessComponent, IStore` declares `public abstract Task<string> Of(int n)` for the package's
  method, and `Store : Shelf` overrides it
- **THEN** the build succeeds where the override is a `[ServerAction]`, and fails with EQ2025 at the override where it carries no
  mark, whatever `Shelf` marks its own with

#### Scenario: An override in a file's own component

- **WHEN** `file class Store : Shelf` overrides a method `Shelf` marks `[ServerAction]`
- **THEN** the build fails with EQ2025 at the override, where its stub called a name the server does not have

#### Scenario: A component's method nobody can call

- **WHEN** a component marks a `private`, `protected`, `internal` or `static` method, or an explicit implementation
- **THEN** the build fails with EQ2025 at the mark, where the page held a call the server had no action for

#### Scenario: Code inside a method

- **WHEN** a local function or a lambda is marked, of a component or of any type
- **THEN** the build fails with EQ2025 at the mark, naming the method it is in and saying to move the code into an action,
  since `[ServerOnly]` keeps neither on the server

#### Scenario: One method of a static class

- **WHEN** a static class with no state declares a constant or a method before a marked one, and a page calls the marked one
- **THEN** the build fails with EQ2025 at the mark, and where the page calls the other alone it succeeds

#### Scenario: An override that answers another type

- **WHEN** a component overrides a marked `Task Of(int n)` with `override Task<string> Of(int n)`, marked or not
- **THEN** the build fails with EQ2025 at the override, naming both and the type to return, where .NET keeps the two
  apart and the server would answer the page with what the base's declares

#### Scenario: What the server registers

- **WHEN** a mark stands on a public instance method of a component, nested or internal, or on a `virtual` one of a generic component
- **THEN** the build succeeds, and the stub calls the id the server registers

#### Scenario: Code no page is given

- **WHEN** a marked method is on a type no page reaches, or on one that is `[ServerOnly]`, or the mark stands in the body of
  a `[ServerOnly]` method or of an action
- **THEN** the build says nothing

### Requirement: The build and the server read one mark

A method that overrides a marked one SHALL be a Server Action of its own type, since the attribute is inherited: its body
SHALL never cross, and its stub SHALL call the id the server registers it under, with the name and the wait its base
states where it states none. An action's `Name` SHALL be read as the constant C# reads, and written into the stub as that text, whatever it holds. What an action's body reads
SHALL NOT be written into the page for the browser.

#### Scenario: An override that says nothing

- **WHEN** a component overrides a method its base marks `[ServerAction(Name = "Kept", TimeoutSeconds = 40)]`
- **THEN** its twin invokes `<the component>/Kept` with `{ timeoutMs: 40000 }`, and nothing of its body crosses, where
  the body was written as client code

#### Scenario: A name that is a constant

- **WHEN** an action states `Name = Names.Stored`, where `const string Stored = "Kept"`
- **THEN** the stub invokes `<the component>/Kept`, where it called an action named by the expression, and an apostrophe or a
  line break in the name is the name's

#### Scenario: A service an override reads

- **WHEN** a page's override of a marked method reads a service its constructor takes, and nothing else of the page does
- **THEN** nothing of the service is written into the page

### Requirement: A Server Action a call cannot name fails the build

A call names an action by its component and its name alone. A `[ServerAction]` that is generic, one of a generic component no heir
can override, and a second one under a name the component has, by `new` or by a stated `Name`, SHALL fail the build with EQ2025
where it is declared, saying what to write instead. A component that derives from a generic one and leaves its action as it is SHALL
fail it at its name, the first of a line alone, and code that makes the generic one SHALL fail it where it does, as SHALL code of the
browser's that calls the generic one's by `base`. An action a component inherits SHALL count, and overloads of one name SHALL
stay EQ1007's. The server SHALL register nothing for a generic component, and SHALL stop at start over a generic action, naming it.

#### Scenario: A generic action

- **WHEN** a component declares `[ServerAction] public Task<T> Read<T>(string key)`
- **THEN** the build fails with EQ2025 at the mark, and says to write one for each type the page asks for

#### Scenario: A generic component

- **WHEN** `class Shelf<T> : StatelessComponent` declares an action that is not `virtual`
- **THEN** the build fails with EQ2025 at the mark, and a `virtual` one builds, for the component that overrides it

#### Scenario: A generic component's action nobody overrides

- **WHEN** `class Books : Shelf<string>` overrides no action of `Shelf<T>`, or a page writes `new Shelf<int>()`
- **THEN** the build fails with EQ2025 at `Books`, saying to override it there, or at the `new`, saying to make a component that does

#### Scenario: A generic component's action called by `base`

- **WHEN** `Books` overrides `Of`, and its `Click` awaits `base.Of()`
- **THEN** the build fails with EQ2025 at the call, saying to make it in an action, where the server runs `base.Of()` as C# does

#### Scenario: One that hides its base's

- **WHEN** a component declares `[ServerAction] public new Task<int> Of()` over a base's action `Of`
- **THEN** the build fails with EQ2025 at the heir's, where the server stopped at start

#### Scenario: One that hides its base's under a name of its own

- **WHEN** the heir's states `Name = "Mine"`, or the base's is no action
- **THEN** it builds, and a call of each runs the one C# calls

#### Scenario: Two under one name

- **WHEN** two methods of a component state `Name = "Save"`, or one states the name another has
- **THEN** the build fails with EQ2025 at the second

### Requirement: The answer of a Server Action with no Task is waited for, or the build refuses its reading

The browser has an action's answer later. Where code reads the answer of a `[ServerAction]` that returns neither a `Task` nor a
`ValueTask`, the call SHALL be awaited where C#'s own code is async, and so SHALL one nobody reads there, since what C# writes after
it runs after the action. Anywhere else a call whose answer is read, and such an action
handed on as a delegate that answers, SHALL fail the build with EQ2026 at the call, and a call nobody reads SHALL build. A cast
that something is written for, such as an enum's to a number, reads the answer. The filter of a `catch` waits for nothing, so a call read there SHALL fail it in async code too. Neither does `SetState`: a call read in a
lambda handed to it SHALL fail the build, async or not, and an async method or local function handed to it that reads one SHALL at its
name there. A call nobody reads in such a lambda SHALL NOT be awaited, since the screen is drawn with the state set after it. An action like it that implements an interface's method, or overrides a method that is no action, SHALL fail the build with EQ2026
at the action, since a call through that method names no action, unless the method is `[ServerOnly]`. One that answers nothing SHALL be neither.
A function the compiler writes around C# code to run it in place SHALL be async, and awaited, where that code awaits, and a `Task` that
code answers SHALL be handed on as it is, waited for only where C# awaits it.

#### Scenario: Read in an async method

- **WHEN** an async method computes `Greeting("Ana") + "!"`, and `Greeting` is a `[ServerAction]` that returns `string`
- **THEN** it answers what .NET answers, where it was the text of a promise

#### Scenario: An answer in an arm

- **WHEN** an async method answers `Count() switch { 3 when IsOpen() => Greeting("Ana"), _ => await Later() }`
- **THEN** each part is awaited where C# runs it, and an arm C# does not reach calls nothing. The module held an `await` in a
  function that was not async, and did not load

#### Scenario: A `Task` an arm answers

- **WHEN** an async method keeps `await Kind() switch { 1 => Load(), _ => Reload() }` in a `Task<string>`, and awaits it later
- **THEN** what stands between the two runs before the task ends, and an exception of the task leaves at its `await`

#### Scenario: Read where nothing can wait

- **WHEN** a getter, a field, `Build`, or a lambda or a local function that is not async reads the answer
- **THEN** the build fails with EQ2026 at the call, and says to read it in async code or to answer a `Task`

#### Scenario: Read in a filter, or while the state is set

- **WHEN** an async method reads the answer in `catch (Exception) when (IsOpen())`, or in `SetState(async () => _said = Greeting("Ana"))`
- **THEN** the build fails with EQ2026 at the call, and says to read it before the `try`, or before `SetState`

#### Scenario: An async method handed to `SetState`

- **WHEN** a page writes `SetState(Fill)`, and `Fill` is an `async void` method that reads the answer
- **THEN** the build fails with EQ2026 at `Fill` in that call, and `Fill()` called anywhere else builds

#### Scenario: An answer a `Task` takes

- **WHEN** code that is not async writes `Task.FromResult(Greeting("Ana"))`, or `Task.Run(() => Greeting("Ana"))`
- **THEN** it builds, and who awaits the `Task` reads the answer

#### Scenario: An answer converted on its way to a `Task`

- **WHEN** that code writes `Task.FromResult((int)Kind())` over an enum, or `Task.FromResult<long?>(Count())`
- **THEN** the build fails with EQ2026 at the call, and `Task.FromResult<object>(Greeting("Ana"))`, which writes nothing, builds

#### Scenario: Handed on as a delegate

- **WHEN** a page passes such an action as a `Func<string>`
- **THEN** the build fails with EQ2026 at the action's name, and one that answers nothing builds as an `Action`

#### Scenario: Through a contract

- **WHEN** such an action implements an interface's `string Of()`, or overrides `ToString()`
- **THEN** the build fails with EQ2026 at the action, once however many types inherit it or take the interface
