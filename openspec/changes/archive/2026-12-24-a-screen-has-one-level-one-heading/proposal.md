# Proposal

Closes #2675, a Bug.

## Why

`ListDetail` draws an `AppBar` over each pane that has a title, and an `AppBar`'s title is the screen's level-1 heading.
A wide window shows both panes, so the screen has two level-1 headings: "Inbox" and "Message detail" on one page, two
`h1` on the web and two level-1 stops on Photon. A reader who jumps by heading hears two names for one screen, a crawler
reads two titles, and the handoff's rule (B3, "exactly one level-1 per screen") is broken by the SDK's own component. An
app could not repair it: the bars are built inside the component, and `AppBar` had no level to give.

## What Changes

- **On a wide window the list's title is the level-1 heading and the detail's is one level under it.** What is open
  belongs to the list beside it. Where the list has no title, the detail's keeps the first level. A phone shows one pane,
  whose title is the level-1 heading, as today.
- **`AppBar`, `SliverAppBar` and `ListDetail` take `headingLevel`**, 1 to 6 and 1 by default, the last parameter of each
  constructor, which `AppBar`'s and `ListDetail`'s factories mirror before `key`. An app that puts two bars side by side
  writes `AppBar("Message", headingLevel: 2)` over the second, and one that shows a `ListDetail` under a bar of its own
  writes `ListDetail(…, headingLevel: 2)`. Another number is refused where it is written.
- Nothing is drawn differently: a heading's level is semantics alone.

## Impact

- `src/eQuantic.UI.Components`: `AppBar`, `SliverAppBar`, `ListDetail`, the `NavigationToolbar` the two bars share, and
  the two factories; the runtime carries their twins. No realizer changes: both read `MergeSemantics.HeadingLevel`.
- The public surface: the three constructors and the two factories widen by an optional parameter, and each type gains a
  read-only `HeadingLevel`. A call compiles unchanged. No developer surface outside C# moves.
- What an app meets: a test or a stylesheet that looked for the detail's title as an `h1` beside a titled list finds an
  `h2`. The wiki's Upgrading page says so.
- `openspec/specs/catalog-customization` and `openspec/specs/scrolling`
- Principles followed: the vocabulary speaks no target's language (the level is the outline's, and the web's `h2` is the
  realizer's), and the component that made the defect repairs it, so no app has to learn the rule to have it.
