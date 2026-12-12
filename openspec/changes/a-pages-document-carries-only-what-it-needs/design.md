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
6. **The budget is per route of the dashboard, a file each.** The sample is hosted in-process from its own `Program`
   (`DashboardSite`), so the measurement is the document that goes over the wire; asked in English, so the machine's
   culture does not decide its size. One file per route, so two pull requests changing two pages do not conflict on one
   record (the served runtime's budget moved to files per change for the same reason, #1922).

## What is left, measured

- **The markup's atomic classes.** On `/grid` every box still names `box-sizing:border-box` and `pointer-events:auto`
  (11,014 elements each). Dropping either where it changes nothing needs both twins to decide it at the same point of
  the walk (the C# realizer atomizes in a post-pass, the TypeScript twin as it creates elements and merges later), and
  `pointer-events` depends on the ancestors a component's subtree does not see. One class per distinct set of
  declarations would save 687,246 bytes on `/grid`, and changes the atomic engine both twins and 108 runtime specs
  read. Both belong to a change of their own.
- **The grid's wrappers.** The table lowers each cell to a `div` around its content, where Blazor writes a `td`.
- **The culture data** of a named culture (9,230 bytes in `en-PT`).
- **The hydration payload** of `/grid` (82,483 bytes) carries each row's computed `Total`, which the twin recomputes;
  leaving computed properties out of the wire needs the server to know which types the twin revives.
