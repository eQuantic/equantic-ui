# Proposal

Closes #2298, a sub-issue of #2194 (the runtime's size and the benchmark that measures it).

## Why

#2295 (#2283) linked the shell's stylesheet from every document. The bytes and the first working click improved, and the
first contentful paint of a cold load doubled. The benchmark measured `/` going from 312 to 676 ms under its weak 4G,
later than Blazor Server's 376. Measured on the waterfall (the issue's comment), the sheet is the page's one
render-blocking request. It starts as the head's first bytes are read, one round trip after the document's own. Its
5 KB then cross beside the 21 modules the head preloads, which share the emulated link. The paint comes 35 ms after the
sheet arrives: 764 ms against 452 before #2295 on this machine.

## What Changes

- **Every document carries the shell's stylesheet again, by default.** It is a `<style>` in the head, with the nonce
  under a policy, as before #2283. No cookie is written, nothing is fetched after the content, and the document does
  not vary by a cookie. The first paint waits for nothing. Every other saving of #2283 stays: Photon's theme data, the
  invariant culture, the template's comments, the nonce only under a policy, `eq-box` and `eq-press`.
- **Linking is an explicit choice: `AddUI(o => o.UseLinkedShellStylesheet())`.** The first page a browser opens still
  carries the sheet. After its content, it fetches the file with a `<link rel="stylesheet" media="not all">`, which
  blocks nothing, and the response sets the `eq-shell` cookie to the file's hash. A later request whose cookie names
  the file is sent the link, and the cache answers it. The XML documentation and the wiki state the trade-off:
  - it saves the sheet's bytes on every page after the first;
  - it sets a functional cookie, which an app may have to declare in its privacy notice;
  - the document then varies by that cookie, which matters behind a CDN that caches documents.

  Under a cookie consent policy that has not been given, nothing is written and every page carries the sheet.
- **The guard.** `FirstPaintTests` fails when a page's first paint waits for a resource its document does not carry: a
  stylesheet link whose media can match, or a blocking script before its content ends. It reads every dashboard route
  by default, with and without the cookie, and an app under the option on a first visit, a later visit, a stale cookie
  and consent not given. `DocumentBudgetTests` records the default's documents.

For a developer: nothing to write by default. `UseLinkedShellStylesheet()` is there for an app whose visitors open many
documents, and which can declare the cookie.

## Parts reached

- `eQuantic.UI.Server`: `UIOptions.UseLinkedShellStylesheet()` (public, declared in `PublicAPI.Unshipped.txt`),
  `ShellResources.StyleFor`, a `ShellStyle` record, the shell's template and `UIExtensions`.
- The developer surface does not move: the option is fluent C#, not a configuration section, setting or template
  parameter.
- The wiki's pages on the served document, in all five languages.

## Principles

- **The SDK is self-aware** (`CLAUDE.md`, the product principle). By default nobody configures the delivery, and the
  first paint is the fastest the page can have. The option is one fluent call, its cost stated where it is written.
- **Measure, and prefer the instrument that fails** (`docs/PRINCIPLES.md`). The waterfall decided the design, and
  `FirstPaintTests` fails, rather than warns, on a render-blocking resource in a first visit's document.
- **A set is derived, never listed** (`docs/PROVING.md` 6). The guard reads the dashboard's routes off its pages.
