# Design

## Prior art

**Flutter.** `AppBar` and `SliverAppBar` wrap the title in `Semantics(header: true)`, with no level, and
`excludeHeaderSemantics` takes the heading away. `Semantics` has a `headingLevel` an app can write around a text of its
own, and the engine's web renderer writes `h1` to `h6` from it. The bar's own heading never reaches it, so two bars side
by side are two headings of no declared rank and an app that wants an outline excludes the bar's semantics and writes its
own. The bar's title is a heading there as it is here. What this design adds is the rank, on the bar itself.

**.NET MAUI.** `SemanticProperties.HeadingLevel` is an attached property, `None` or `Level1` to `Level9`, that the app
sets on each element. A page's own title bar takes none, and nothing relates one element's level to another's.

**Blazor.** Components write the element, so the level is the app's markup, and `FocusOnNavigate` looks for the page's
`h1` by selector: a page with two of them focuses the first.

**HTML** gained `headingoffset`, which lowers every heading under an element by a number of levels. It is the general
form of what a part of a screen needs, and a level inherited from the pane would be the same idea here. It is not taken,
for the reason under Decisions.

## Decisions

### The list names the screen

The two panes are not equals. The list is there at every moment, and what is open is one of its items: a mail app's
screen is "Inbox", not the message in it. So the list's title keeps the first level and the detail's is the next one
down. A reader who jumps by heading then finds the list, and under it what is open.

The opposite order would have the page's name change with every row pressed, and would leave the wide window with no name
while nothing is chosen.

### A detail beside a list with no title keeps the first level

An outline that begins at level 2 has no name for the screen. The list's builder decides: one that returns nothing draws
no bar, so the component asks it first, once per shape as before, and gives the detail its level from the answer.

A text with no words draws its bar and is no heading on either target (#2060), so it counts as no title. A title that
says nothing some other way, an image with no label or a row of controls alone, is found out only once it is lowered,
after the detail's level is decided, so the detail stays at the next level under it: that title needs a label.

### The level is the bar's parameter, and not a depth the pane hands down

An ambient depth, as `headingoffset` is, would reach every heading in a pane, the app's own `Text(headingLevel: 2)`
included, and would change what an app wrote without a word at the place it wrote it. What is wrong here is two bars, so
the bar says its level. The app's own headings inside the panes stay what they were.

### `ListDetail` takes the level too

Its bars are built inside it, so an app that shows it under a bar of its own has no other way to say that the screen is
already named. The one number is the level of the title that names the list-detail, and the detail's follows from it. At 6
the detail's stays at 6, since there is no seventh.

### A wrong level is refused at the constructor

`MergeSemantics` refuses it already, in the build of the bar, where the stack holds none of the app's code. The three
constructors ask the toolbar they share, so the app reads the exception at the line it wrote.

## Risks

- A test of an app's own that looks for the detail's `h1` on a wide window fails. That title was the defect. The
  Upgrading page names it.
- A screen with two bars that an app places itself still has two level-1 headings until the app says a level. Nothing
  asserts it: the handoff's debug assert is not built, and this change does not build it.
