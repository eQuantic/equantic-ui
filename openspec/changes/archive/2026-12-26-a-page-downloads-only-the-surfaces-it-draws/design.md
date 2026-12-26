# Design

## Prior art

- **Flutter** has no list of the kinds that need work after a build. A render object that needs layout or paint adds ITSELF to
  its `PipelineOwner` (`_nodesNeedingLayout`, `_nodesNeedingPaint` in `rendering/object.dart`), and the owner's `flushLayout` and
  `flushPaint` run what is there. The pipeline names no widget, so the tree shaker drops the render object of a widget no code
  constructs. `docs/FLUTTER-PARITY.md` has the row for the lowering, which already works this way here.
- **Blazor** does what this change removes. `GlobalExports.ts` imports `Virtualize` and `InputFile`, so `blazor.web.js` carries both
  for a page that uses neither.
- **.NET MAUI** registers a control's handler from the package that brings the control (`UseMauiMaps`), so an app without a map
  has no map handler. The person who writes the app calls it. Here the node's module does it, and the app writes nothing.

What is better here than Flutter's shape for this target: the surfaces are settled in ONE stated order, whatever order their
modules loaded in, because a table reads the scroller around it and a navigation can load a module at any time.

## Decisions

**A registry, and not a dynamic import.** The core could load a surface's module the first time a node declares one. The
module is already loaded by then, since the node's lowering imports it, so an import would only add a turn between the write
and the measure, and a table would be drawn once at the wrong size.

**The order is the registry's list.** `SURFACES` names each surface in the order a write settles them, and a module can only
register under a name in it, so `tsc` refuses a surface that would never be settled. The names cost the core about 60 bytes
and import nothing.

**The camera's half registers from its lowering.** `devices/camera.ts` is also the device capability, which the core registers for
every page until #2340. The attach step is asked for by the preview's own lowering, so it leaves the core with #2340 and not
before.

**What stays.** `scroll-viewports.ts`, `in-view.ts`, `scrolled-pinned.ts`, `sticky-offset.ts` and `anchor-inset.ts` are the halves of
nodes the core lowers (`ScrollView`, `InView`, `Pinned`, `Anchored`). They leave when their nodes do.

**In view after the surfaces.** The in-view observers were attached between the table and the canvas. They are attached after
all the surfaces now. An observer reports in a later task of the browser, so what it reports is the same.

## Risks

A surface whose module forgets to register would never settle, in silence. The spec asks each owner module, loaded alone,
whether its surface registered.
