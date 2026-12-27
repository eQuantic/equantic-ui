## ADDED Requirements

### Requirement: A Hero flies inside the scope it stands in

A `HeroScope` SHALL be a place Heroes are matched in: a Hero inside one SHALL fly only to a Hero of its tag inside the
same scope, a tag SHALL name one Hero in a scope and not on the whole screen, and the screen SHALL be the scope of a
Hero that stands in none. A flight between two Heroes of a scope SHALL be drawn in the scope's own layer: over what the
scope holds, under what is drawn after the scope, cut where the scope is cut, and moving with the scope. The motion,
the path, the shuttle, the placeholder, a flight turned on its way and Reduce Motion SHALL be as for any Hero. A scope
SHALL change no layout, no order of focus and nothing a screen reader hears, and every realizer SHALL draw it or fail
to build.

#### Scenario: Two rows that change in one commit

- **WHEN** two rows each stand in a `HeroScope`, each holds a Hero tagged "mark" in its first cell, and one build
  moves both to their third cells
- **THEN** each row's mark flies from its own first cell to its own third, on the web and on Photon, and no
  development notice is said

#### Scenario: Without a scope

- **WHEN** the same two rows stand in no scope
- **THEN** neither mark flies, and the developer is told the tag is on more than one Hero

#### Scenario: A scope that leaves with its page

- **WHEN** a page whose scope holds a Hero tagged "mark" gives way to a page whose scope holds another of that tag
- **THEN** nothing flies between the two pages

#### Scenario: A flight inside a box that scrolls

- **WHEN** a scope stands inside a box 360 wide that scrolls sideways, and its mark moves from a cell scrolled out of
  view to one in view
- **THEN** at every frame of the flight no pixel of the mark is drawn outside the box, on the web and on Photon

#### Scenario: A mark under a label

- **WHEN** a stack holds a scope around a row of marks and, after it, a row of labels, and a mark flies from the first
  cell to the third
- **THEN** at every frame the labels are drawn over the mark

#### Scenario: An email

- **WHEN** a tree with a scope is realized as an email
- **THEN** the scope's child is drawn in place, and nothing flies
