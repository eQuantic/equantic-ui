# The looks the catalog writes that no slot of the theme moves, and the slot members that move nothing

`CatalogLookTests` (#2567, slice 1 of #2452) draws every control of the catalog, in every cell of its variant matrix and in
the forms `ControlForm` says, twice: under a probe theme, and under the same theme with every member of every slot record
set to another value. The two themes differ in slot values alone: the foundation (the colours, the type scale, the shape
scale, the elevations) is the same under both. It walks the two built trees side by side, before any realizer, and fails on
what it names unless this folder lists it. The rule it holds is `docs/PRINCIPLES.md` 15: a component writes no look, and
reads each from its slot.

The lists may ONLY SHRINK. Each family has a file of its own, the families being those of `catalog-customization/` (the
`# owns:` line of the file of the same name says which components a family holds), so the family slices of #2452 never edit
one file.

An entry is one of three, two spaces apart from its reason:

- `<Component>  <Node>.<Member>  <value>`: a look the component writes that no slot moved. The component is the innermost
  one of the catalog whose build made the node, so a dialog's button is the button's. The node is the vocabulary's own
  (`Text`, `Box`, `Row`, `Icon`), the member a path under it (`Box.Hover.Background`, `Box.Content.Type.Weight`), and the
  value is told as the probe theme names it: a colour by the role it was read from (`TextSecondary`,
  `Colors(Primary).Base`, with `@0.38` for an opacity laid over it), a type by its role, a distance by its number. A look
  at its type's default says nothing and is not an entry; a node the developer handed the component, and what it holds, is
  the developer's and is not read.
- `<Component>  draws no look`: a component whose built trees hold no look at all, in any form and cell.
- `<Record>.<Member>  moves nothing`: a slot member (`ButtonTheme.OutlineWidth`, a ladder's rung as
  `ControlsTheme.Icon.Small`) that changes no tree of a component its record styles, in any form and cell, at any second
  value. It is dead, or read only in a condition no cell draws, and both are worth a line: the reason says which (`no component reads it`, or `read by Avatar.cs, in no cell the census draws`, found by a search of the sources when the line was written). A member every second value of which a component refuses is no verdict, and is no line: it blinds the census instead.
  A table below the slot none of whose members moves anything is ONE line, named by its path
  (`IconButtonTheme.Controls.CompactContainer`), the highest such table: the census still measures member by member, and as soon as one
  of them moves the line is stale and the others are asked for one by one.

What is read, and what is not: every style member the vocabulary's style surface enumerates for a node or its box (colours,
the type role and style, corners, borders, elevation, opacity, motion, icon size), the same inside each state's diff, and the
distances and fixed sizes of a node that holds children. A size that fills or hugs, an alignment, a line limit, a clip, a
cursor, a flex factor, a grid cell, a positioned node's offsets, a role, a label and a handler are anatomy and behaviour,
which the component owns (`Anatomy`, each with its reason). A zero or a `false` on a member that can be unset (an opacity)
was written and is read; one on a member that cannot (a border width) says nothing. What changes when only the data does
(a bar's height) is layout and no look.

A file may also say `# slots: <Record> …`, the slot records no component's `style` names (the control ladder, the
spreadsheet's slot, the sortable's) that the family owns.

The reason names the slice of the feature's plan that moves it (`#N`: the issue, as in
`docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, section 6), or starts with `kept:` and says why
the look is the component's own. The first baselines were written once, from a run that printed what it found, each entry
given the issue of its family's slice (a component of a family that another slice owns, the button's and the
segmented control's among them, carries that slice's); deciding `kept:` is that slice's work.

An entry is written BY HAND. Regenerate with `EQ_UPDATE_CATALOG_LOOK=1` after a REMOVAL: it drops the entries the census no
longer finds, keeps every other line where it was, and never adds one.
