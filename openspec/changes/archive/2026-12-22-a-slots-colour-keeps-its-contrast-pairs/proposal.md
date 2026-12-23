# Proposal

Closes #2703.

## Why

A colour a theme states in a component's slot steps up at more contrast as the server draws the page, and stops doing so
once the browser draws the component. The bridge writes a colour with two, four or six legs, and the browser had three
readers of that form: the theme's own colours read all three lengths, the spreadsheet's slot read two or four, and every
other slot read the first two whatever the length. The spec already asks a reader to state each pair it finds. Nothing held
the slots to it, because no shipped theme states such a colour in a slot, so no test met one.

## Prior art

Flutter sends no theme anywhere: a widget resolves `WidgetStateColor` and the high-contrast `ThemeData` in the process
that draws it. Blazor's interactive render modes keep the component's state on one side as well, and .NET MAUI has no
second renderer. The question is this SDK's own, since the server draws the page before the browser does, and its answer is
the one the wire already has: one form, one writer, and one reader.

## What Changes

- `wireToken` (`theme-slots.ts`) is the one reader of a colour on the wire. The theme's own colours, every slot's and the
  spreadsheet's come through it, and the other two readers are gone.
- The bridge writes a fixture with a colour of each shape, what .NET answers for it at each level, and every member of
  every slot that holds a colour, by reflection. The browser's test puts each shape in each member and reads it back.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `design-system`: the requirement that a token crosses with the fewest legs names every place a theme states a colour in.

## Impact

- No public surface changes, and no page of the samples moves: their themes state no such colour in a slot.
- An app whose theme does states it once, and it now steps up at more contrast after hydration as it did before it.
