## MODIFIED Requirements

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
