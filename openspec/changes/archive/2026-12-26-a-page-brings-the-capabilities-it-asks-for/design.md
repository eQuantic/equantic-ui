# Design

## Prior art

- **Flutter** puts a capability in a plugin the app adds to its `pubspec.yaml`. On the web the tool writes a registrant that
  calls every declared plugin's `registerWith` before `main`, so the app downloads each plugin it declared, on its first page,
  whether the page uses it or not. What each platform answers sits behind a platform interface whose `instance` the registrant
  sets.
- **.NET MAUI** gives each capability an interface and a static class whose `Default` answers it (`Geolocation.Default`), all in
  the framework's assembly, trimmed when the app is published. One download, no page to split by.
- **Blazor** has no device API. A component imports a JavaScript module of its own when it needs one
  (`JS.InvokeAsync<IJSObjectReference>("import", "./camera.js")`), so only that component pays, and the developer writes the
  module and the import.

Ours keeps what each does well: an interface the page asks for, as MAUI's and Flutter's; a cost only the page that asks pays, as
Blazor's; and nothing declared, imported or registered by hand, because the compiler reads the constructor.

## Decisions

### 1. The class is written where the service is resolved

An app's own service already crosses this way (#1335): every place that resolves `ILedger` is written
`resolve(provide('ILedger', () => new Ledger(), 'singleton'))`, and naming the class imports it. A capability is the same
sentence with the runtime's class: `resolve(provide('ICamera', () => new $WebCamera(), 'singleton'))`. One rule, one writer
(`BrowserServices.Key`), and what makes the order of the modules irrelevant for the app's services makes it irrelevant here:
the first to ask registers, and the others find the same instance.

*Rejected: an import for its side effect,* a module that registers itself when it loads. The import would name nothing the body
uses, so eqc's rule that the body is the authority on what a module imports would need an exception, and so would every tool that
drops an import nothing reads. *Rejected: a dynamic import on the first call.* `IsAvailable` and `Permission` answer at once, and a
page draws by them.

### 2. The runtime says what a browser can do, once

`CAPABILITIES`, in `standalone-modules.ts`, names each interface, its module and its class. The test that writes the library's
twins copies it into `modules.generated.json`, the set's build into `runtime.modules.json`, and eqc reads it there. The library
itself is written before there is a manifest, so its compiler reads the list from the source (`RuntimeTwins.BrowserCapabilities`).
A test in C# holds the list to interfaces the SDK has, and makes an interface no browser answers say why.

*Rejected: a rule on names* (`ICamera` is `WebCamera`). It holds for all 23 today, and the day one differs, a page would meet an
absence and nothing would have failed.

### 3. The SDK's interface, and not its name

A capability is written only where the interface is the SDK's by its assembly. An app's `App.Shifts.IClock` is the app's, and its
registration answers it. The browser's registry is keyed by the simple name, so such an interface is asked for by its full one:
under one key, the first of two pages a person opens would decide which clock both got. The full name starts at the root
(`global::App.Shifts.IClock`), so an interface in no namespace is told apart as well.

The class is told apart by its name too. The app never wrote `WebCamera`, so nothing keeps it from having a page called that, and
one that takes `ICamera` would build itself. The module imports the runtime's as `WebCamera as $WebCamera`, a name no C# type has.

### 4. What an app registers for a capability stays on the server

The browser's class answered before, since the boot registered it first and what is registered already is kept, and it answers
still. Only the app's class stops being compiled for the browser, where nothing used it. Taking the app's class instead is not a
change of order: the library asks for capabilities as well (a cookie banner for `IConsent`), it is written once for every app, and
the first module to ask would decide which of the two answers the whole page gets.

### 5. An entry is named after its class

A module of its own is an entry named after its file (`regex.js`). A capability's is named after its class: `camera.js`,
`location.js` or `maps.js` could meet a component of the same name in the folder, and a file system that ignores case would
write one over the other.

## What the core keeps

Nothing under `shared/devices/`. The issue expected the boot to need the clock, the frame ticker, the culture's controller and the
dispatcher. The import graph says otherwise: the frame ticker is reached by the animated builder, whose lowering is deferred, and
that module makes one when nothing has; the other three are asked for by pages alone.

## Risks

- **A resolution eqc does not see.** A script of the app's own that asks the container for `'ICamera'` by its text finds nothing
  until a page asked. Nothing documents such a call, and the compiler sees every one written in C#.
- **More modules on a page that asks for several.** Each is preloaded with the page's graph in one round (#2196).
