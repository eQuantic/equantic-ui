# Design

## Prior art

- **Flutter** gives each plugin a platform interface with one static `instance`, which the plugin sets as it registers and the app may
  set again (`UrlLauncherPlatform.instance = MyLauncher()`). On the web the tool's generated `main.dart` runs `registerPlugins`
  before the app's `main` (`flutter_tools`, `file_generators/main_dart.dart`), so the app's line always comes second and wins, for the
  app's code and for every package that asks. There is one program, so the class the app names is the class that runs. What it costs:
  the plugin the app replaced is still downloaded.
- **Blazor** has a container per side. A component that runs on both is registered in the server's `Program.cs` and in the client's,
  each naming its own class, and the last registration wins over the ones `WebAssemblyHostBuilder` made. What it costs: the same line
  written twice, and a service forgotten in one of the two fails where the component moves to that side.
- **.NET MAUI** has the app's registration for whoever takes the interface from the container, and a static `Default` for whoever does
  not (`Geolocation.Default`). Its `SetDefault` is internal, so a library that reads the static keeps the framework's class whatever
  the app registered: the same gap as ours, with no way around it.

Ours takes Flutter's outcome, one line that every caller sees, the app's code and the library's; Blazor's freedom of two answers, said
by a mark on the class and not by a second `Program.cs`; and what neither has, a page that downloads only the class that answers.

## Decisions

### 1. The app's registration answers in the browser, and `[ServerOnly]` keeps it out

The app wrote one line in one `Program.cs`, and .NET's container hands its class to whoever asks. A browser that hands another is a
difference nobody chose. An answer for the server alone is real (a storage kept in the person's session), and a class that cannot run
in a browser has a mark for that already.

This replaces the fourth decision of `a-page-brings-the-capabilities-it-asks-for`, which kept every such class on the server because
the library asks too and its modules are written once. Decision 2 is what makes both answer alike.

*Rejected: inferring it from what the class does* (reads a file, so it is the server's). Whether the browser runs the app's class would
turn on a line inside a method, and an edit there would change who answers with nothing said.

*Rejected: a method of its own* (`AddBrowserSingleton`). The developer would learn a second way to register, for the case the
ordinary line already states.

### 2. The app's module says it before the library's asks

The library's modules are written once for every app, and build the browser's class. `provide` keeps the first registration of a
name, so the app's class answers everywhere when it is registered before a component of the library builds. A module of the app that
imports one of the set's reads, from the manifest, the capabilities that entry reaches, and where the app registered a class for one,
the module opens with the registration, before anything it declares:

```javascript
import { $eq, StatelessComponent } from "@equantic/runtime";
import { CookieConsent } from "@equantic/runtime/CookieConsent.js";
import { ShopConsent } from "./ShopConsent";

$eq.services.provide('IConsent', () => new ShopConsent(), 'singleton');

export class Home extends StatelessComponent { … }
```

A module is evaluated whole before anything it declares is built, and nothing of the library builds a component by itself, so the
order of the pages, of the layout and of the modules of one page decides nothing. The factory runs when the first caller resolves it.

What an entry reaches is the set's own graph, which the manifest already holds file by file. The manifest gains the file that holds
each capability's class, since the bundler may put a class two entries share in a chunk of another name.

*Rejected: registering every class of the app's in the page's boot.* Every page would download the class and what it takes, and #2340
took out exactly that.

*Rejected: a module of its own, imported for its effect.* The app's `package.json` may say `"sideEffects": false`, and the bundler
then drops an import nothing reads (measured with the embedded bun). A statement inside the module that needs it is always kept.

*Rejected: `provide` replacing what is registered.* An instance of the browser's class may already have been handed out.

### 3. What the build cannot tell, it refuses

The container's answer on the server depends on the order the code runs in, and eqc reads the code without running it.

| What the app writes | The browser's answer |
|---|---|
| `Add…<IConsent, ShopConsent>()` | `ShopConsent`: whether it runs before `AddUI` (whose own registrations are `TryAdd…`) or after |
| `TryAdd…` before `AddUI`, in one body, or with no `AddUI` | `ShopConsent` |
| `TryAdd…` after `AddUI`, in one body | the browser's: the line registers nothing on the server either |
| `TryAdd…` in a method of the app's own | refused, with `Add…` as the line that answers either way |
| a factory or an instance that hands out a class of the app's | refused, with the line that registers the class |
| two classes, or two lifetimes | refused |
| a class of the app's beside one the build cannot name (a package's) | refused: the server may hand out either |
| a class for a capability no browser has (`ISecretStore`) | that class |
| a class marked `[ServerOnly]` | the browser's |
| a package's class, or a factory whose code says no more than the interface, alone | the browser's, as before |

The last row is a limit, and the wiki states it with the methods that are read: `AddSingleton`, `AddScoped`, `AddTransient` and their
`TryAdd` forms.

A class the browser builds needs its constructor's parameters there. A parameter no browser can give (`HttpContext`, `ISecretStore`)
is refused where the class is registered for a capability, though the same parameter of the app's own service is handed what the
container has: before the app's line the browser had an answer, and the page would trade it for one that throws.

### 4. A module only a referenced project's names is written

A component of a class library draws the consent banner, and the class registered for it is the app's, which the library cannot name.
The library's module imports it, so the build writes what the modules of the referenced projects reach in the app as it writes what
the app's own reach. It follows the classes the library's module was written with, by symbol, and never the names it imports: a library's
`Order` beside an entity of the app's of that name is the library's.

## Risks

- **A class that ran on the server alone starts to cross.** It is a break, on purpose, in preview. The build fails where the class
  does what a browser cannot, and the message says the mark. One that compiles on both sides starts to answer in the browser, which
  is what its line says.
- **A served build that reuses compiles.** What answers each capability is part of what the build compares, so a changed registration
  writes every module again.
