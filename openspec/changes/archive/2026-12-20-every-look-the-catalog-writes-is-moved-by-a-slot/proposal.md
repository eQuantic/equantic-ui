# Proposal

Closes #2567, a sub-issue of feature #2452 (every component takes its look from the theme) in epic #1035. It is slice 1 of that feature's plan (`docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), and the instrument every later slice of it is proved against.

## Why

#938 gave every family of the catalog a theme slot, and #1545 gave every component a `style` of its own. A component still writes looks no slot reaches, and nothing says so. Measured on 2026-12-20 (design.md, "The start, measured"):

- A `DataTable`'s header is set in `TypeRole.Caption`, written twice in the component, while its slot states the header's fill and colours (#813).
- A `TextInput`'s label is `theme.TextSecondary`, its focused border `theme.Colors(Variant.Primary).Base` and its placeholder `TypeRole.BodyL`, each written in the component, while its slot states the field's fill (#815).
- What a `Button` draws for each `Variant` is a `switch` in its `Build`, so no theme can draw a kind another way.
- By a count of the sources, 117 `TypeRole.X` are written in the components and 7 of them behind a slot's role; 274 reads of a foundation colour, 102 of them as a slot member's fallback.

Each was found by reading one component. `ThemeSlotsTests` holds that every member of a slot crosses to the browser and is laid over by `Merge`. `CatalogCustomizationTests` holds that every component takes a `style`. Nothing holds that a slot REACHES what its component draws, in either direction: a look written beside the slot passes, and so does a slot member no component reads.

The feature's done-when is "no component keeps a look the theme cannot reach". This change is the test that can say it, and its first baselines are the feature's measured start.

## What Changes

- **A census of the catalog's looks**, `CatalogLookTests`, in the test project that already derives the catalog (`ComponentCatalog`) and its variant matrix. No product code changes.
  - It draws every component of the catalog, in every cell of the variant matrix (variant, size, density) and in the forms that give a component something to show (a collection of one, a word where it may go without, a builder, each switch thrown, each state it holds turned on), twice: under a probe theme, and under the same theme with every member of every slot record set to another value. The foundation (the colour roles, the type scale, the shape scale, the elevations) is the same under both.
  - It walks the two built trees side by side, before any realizer, and reads every look each node carries: the style members `StyleSurface` enumerates (#2527), and the distances and fixed sizes of the nodes that hold children.
  - A look that is the same under both themes is one no slot moves. It is an entry of its family's baseline, named by the component that wrote it, the member that carries it and its value (`DataTable  Text.Role  Caption`). A component whose built trees hold no look at all is an entry too (`ConstrainedBox  draws no look`).
  - A node the developer handed the component (its child, its leading icon) is the developer's, and is not read.
- **The other direction, in the same suite**: every member of every slot record is moved alone, and a member that changes no component of the family it styles is an entry too (`SlotRecord.Member  moves nothing`).
- **A baseline per family that only shrinks**, under `Coverage/catalog-look/`, one file per family of `CatalogCustomizationTests` (the families are read from its `# owns:` lines, so a component has one owner). An entry is written by hand with the issue of the slice that moves it, or `kept:` and why the look is the component's own. `EQ_UPDATE_CATALOG_LOOK=1` drops the entries that no longer occur and never writes one.
- **`docs/PRINCIPLES.md` gains the rule** the suite holds, beside principle 15: a component writes no look, and reads each from its slot.

## Capabilities

### New Capabilities

- `catalog-look`: the census of the looks the catalog writes, what counts as a look and as moved, the baseline per family, and the check that every slot member moves a component.

### Modified Capabilities

None. `theme-slots` and `catalog-customization` are read by this change and not modified: no component's behaviour moves.

## Impact

- **Reaches**: tests only. `tests/eQuantic.UI.Native.Engine.Tests` (the suite and its baselines), `tests/Shared` (it reads `StyleSurface` and `StyleSample` as they are), `docs/PRINCIPLES.md`, the ledger. Not eqc, the runtime, a realizer, a shell, an SDK or a template.
- **The public surface and the developer surface do not move.**
- **No break.**
- **Principles**: 9 (an instrument that fails, enumerated by reflection against a baseline that only shrinks), 10 (discover, never hardcode: the catalog, the families, the slot records, the looks and the switches are all derived), 15 (what a ready-made component owes the developer, which this extends from "takes a style" to "is drawn by it"). None is bent.
