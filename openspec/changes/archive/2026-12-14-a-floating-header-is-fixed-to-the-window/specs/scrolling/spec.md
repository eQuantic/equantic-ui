## ADDED Requirements

### Requirement: A floating header is fixed to the window

A floating `Pinned` SHALL stand at its offset from the window's top, across the window's width, on the web and on
Photon, whatever scroll view it is written in and however far that view has scrolled. It SHALL take no room and no
gap in its parent, written there or built by a component there. It SHALL be drawn above the whole page and take the
presses there, and the scrollers and clipping boxes it is written in SHALL clip none of what it draws or of the presses
it takes. Its focus stops, shortcuts and live regions SHALL keep its place in the document.

#### Scenario: At rest

- **WHEN** a column with a gap of 10 in a scroll view narrower than the window holds a floating header 40 tall at 8
  from the top, then rows 60 tall
- **THEN** the header stands at 8 across the window's width, the first row at 0 and the second at 70

#### Scenario: Scrolled

- **WHEN** the view scrolls 100
- **THEN** the header stays where it was and the rows move under it, and the header is drawn and pressed there,
  past the scroll view's edge too

#### Scenario: Built by a component, beside an aside

- **WHEN** a component builds the floating header, or a panel is drawn after the scroll view it is written in
- **THEN** the header is drawn above the rows and the panel and takes the press there, and Tab still reaches it
  where it is written
