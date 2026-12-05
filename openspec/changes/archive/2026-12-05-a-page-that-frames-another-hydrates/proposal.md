## Why

Closes #2097, under #898. A real site's back office shows the public site in a `WebFrame`, a phone's width and as
tall as the window less a bar, so that a tap on a text opens its editor, and its page test failed at 390, 768 and
1280 px: the screen could not open on that view. Two causes, measured on main with a page of `tests/HydrationSite`:

- The hydration harness draws the page in happy-dom with `disableIframePageLoading`, and happy-dom writes its refusal
  into the page's own console when the frame connects (`NotSupportedError: Failed to load iframe page "…"`), which
  the harness reports as the page's error. Every page that frames another failed, whatever its hydration did.
- The server's lowering of a `WebFrame` writes a fixed or filling size only, while the browser's twin also writes
  `flex-shrink: 0` for a fixed size and `calc(100vh - …)` for a size of the window less an inset. In a browser too,
  such a frame is drawn without its size until the page hydrates.

## What Changes

- **The harness gives a frame a window and fetches nothing.** happy-dom is allowed to load a frame's page, and since
  a child frame may not navigate (`disableChildFrameNavigation`, already set), it sets the frame's window at the
  frame's address and fetches nothing. The frame has a window, as a browser's has, with an empty document; what the
  page posts to it reaches a document that hears nothing; a cross-origin frame's location is blocked as a browser's.
- **The server writes a frame's size as the browser does.** `LowerWebFrame` takes the visitor's own `Size` and
  `Rigid`, as every box does, in place of a local helper that knew two kinds.
- **A test of each.** `HydrationAssertTests` hydrates a page with two talking frames (one of its own site, counted,
  one of another site at a phone's width and the window's height less a bar) and one whose address the server and the
  browser draw otherwise. `WebFrameRealizerTests` pins the size.

## Capabilities

### Modified Capabilities

- `component-testing`: a served page that draws a frame is hydrated, the frame left empty.
- `embedded-documents`: the server and the browser write a frame's size alike.

## Impact

- `src/eQuantic.UI.Testing/Hydration/harness.ts` and `src/eQuantic.UI.Web/WebLoweringVisitor.Graphics.cs`.
- The markup the server writes for a fixed `WebFrame` gains `flex-shrink: 0`, and one sized to the window less an
  inset gains its height: the markup the browser already wrote after hydration. No app code changes.
