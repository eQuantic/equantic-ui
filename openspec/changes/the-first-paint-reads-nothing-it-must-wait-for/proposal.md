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

- **A first visit paints from its document.** A browser without the shell's stylesheet is sent its text in the head's
  `<style>`, as before #2283, byte for byte the linked file. It has no `eq-shell` cookie, or one that names another
  file. After the page's content, the document fetches that file with a `<link rel="stylesheet" media="not all">`,
  which applies to nothing and waits for nobody. The response sets `eq-shell` to the file's hash.
- **Every later page keeps #2283's saving.** A request whose `eq-shell` names the sheet the page paints from is sent
  the link, which the browser's cache answers, and nothing else.
- **The app's consent policy decides the cookie.** Under `UseCookiePolicy` with consent not given, nothing is written
  and every page carries the sheet: the first paint is as early, and only the bytes of a later page are lost.
- **The guard.** `FirstPaintTests` fails when any dashboard route, on a first visit, waits for a stylesheet link whose
  media can match, or for a classic script with a source before its content ends. It also holds the cookie both ways and
  the consent case. `DocumentBudgetTests` records the first visit's document, which is the later page's plus the sheet.

For a developer: nothing to write. The SDK decides per request. An app with a cookie consent policy already has the
setting that governs it.

## Parts reached

- `eQuantic.UI.Server`: `ShellResources.StyleFor`, a `ShellStyle` record, the shell's template and `UIExtensions`.
- No public surface moves (the types are internal), and no developer surface moves (no setting, section or template
  parameter).
- The wiki's pages on the served document, in all five languages.

## Principles

- **The SDK is self-aware** (`CLAUDE.md`, the product principle). The server knows which sheet it sent, and the browser
  says whether it has it. Nobody configures the delivery.
- **Measure, and prefer the instrument that fails** (`docs/PRINCIPLES.md`). The waterfall decided the design, and
  `FirstPaintTests` fails, rather than warns, on a render-blocking resource in a first visit's document.
- **A set is derived, never listed** (`docs/PROVING.md` 6). The guard reads the dashboard's routes off its pages.
