# Any design system in C#

The frame of epic [#1035](https://github.com/eQuantic/equantic-ui/issues/1035): what every feature
of it shares, the order the features land in, and the plan of each. A feature's plan is written
before its first line of code, by reading the tree, the consumers and the authors' own documentation,
and each plan here builds on the ones before it.

## What the epic delivers

An app's appearance is C#. It chooses a design language in one line: Google's Material 3, Apple's
Human Interface Guidelines, Microsoft's Fluent 2, Carbon, Ant Design, Primer, Polaris, the Atlassian
Design System, Lightning, Photon's own, or a brand's built on any of them. Each is written once
against one vocabulary and drawn on the web and on Photon, and no app writes CSS for it.

## What every feature shares

1. **A design language is faithful to its author.** Its values, roles, states, motion and the
   anatomy and behaviour of its components are the author's own, taken from the author's
   specification, published tokens or reference implementation, at a version the package pins. It is
   measured against the author's reference: the same screen in Compose's Material 3, in SwiftUI, in
   Fluent UI's own components. Only a brand's system is the app's to define.
2. **Every claim about a design system, a framework or a platform is read online, and cited.** The
   page's address and the day it was read go into the plan. What a tool could not read is said, and
   the claim that rests on it is marked. Memory is a lead and never a source: these systems change
   between versions (Material Web's token file at version 0.192 gives the focus state layer 0.12, and
   a later token file, seen only through a search result, gives it 0.10).
3. **A gap in the SDK is closed by changing the SDK, its structure included.** Where the vocabulary,
   the theme, the Element tree, a realizer or the renderer keeps a language from its author's values,
   the plan changes it, as a slice ordered before what depends on it. A design is never narrowed to
   fit the SDK as it is. A fallback is declared only for what a target's platform cannot do, with
   the evidence, and only after asking whether Photon can draw what the platform lacks.
4. **The vocabulary says intent and speaks no target's language.** A size that follows the window, a
   surface at a level, a state, a role. Of every new name: would this word exist if the web did not?
5. **The theme carries every value, and a value is resolved where the theme of its subtree is
   known.** A component reads it from `context.Theme` when it builds, or it is a typed token the
   target resolves, when it is written where no theme is in hand or depends on what only the target
   knows (the mode, the contrast, the window's width, the person's text size). A `ColorToken` carries
   its legs, a `Space` its step of the theme's scale, a type role how it grows. A component never
   asks which mode it is in.
6. **Every addition reaches every realizer, held structurally.** A member one target cannot draw
   fails the build, the way `IVisualNodeVisitor` holds every realizer to every node. A new member of
   the theme crosses to the browser or the bridge's tests fail.
7. **A language ships as a package that references the vocabulary only**, as `eQuantic.UI.Material`
   does, and no realizer knows a language.
8. **The person's settings reach every language**: the mode, the contrast, less motion, less
   transparency and the text size, read by every shell and followed while the app runs.

## The order of the features, and why

| Order | Feature | What it settles | Why here |
|---|---|---|---|
| 1 | [#2450](https://github.com/eQuantic/equantic-ui/issues/2450) Every value a design system varies is a theme value | The theme's model: typed values of a language's or an app's own, the motion roles, distances that follow the window, the person's settings, type that grows per role, contrast levels, surfaces by level, states | Every language is written against this model. A value with no place on the theme, or a setting no shell reads, would be met again by each of the ten packages. |
| 2 | [#2451](https://github.com/eQuantic/equantic-ui/issues/2451) The style primitives a design system needs | What a realizer draws: text decoration, balanced lines, a state that recolours what a box holds, layered shadows, a closed set of materials, a system's own shapes and shaders | A theme can only state what a realizer can draw. Two of this feature's gaps are found by #2450's plan (an elevation of more than one shadow, less transparency) and land here. It can run beside #2450: its slices touch the realizers where #2450's touch the theme. |
| 3 | [#2452](https://github.com/eQuantic/equantic-ui/issues/2452) Every component takes its look from the theme | No component keeps a look the theme cannot reach | It needs the values (#2450) to read and the primitives (#2451) to draw with. Each language's component recipes are slots filled from the author's specification. |
| 4 | [#2453](https://github.com/eQuantic/equantic-ui/issues/2453) A design system is built, checked and shown as code | Tokens in from the design tool, a theme checked when it builds, the Studio showing every component | Its checks and its import read the model #2450 settles: a contrast check walks a theme's typed values, an import writes them. The document and its faces (#1038) are mostly delivered and do not wait. |
| 5 | [#2454](https://github.com/eQuantic/equantic-ui/issues/2454) Design languages ship as packages | Material 3 complete, the platform's own, and the eight others | Written last, against all four. Material 3 (#1045) is the measure throughout: each earlier slice is proved by moving `eQuantic.UI.Material` nearer Google's reference, so the first complete language is ready when its feature starts. |

## What the epic builds on, and does not own

**Spacing is a token the theme resolves ([#2448](https://github.com/eQuantic/equantic-ui/issues/2448)).**
It is a child of #1040 and so of #2450, and it is the 1.0 lane's, in the 1.0 milestone by the owner's
decision: it changes the signature of every member that takes a spacing, which after the tag only a
major could carry. `Space` becomes a step of the theme's scale or a literal, and each target
resolves a step against the scale of the nearest `Theme`. Every plan here is written on that type
and designs nothing of it. Where a feature of this epic needs room in it, the plan names the exact
point for that lane while the type can still move: #2450's did, for a distance that follows the
window, and #2467 carries the four points.

## The plans

| Feature | Plan | State |
|---|---|---|
| #2450 | [2450-the-theme-holds-every-value-a-design-system-varies.md](2450-the-theme-holds-every-value-a-design-system-varies.md) | planned on 2026-12-16; eleven slices. Delivered: slice 1 (#2464, a theme carries typed records, and a design language's package reaches the browser), slice 2 (#499, the person's settings reach every frame) and slice 3 (#1382, the macOS window follows the system while it runs). Its spacing gap is closed by #2448 |
| #2451 | [2451-the-style-primitives-a-design-system-needs.md](2451-the-style-primitives-a-design-system-needs.md) | planned on 2026-12-19; eighteen slices. Slice 1 (#2527) delivered: the suite that holds every realizer to every style member, whose first baselines held the web drawing 383 of 402 staged paths, Photon 356 and an email 101, each gap a fence citing its issue. #498 was already delivered by #614, so #2450's G12 is closed. Slice 2 (#2482) delivered: a shadow is stated as its author states it, with both offsets and inside or outside the box, a box holds one list, an elevation level is a list (Photon's one a level, Material's two), and both targets paint it in one order with one falloff. Slice 7 (#712) delivered: a border is one value that states its four sides, each with its width, colour and line, where it sits and whether it takes room, and a state's border moves nothing. Slice 10 (#682) delivered: an image takes the width it is given, at the aspect it declares or its file has, and the build writes a web root's pictures as `Images` |
| #2452 | [2452-every-component-takes-its-look-from-the-theme.md](2452-every-component-takes-its-look-from-the-theme.md) | planned on 2026-12-20; fifteen slices. Slice 1 (#2567) delivered: the census that draws the catalog under two themes differing only in their slot values, whose baselines hold 751 entries (567 looks no slot moves, 178 slot members that move nothing, 6 components that draw no look), the most in buttons, selection and progress (185), inputs and pickers (143) and dialogs, menus and notices (135), each citing the slice that removes it. #815's surface was already delivered by #1242, and #1383 is no longer blocked. Slice 2 (#2568) delivered: a part states its whole look in one value (`PartStyle`), a colour of it names a role of the theme (`ThemeColor`), and a button's kinds are recipes of its slot, Photon's ten and Material's five. Slice 4 (#2570) delivered: a size states its whole look, there is a fifth size, the size a control takes when none is stated is the theme's, and Material's buttons come in Material's five. Slice 6 (#2572) is delivered in three parts, the first by #2997: an icon button and a chip take their look per kind from their slot; the second by #2998: a checkbox, a radio, a switch and a slider take every part's look from their slot, by condition; the third by #2999: a progress bar, a pull to refresh and a skeleton take their parts, their anatomy and their motions from the progress slot, and a bar has five sizes. |
| #2453 | not written | |
| #2454 | not written | |
