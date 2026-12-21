# Proposal

Closes #2432, #2433, #2434 and #2435, Bugs under #2069, found by the axe pass #2319 added over the dashboard sample.

## Why

The pass holds each route of the dashboard to exactly the rules it still fails, and four of them were the SDK's own
controls, the same on every app that draws them:

- `button-name` (critical), on `/`, the dashboard's table that selects: its selection column's checkboxes, six of
  them, draw no words beside them and carried no name. A reader heard "checkbox, not checked" for each row and for the
  header's.
- `scrollable-region-focusable` (serious), on `/desk`, `/i18n` and `/rows`: a scroll view whose content holds nothing
  that takes the keyboard scrolled only under a pointer.
- `aria-hidden-focus` (serious), on `/diff`: a code surface hides what it draws from a reader, who hears its text as the
  field's value, and the folds a diff draws in it ("23 unchanged lines") were Tab stops inside it.
- `color-contrast` (serious), on `/diff`: a word a diff marks as changed kept its syntax colour on the word's wash, and a
  type name read at 3.63:1 there. The syntax colours are chosen for the code's own surface, and no wash lifted every one
  of them to 4.5:1.

## What Changes

- A `Checkbox` takes a `Label`, its accessible name when no words are drawn beside it, as a `Switch` does. A
  `DataTable` names its selection column's checkboxes in the culture's words: "Select all rows" for the header's, and
  "Select row 2" for a row's, by its place among the rows.
- A scroll view whose content holds nothing that takes the keyboard is a Tab stop itself, on both web producers and on
  Photon. On the web it carries `tabindex="0"` and the browser scrolls it by its keys. On Photon it registers a focus
  stop, and the host scrolls it a line with the arrows along its axis, a page with Page Up, Page Down and the space
  bar, and to its ends with Home and End. One that holds a control takes no stop. The stop is decided from the tree,
  before layout, as the web must decide it, so a view whose content fits is a stop too, alike on both targets.
- What a code surface draws takes no Tab stop, on both web producers (every control in it carries `tabindex="-1"`) and
  on Photon (its stops are suppressed, as under a pressable). A fold still opens under a pointer, and the keyboard reaches
  what it hides through the field, whose caret opens a fold it moves into.
- A changed word is drawn in the theme's primary text, and its wash weakens from 0.3 to 0.2 (`CodeDiff.WordAlpha`), the
  first round value under which that text reads at 4.5:1 in every theme: at 0.3 Material's dark green lifted it to
  4.01:1, at 0.25 to 4.38:1, and at 0.2 the least is 4.85:1. A decoration takes an `Ink` (`CodeDecoration.Ink`), the
  colour of the text it covers, which `CodeBlock` splits its runs by on both targets.

For a developer: nothing to write. `Checkbox(value, onChanged) { Label = "Accept the terms" }` names a checkbox that
draws no words.

## Parts reached

`eQuantic.UI.Code` (`CodeDecoration.Ink`), `eQuantic.UI.Components` (`Checkbox`, `DataTable`, `SdkStrings` and its
resources, `CodeBlock`, `CodeDiff`), `eQuantic.UI.Web` (`Focusables`, the
scroll view and the code surface lowerings), the runtime's twins (`focusables.ts`, `containers.ts`, `code-surface.ts`),
and `eQuantic.UI.Native.Components` (`FocusStop.Scroller`, the scroll view's emission, the host's `ScrollByKey`).
