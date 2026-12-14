# Design

## How others keep the document small

- **Blazor** (Web App, prerendered): the document carries the page's markup, a few `<!--Blazor:…-->` markers and links:
  `app.css`, the scoped styles bundle and `blazor.web.js` are static files, fingerprinted and cached. Its grid is a
  `<table>` with no classes. Nothing about the theme crosses in the document.
- **React's server rendering** (and Next.js): the markup, a serialized payload for hydration, and links to CSS and
  chunks that are content-hashed and immutable; CSS-in-JS libraries that extract critical CSS write it once per
  document, never per element.
- **Flutter** on the web draws to a canvas, so it has no document to keep small; what it does keep is the rule this
  change applies: what does not change between frames is not rebuilt, and what the engine already holds is not handed
  to it again.

The shared rule: what every page carries alike is a cached, compressed file the document links, and what a page sends
for itself is the markup and the state that only it has.

## Decisions

1. **The shell's stylesheet is a file per theme mode, named by its text's hash.** The frame's rules, the theme's faces
   and the theme's stylesheet depend on the app's options and the request's theme mode only, so each mode has one text.
   It is answered from `/_equantic/shell/<hash>.css`, `immutable`, through the response compression the SDK already puts
   in front of the pipeline for `text/css`. A link in the head is render-blocking, as the inline element was, so the
   page never paints unstyled. Any instance computes the same three texts from its options, so one instance answers an
   address another wrote; a hash none of them writes is not found.
2. **A theme's data is linked the same way, and Photon's is not sent.** The runtime's own theme is generated from
   Photon's tokens, and `theme-bridge.photon.json` pins `ThemeBridge.SerializeJson(PhotonTheme.Instance)` against it on
   both sides, so a theme whose serialization equals Photon's sends nothing. Any other theme is a classic
   `<script src>` before the boot module, which runs it before the module reads `window.__EQ_THEME__`.
3. **The invariant culture's format is not sent.** The runtime boots in `INVARIANT_FORMAT`, which `format-subset.spec.ts`
   compares with what `CultureFormatBridge` writes for the invariant culture, and `installCulture` installs it for a
   format culture with no name when no format is handed. The culture data of a named culture still travels inline: it
   holds the page's strings beside it, and linking it is left to a change of its own (the measurement is in #2283).
4. **The nonce is the policy's.** Without `UseContentSecurityPolicy` no policy reads a nonce, and the attribute was on
   every script, style and module preload. The runtime stamps the nonce it finds on the elements it adds, and finds none.
5. **A control's reset is one class, at an atomic class's specificity.** The seven declarations were the same on every
   pressable; written as `.eq-press { … }` in the theme's stylesheet they cost nine bytes per control instead of about
   seventy. The rule is a single class, like the atomic ones, so an app's `button { … }` does not outrank it, and the
   rules that outrank an atomic class today (`.eq-pressable [disabled]`, `.eq-overlay-passthrough .eq-pressable`)
   outrank it the same way. Both twins write the class in the same place of the attribute, so hydration compares
   equal.
6. **What every layout box declares is one class, first of the theme's class rules.** Every Box, Row and Column
   declared `box-sizing: border-box`, and every one that paints `pointer-events: auto`, as two atomic classes (11,014
   elements of `/grid` each). Dropping them where they change nothing was the other road, and it needs the ancestors:
   `pointer-events` inherits, and a component's subtree is lowered on the client without the rows above it. A class
   the kind carries needs nothing but the kind: `.eq-box { box-sizing: border-box; pointer-events: auto; }`, written
   first of the theme's class rules, at a class's specificity, so every rule after it and every atomic class (a
   transparent box's or row's `pointer-events: none` among them) outranks it, as they outranked nothing before only
   because they never met. Both twins write the class first in the attribute, so hydration compares equal.
7. **The budget is per route of the dashboard, a file each.** The sample is hosted in-process from its own `Program`
   (`DashboardSite`), so the measurement is the document that goes over the wire; asked in English, so the machine's
   culture does not decide its size. One file per route, so two pull requests changing two pages do not conflict on one
   record (the served runtime's budget moved to files per change for the same reason, #1922).

## What is left, measured

- **The markup's atomic classes.** One class per distinct set of declarations, rather than one per declaration, would
  save about 687,000 bytes more on `/grid`, and changes the atomic engine both twins and 108 runtime specs read: a
  change of its own.
- **The grid's wrappers.** The table lowers each cell to a `div` around its content, where Blazor writes a `td`.
- **The culture data** of a named culture (9,230 bytes in `en-PT`).
- **The hydration payload** of `/grid` (82,483 bytes) carries each row's computed `Total`, which the twin recomputes;
  leaving computed properties out of the wire needs the server to know which types the twin revives.
