# Proposal

Closes #2340, a sub-issue of #2194 (a page downloads only what it uses).

## Why

The boot registered everything a browser can do, under the names of the C# interfaces, before any page was built: the camera,
the passkeys, the location, the motion sensor, the file picker, the uploads, the server's stream of events, 23 in all. So
every page of every app downloaded all of it, 32,511 bytes of the core with the upload behind it (11,048 of gzip), though most
pages ask for none.

A page asks by the interface in its constructor or through its context, so eqc knows which ones each module needs.

## What Changes

- eqc writes the class that answers a capability into each place that resolves it, as it already writes the class an app
  registered for a service of its own, and the page's module imports it from the runtime's set. The boot registers nothing.
- The runtime says what a browser can do in one list (`CAPABILITIES`), which the set's manifest carries to eqc.
- The upload (`Upload`), which only a page that sends a file names, is an entry of the set too.
- An app's own interface that carries the name of a capability (an `IClock` of its domain) is answered by the class the app
  registered. The browser's clock was registered first under that name, and won.
- What an app registers for a capability is the server's answer, as before, and its class is no longer compiled for the browser,
  which never used it: one that reads a file or a session failed the build of the page that asked.

A developer writes nothing, and a page that takes `ICamera` gets it as before.

## Impact

- eqc: `BrowserServices`, `RuntimeModules`, `RuntimeSetBuild`, `RuntimeTwins`. The runtime: `standalone-modules.ts`,
  `runtime-exports.ts`, the boot. The library's five twins that ask for a capability.
- No public API of a contract assembly moves, and no setting. `eQuantic.UI.Compiler`, a tool, gains the list and its manifest
  one member.
- `openspec/specs/app-services`, `openspec/specs/served-runtime`.
