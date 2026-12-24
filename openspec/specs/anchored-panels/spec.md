# anchored-panels Specification

## Purpose
What a panel anchored to a control is to assistive technology: the combobox of an anchored listbox is the element the keyboard is in, the trigger or the text control of a field, on both web producers.

## Requirements

### Requirement: The combobox is the element the keyboard is in

An `Anchored` whose panel is a `Listbox` SHALL make its anchor the combobox, with `aria-haspopup`, and while
it is open `aria-controls` naming the panel and `aria-activedescendant` naming the active option. When the
anchor holds a text control, these SHALL be on that text control, which keeps the focus while the arrows
walk the list; otherwise they SHALL be on the anchor's root, the trigger. Both web producers, the server's
and the client's, SHALL agree.

#### Scenario: A field that anchors a listbox

- **WHEN** a box holding a `TextEntry` anchors an open listbox whose active option is the second
- **THEN** the `input` is the combobox, with `aria-controls` naming the listbox and `aria-activedescendant`
  its second option, and nothing else is a combobox

#### Scenario: A Select's trigger

- **WHEN** a `Select` is opened
- **THEN** its trigger is the combobox, as before

### Requirement: A listbox's options may stand in labelled groups

A `Select` given `groups` SHALL draw its ungrouped `options` first and then, for each `OptionGroup`
whose label is not empty, a heading showing the label followed by that group's options. On the web the
open `role="listbox"` SHALL hold, per such group, one `role="group"` element whose `aria-label` is the
label and which contains the heading, hidden from readers since the group's name already says it, and
the group's `role="option"` rows; the server's producer and the
client's SHALL write the same tree. On Photon the menu SHALL draw the same heading over the same rows. A
group whose label is empty or blank SHALL draw no heading and wrap no group, its options read as
ungrouped. An open Select with no options SHALL name no active option.

#### Scenario: A grouped Select opened on the web

- **WHEN** `new Select(["Lisboa"], 0, groups: [new OptionGroup("A seguir", ["Braga", "Faro"])])` is
  opened and lowered by the server's realizer and by the client's
- **THEN** the `role="listbox"` holds the option `Lisboa`, then one `role="group"` with
  `aria-label="A seguir"` holding the text `A seguir` and the options `Braga` and `Faro`, and both
  producers' trees are equal

#### Scenario: A group with no name

- **WHEN** `new Select(groups: [new OptionGroup("", ["Braga", "Faro"])])`, or with a label of blank
  space, is opened on either target
- **THEN** the listbox holds the options `Braga` and `Faro` with no `role="group"` around them and no
  heading above them

### Requirement: The options of every group are one list

The index a `Select`'s `selectedIndex` names and its `onChanged` reports SHALL be the option's position
in reading order: the ungrouped options, then each group's options in turn. While the panel is open,
ArrowDown and ArrowUp SHALL move the highlight over that one list, from the last option of a group to the
first of the next and back, never stopping on a heading, and clamping at the list's ends; Enter SHALL
choose the highlighted option. On the web `aria-activedescendant` SHALL name the highlighted option,
which stands inside its group. Photon SHALL report the same index for the same keys.

#### Scenario: The arrows cross a group on the web

- **WHEN** `new Select(groups: [new OptionGroup("Open", ["Lisboa", "Porto"]), new OptionGroup("Next", ["Braga"])], selectedIndex: 1, onChanged: chosen.Add)`
  is opened in the browser, ArrowDown is pressed and then Enter
- **THEN** after ArrowDown the field's `aria-activedescendant` names the option `Braga`, whose parent is
  the `role="group"` labelled `Next`, and after Enter `chosen` holds `2`

#### Scenario: The arrows cross a group on Photon

- **WHEN** the same Select is opened on Photon, ArrowDown is pressed and then Enter
- **THEN** `chosen` holds `2` and the panel is closed

#### Scenario: The field shows a grouped choice

- **WHEN** `new Select(["Lisboa"], 2, groups: [new OptionGroup("Next", ["Braga", "Faro"])])` is laid out
  on either target
- **THEN** the field shows `Faro`

### Requirement: A panel may open at a point of its anchor

An `Anchored` with `At` set SHALL place its panel's top-left corner at that point of the anchor's box, plus its
`Gap`, instead of along one of the anchor's edges, on both targets; with `At` null it SHALL keep its
`Placement`.

#### Scenario: A menu where the pointer asked

- **WHEN** an open `Anchored` over a 200 by 40 row has `At` (120, 30)
- **THEN** its panel's top-left corner stands 120 px right of the row's left edge and 30 px below its top

### Requirement: An anchored panel stays inside the viewport's width

An `Anchored` panel its placement would put past the viewport's start or end edge SHALL be moved back inside,
`Anchored.ViewportInset` from that edge, and one wider than the room between the two insets SHALL start at the start
edge's, on the web and on Photon alike. A `DatePicker` SHALL hang its calendar `BottomEnd`, under the end of its field.

#### Scenario: A date picker on a field that spans the viewport

- **WHEN** a date picker's field spans a 390, a 768 or a 1280 wide viewport, and its calendar opens
- **THEN** the whole calendar lies inside the viewport, its inset from each edge, and its end sits under the opener's

#### Scenario: A panel past the start edge

- **WHEN** a panel hung `BottomEnd` from a 40dp anchor at the start of a 360 viewport would start before it
- **THEN** it starts at the inset, and so does one wider than the viewport

#### Scenario: A panel on the web

- **WHEN** the web lays a panel out from 306 to 640 in a 390 viewport
- **THEN** the runtime moves it by its `translate` to end at 382, and measures it again from where its placement put it

### Requirement: An anchored panel holds Escape only while it is open

An anchored panel with an `onDismiss` SHALL declare Escape as a shortcut only while it is open, on the web as on
Photon. A panel with `motion` stays mounted while closed, for its transitions, and SHALL hold no binding then.

#### Scenario: A closed panel with motion

- **WHEN** an anchored panel with `motion` and an `onDismiss` is closed
- **THEN** its panel and scrim are still lowered, and it holds no Escape binding

#### Scenario: An open panel beside a closed one

- **WHEN** an open anchored panel comes earlier in the tree than a closed panel with `motion`, and Escape is pressed
- **THEN** the open panel's `onDismiss` runs, and the closed panel's does not

### Requirement: An open panel takes the press and the pointer over what lies under it

An open `Anchored` panel SHALL take a press wherever its box stands over the page, on the web, where the panel is an
element above the page and above its scrim, and on Photon alike. A control inside it, a pressable, a text field, a link,
a code surface or a sheet, SHALL take its own press and show its own pointer, whether or not the `Anchored` has an
`OnDismiss`. A press inside the box that no control of the panel takes, its padding, a hint's text or the gaps of a
list, SHALL be the panel's: it SHALL press no pressable, place no caret, follow no link and reach no code surface or
sheet that lies under the panel, SHALL NOT dismiss the panel and SHALL NOT end the editing of a field, on the web
included, where it moves no keyboard, and the pointer there SHALL be the arrow. A panel inside a panel SHALL take the
same over the outer one. A press outside the panel's box SHALL reach its scrim, where it has one, or the page. What else lies
under the panel SHALL take nothing that starts inside its box either: a canvas, a pointer listener, a gesture
detector, a drag surface, a scroll's pan and its wheel, a table's scrollbar and its pan, a sortable item, a drop zone,
a context target's long press and its secondary click, a tap, and the hover of any of it, its callbacks, its hover
look and its shape's parts included. Inside the box only what the panel's own layer holds, and a layer shown over it,
SHALL arm a gesture, answer a request or hover. A listener or a detector around the `Anchored` itself SHALL hear
nothing inside the panel's box either, on the web, where the panel lies inside its element, as on Photon, where the panel
is a layer over the page, as Flutter's overlay child is outside the hit path of the widgets around its portal.

#### Scenario: A field in a panel, with and without a scrim

- **WHEN** an open `Anchored` over a page's pressable holds a text field, with an `OnDismiss` or without one, and the
  field is pressed
- **THEN** the field takes the caret and the press, the pointer over it is the text beam, the page's pressable is
  not pressed and the panel is not dismissed

#### Scenario: A link, a code surface and a sheet in a panel

- **WHEN** an open `Anchored` holds a `Link`, a code surface or a sheet and each is pressed, with or without an `OnDismiss`
- **THEN** the link navigates, and the code surface and the sheet take the press, each with its own pointer, and
  nothing under the panel does

#### Scenario: A panel's padding on Photon

- **WHEN** an open `Anchored` stands over a page's pressable, field, link, code surface or sheet, and its padding is pressed
- **THEN** none of them takes the press, the panel is not dismissed, and the pointer there is the arrow

#### Scenario: A panel's padding on the web

- **WHEN** a field holds the keyboard and the padding of an open `Anchored`, or the text of a hint it shows, is pressed
- **THEN** the field keeps the keyboard and its caret, while a press on a control of the panel takes the keyboard that
  control takes

#### Scenario: A menu's or a select's padding

- **WHEN** the padding of an open `Menu` or `Select`, between its edge and a row, is pressed
- **THEN** nothing is selected or chosen and the panel stays open

#### Scenario: A panel in a panel

- **WHEN** an open panel stands over a field of the panel that holds it, and its padding is pressed
- **THEN** the outer panel's field takes no press, and the inner panel's own field takes its own

#### Scenario: The panel on the web

- **WHEN** the web lowers an open `Anchored` with an `OnDismiss`
- **THEN** the scrim and then the panel follow the anchor, and the panel's layer is above the scrim's

#### Scenario: A gesture that starts on a panel on Photon

- **WHEN** an open `Anchored` stands over a page's canvas, listener, gesture detector, drag surface, scroll view,
  sortable list or context target, filled or painting nothing at the point, and a press, a drag, a pan, a long press, a
  secondary click, a tap or a hover starts on the panel's padding
- **THEN** the page's node hears none of it, where the same gesture below the panel reaches it

#### Scenario: A listener under a panel on the web

- **WHEN** the browser stacks an open `Anchored` panel that paints nothing at the point over a page's listener, and the
  pointer goes down there
- **THEN** the panel answers the pointer over its whole box and the page's listener hears nothing, as it hears the
  same press below the panel

#### Scenario: A listener around the anchor

- **WHEN** a listener wraps an `Anchored` whose panel is open, and the pointer goes down on the panel's padding, then on
  what the listener wraps outside the panel
- **THEN** the listener hears nothing on the panel and hears the press outside it, on the web and on Photon alike

### Requirement: A panel with a motion gives its autofocus the focus each time it opens

An anchored panel with a `motion` stays mounted while it is closed. Closed, its controls and its scrim SHALL be no stops of
the keyboard's, and an `autofocus` in it SHALL ask for nothing. As it opens it SHALL be visible at once, and the `autofocus`
in it SHALL take the focus, every time it opens, on the web as on Photon.

#### Scenario: A panel opened twice

- **WHEN** an anchored panel with a motion, whose field has `autofocus` while the panel is open, is opened, closed and
  opened again by the keyboard
- **THEN** the field has the focus both times, and what is typed goes into it

#### Scenario: A panel that has not opened yet

- **WHEN** a page is drawn with such a panel closed
- **THEN** the panel's field does not have the focus

### Requirement: A panel's id is its place in the tree

The id an anchored panel with a role is named by SHALL be its place in the tree, the same in the server's page and in the
browser's, so a panel the page holds closed is taken over with no difference, and two panels of the same words have two ids. The place SHALL include which of the page's
trees the panel stands in, so two bridges of a page that hold a panel at the same place have two ids.

#### Scenario: A closed panel in the server's page

- **WHEN** the server draws a page that keeps a closed panel with a role and a motion, and the browser takes it over
- **THEN** the panel has the id the server wrote

#### Scenario: A panel in each of two bridges

- **WHEN** a page written as markup holds two bridges, each with a panel at its root
- **THEN** the two panels have two ids, the same two on the server and in the browser
