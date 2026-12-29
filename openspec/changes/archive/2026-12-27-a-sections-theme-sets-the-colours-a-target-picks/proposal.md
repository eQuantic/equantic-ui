## Why

Closes #2310 (a section's own theme does not set the colour of a text that names none) and #2311 (nor its focus ring,
its scrollbars, its selection and its placeholder), both sub-issues of #2069 under epic #157 ("One vocabulary, one door per
node"). The design was agreed with the design systems' epic, #1035, whose themes are what a section is drawn in.

A component inside `new Theme(value, child)` reads the section's theme from `context.Theme`, so every colour it names is
right. What a TARGET picks by itself is not: the ink of a text or an icon that names none, a field's text and its caret,
the caret of the code editor and of the spreadsheet, the ink of a drawing, the focus ring, the selection, the placeholder
and a table's scrollbars all come from the app's theme, on the web and on Photon. A dark section of a light page draws
its headings in the page's dark ink, on its own dark surface.

## What Changes

A developer writes nothing new. `new Theme(brand, child)` sets, for everything inside it, the colours nobody named, as it
already sets the faces (#2300) and the spacing (#2448):

- **The ink.** A text, an icon or a drawing that names no colour takes the section's `TextPrimary`. A foreground said
  above it still wins, wherever it was said, inside the section or outside: a section inside a filled button does not turn
  the button's label dark. Photon already reads in that order.
- **What a target draws around a control:** the focus ring (`FocusRing` and the `Surface` gap), a field's text, caret,
  selection band and placeholder, the carets of `CodeSurface` and `SheetSurface`, `Selection` and `OnSelection`, and a
  table's scrollbars. On the web a section whose theme states `ScrollbarThumb` or `ScrollbarTrack` also colours the
  browser's own scrollbars inside it.
- **Contrast.** Each follows the section's own Standard and More pairs on the web, and all three levels on Photon.

Nothing changes where a section's colours are the ones in effect: such a page writes the markup it wrote.

**Not in this change.** The type roles are #2585's and the elevation shadows #2482's. **The radii by token** of #2311 need
no scope: `--eq-radius-*` is declared on `:root` and read by nothing in the SDK, the samples or the wiki, and a component
writes `context.Theme.Shape(…)` as a length, so a section's radii are already its own.

## Capabilities

### New Capabilities

- `section-colours`: the colours a target picks for itself inside a `Theme`, on the web's two producers and on Photon.

## Impact

- **The web realizer**: `ThemeColors`, one list of a theme's colours that `ThemeStylesheet`, `ThemeVarMap` and a section's
  scope read, the scope on the section's element (`WebLoweringVisitor`), and the atomizer, which reads a literal through
  the section's colours below it.
- **The runtime**: the same in its twin (`theme-colors.ts`, `style-atomizer.ts`, `lowering/tree.ts`), and the copy a
  carried item or a closing layer leaves behind (`section-values.ts`), which keeps the section's colours.
- **Photon**: `EmitState` carries the section's theme, and every painter that picks a colour reads it.
- **eqc, the SDKs, the templates, the email**: untouched. The email realizer already draws a section in its own theme.
- **Public surface**: none moves. **Developer surface**: none moves. **Breaks**: none in what an app compiles. A section
  that relied on the page's ink inside a theme with another `TextPrimary` draws in its own now, which is the fix.
- **docs/PRINCIPLES.md**: 1 (the developer writes C# alone), 4 (one rule, realized per target), 6 (Flutter's answer read
  first), 9 (one list of colours instead of three) and 10 (the list is enumerated, never copied). None is bent.
