# Proposal

Closes #2967, a sub-issue of #2901 (known defects before 1.0).

## Why

An app replaces an answer of the SDK's with a class of its own, `builder.Services.AddSingleton<IConsent, ShopConsent>()`, and the
class answers on the server and on Photon. In the browser the runtime's own class goes on answering, and nothing says so: the build
passes, the page runs, and the app's class is never built there. The wiki's Storage page says the opposite under "Bringing your own".

## What Changes

- The class an app registers for a capability of the SDK's answers in the browser too, with the lifetime the app wrote, for the
  code the app writes and for the components of the library that ask for the capability themselves (`CookieConsent` for `IConsent`,
  `FileUpload` for `IFilePicker` and `IUploads`, `Markdown` for `ITextClipboard`).
- A class marked `[ServerOnly]` is the server's answer alone, and the browser answers with its own class.
- **BREAKING**: a class registered for a capability crosses to the browser, so one that does what no browser can (reads a file, takes
  the `HttpContext`) fails the build until it is marked `[ServerOnly]`. The message names the class, the capability and the mark.
- The build refuses (EQ2116) the registrations whose answer in the browser it cannot tell: a class handed by a factory or an
  instance, two classes for one capability, a `TryAdd…` whose turn beside `AddUI` it cannot read.
- A type of the app's that only a referenced project's module names is written, with what it reaches.

The migration line: `[ServerOnly]` on a class that answers a capability on the server alone.

## Impact

- eqc: `ServiceRegistrations`, `BrowserServices`, the four writers of a module, `AppBuild`, `RuntimeSetBuild` and `RuntimeModules`.
- The runtime's manifest names, for each capability, the file of the set that holds its class. No byte of the runtime moves.
- Photon: nothing. Its container is the app's own, where the registration always won.
- No public API of a contract assembly moves, and no setting. `eQuantic.UI.Compiler`, a tool, gains a record and changes the
  constructor of `RuntimeModules`.
- `openspec/specs/app-services`.
- Principles: the developer writes only C# in `Program.cs`, and an instrument that fails beats one that warns.
