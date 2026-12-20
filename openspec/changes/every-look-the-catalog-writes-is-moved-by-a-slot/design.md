# Design

## Prior art

Read on 2026-12-20, each on its own page (the feature's plan, section 9, has the addresses).

**Flutter.** A component's look is a `…ThemeData` on `ThemeData`, every member nullable: `DataTableThemeData.headingTextStyle`, `InputDecorationThemeData.fillColor` and `.labelStyle`, and `ButtonStyle`, of which "all of the ButtonStyle properties are null by default" and "the default values are defined by the individual button widgets". A member that varies with the pointer and the keyboard is a `WidgetStateProperty` (`docs/FLUTTER-PARITY.md`, the `WidgetStateProperty` row: here it is a `StyleDiff` per state). That is the model the slots already follow (`docs/ELEMENT-TREE-PLAN.md` 3.10 cites it per record). What Flutter's pages do not describe is a check: nothing in them fails when a widget paints a colour its theme data cannot reach, and a widget's defaults live in the widget. It costs the people who use it exactly what #813 and #815 report here: a look is themeable when someone remembered to add its member, and the way to find out is to try. Flutter also needs none of this for a second design language, because it has a second widget library (`docs/FLUTTER-PARITY.md`, the `ThemeData` vs `CupertinoThemeData` row).

**Jetpack Compose.** Material's components read token objects generated from Material's specification, one file per component ("GENERATED CODE - DO NOT MODIFY BY HAND", version 41.1.19), so a Material component writes no value of its own. The files are internal: a design system that is not Material wraps each component, "directly setting the values you want to alter", or implements it "from scratch". The generation holds Material's values to Material's specification. It holds nothing for anyone else's.

**.NET MAUI.** A style is setters, and a state is a named visual state of setters, so a control's look is reachable where a bindable property exists for it ("Any property referenced by a Setter object must be backed by a bindable property"). The page read describes no check that one exists for each look a control draws. **Blazor** styles with CSS and has no model of its own to read here.

**What this design does differently.** None of the three has an instrument that asks the question from the component's side. The tree has one already for the level below: `StyleCoverageSuite` (#2527) sets each style member to a second value and fails when a realizer draws the same. This is the same differential one level up: set every SLOT member to a second value, and whatever a component builds the same is a look the slot does not reach. It measures the built tree, so it cannot be fooled by how the source is written, and it asks the reverse too, which a reading of the source cannot: a slot member that moves nothing.

## The start, measured

On the tree at `cc8d74b9e`, and on `main` at `b760e2941` for what merged since.

- **The catalog is derived already.** `tests/eQuantic.UI.Native.Engine.Tests/ComponentCatalog.cs` reads every public, concrete component of every assembly beside the test that references the vocabulary, and holds how the few that plausible arguments cannot build are built (`Overrides`). `VariantMatrixTests` derives each control's axes from it (a `Variant` or a `SizeVariant` its widest constructor takes or a property sets) and draws every cell at both densities; `Coverage/variant-matrix.baseline.txt` (121 lines) lists the cells that cannot exist.
- **The families are written down already.** `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/` has one file per family, each with an `# owns:` line naming its components, and `CatalogCustomizationTests` fails on a component no family owns.
- **The slot records are derived already.** `ThemeBridge.SlotProperties()` answers every slot member of `IAppTheme`, and `ThemeSlotsTests` populates each record by reflection (`Populated`) and holds that every member crosses and is laid over by `Merge`. Twenty records, 368 members.
- **What a look is has a definition already.** `tests/Shared/StyleSurface.cs` (#2527, on `main`) enumerates every settable member of `BoxStyle` and of every vocabulary value it reaches, and the style members of every node with no child. `StyleSample` holds, for each type a member is set to whole, values that differ from a given one, tried in turn.
- **A component's own style leads its slot.** Every component resolves `XTheme.Merge(theme.X, Style)`, so what the theme's slot moves an instance's `style` moves too, and the census needs one of the two.
- **`PhotonTheme` states the slots with today's constants**, and each component carries the same value as its fallback (128 `slot?.X ?? <number>` and 103 `slot?.X ?? theme.Y` in `src/eQuantic.UI.Components`). So a second value must differ from the one `PhotonTheme` states, or a slot that IS read would look unread.

## Decisions

### 1. The census is a differential over the built tree

For each component, each cell and each switch, the suite builds the component twice and compares the two trees node by node. It reads the tree a host holds after a frame, every component built and no realizer run, so one run holds the web, Photon and an email alike: the three realize the same tree.

A look is MOVED when its value differs between the two builds, or when its node exists in one build alone (a border that a width of zero removes has been reached). A look is UNMOVED when every build draws it the same.

Rejected: reading the source (a Roslyn pass that counts `TypeRole.X` and `theme.Y` outside a `slot?.… ??`). It is what section "Why" of the proposal counts with, and it is an estimate: it cannot follow a value through a helper (`ControlMetrics.Height`), it reads a derived value (`height / 2`) as a literal, and it cannot ask the reverse question at all. `docs/PRINCIPLES.md` 9 prefers the instrument that measures the thing.

### 2. The two themes differ in slot values alone

- **The probe theme** forwards to `PhotonTheme` and replaces its foundation with values that name themselves: every colour role and every colour of every variant a distinct colour, so a colour found in a tree is named by the role it was read from (`TextMuted`, `Colors(Primary).Base`, with its opacity when one was laid over it), or as a literal when it is none of them. Its slots are `PhotonTheme`'s, so every component takes the path it takes in an app.
- **The moved themes** are the probe theme with every leaf member of every slot record set to another value, a ladder's every rung and a nested slot's every member included: `StyleSample`'s candidates for the types it holds, the next value of an enum, the other value of a `bool`. A value must differ from the one the probe theme states. There is one moved theme per candidate (the suite asks until one moves the look, as `StyleCoverageSuite` does), so a candidate that a component clamps away cannot report a look as unmoved.
- A slot member whose type has no second value fails naming the record and the member. That is the question to answer when a slot gains a kind of member, and it is asked here once.

The foundation is the same under every theme. That is the point: a look read from `theme.TextMuted` directly is reachable only by changing every muted text in the app, which is #815's complaint, so it must count as unmoved.

### 3. What is read, and what is not

Read, for every node the component built:

- every member `StyleSurface` enumerates for that node or its `BoxStyle`: colours, the type role and the type style, the corner radii, the border, the elevation and the shadows, the opacity, the transition, an icon's size, and the same inside each state's diff;
- the distances and fixed sizes of a node that holds children, which that surface leaves out because a realizer cannot fail to draw them: a flex's gap, a box's padding, a width or a height that is a number, a minimum and a maximum.

Not read, because it is anatomy or behaviour, which `docs/ELEMENT-TREE-PLAN.md` 3.10 leaves to the component: a size that is `Fill` or `Hug`, an alignment, a line limit, a clip, a cursor, a role, a label, a handler.

Not read, because it is the developer's: a node handed to the component. Before the build, the suite collects every node reachable from the instance's constructor arguments and properties, by reference, and the walk skips each and what it holds. A `Text` the developer built keeps the role they gave it under both themes, and it is not the component's look.

A member at its type's default under every theme says nothing and is not an entry.

### 4. An entry names who wrote the look

`<Component>  <Node>.<Member path>  <value>`, two spaces apart: `DataTable  Text.Role  Caption`, `TextInput  Box.Foreground  TextSecondary`, `Button  Box.BorderWidth  1`.

- The component is the innermost component of the catalog whose build made the node: a dialog's button is the button's entry, listed once, however many components draw one.
- The value is written as the probe theme names it: a role's name for a colour, the role for a type, the number for a distance.
- An entry is the set of cells it occurs in collapsed to one line. A count would move with every cell added to the matrix.

### 5. The other direction: a slot member that moves nothing

For every leaf member of every slot record, a theme that moves that member alone is drawn against the probe theme, over the components the record styles: those whose `style` parameter is that record's type, which `CatalogCustomizationTests` already reads, and every sized control for `Controls`. A member that changes no tree in any cell is an entry of the family's file: `<Record>.<Member>  moves nothing`. It is either dead, or read only in a condition no cell draws, and both are worth a line.

### 6. Baselines per family, written by hand, that only shrink

`Coverage/catalog-look/<family>.baseline.txt`, one per family, the families read from the `# owns:` lines of `catalog-customization/`, so ownership is stated once. Each entry carries its reason: the issue of the slice that moves it (`#N`), or `kept:` and why the look is the component's own. The rules are `CatalogCustomizationTests`' own, and the suite reuses its reader where it can: an undecided reason fails, a stale entry fails until the file is regenerated, the regenerator (`EQ_UPDATE_CATALOG_LOOK=1`) removes and never writes.

The first baselines are written once, from a run that prints what it finds, each entry given the issue of its family's slice of the feature's plan. Deciding `kept:` is that slice's work, not this one's: this change measures.

### 7. The suite proves itself on components of its own

A probe assembly holds four components and one slot record, as `CatalogCustomizationTests` has its `Probe`: one that writes `TypeRole.Caption` beside its slot, one that reads its slot for the same text, one that is handed a `Text` with a role of its own, and one whose slot has a member it never reads. The suite must list exactly the first and the fourth's member, and nothing for the other two.

## Risks

- **Time.** The matrix is drawn once today, and this draws it once per moved theme, then once per slot member over that member's components. No realizer runs, and no pin is written. Task 1.2 measures it before the design is built on; if the reverse direction is slow, it draws one density.
- **A look moved for another reason.** Only slot values differ between the themes, so a difference has no other cause.
- **A slot that is read and looks unread.** Guarded by decision 2 (a value differs from `PhotonTheme`'s, and several candidates are tried), and proved by decision 7's second component.
- **The first baselines are long.** The source count suggests hundreds of entries. They are the measured start the feature's plan asks for, and each family's slice shrinks its own file.

## Not in this change

Any change to a component, a slot record or a theme. `PartStyle` and what follows are slices 2 to 15 of the plan.
