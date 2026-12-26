## ADDED Requirements

### Requirement: A box glides from where the box of its tag last stood

A `Hero` SHALL draw its child travelling from the rectangle the hero of the same tag was drawn at in the frame before,
inside the nearest `HeroScope` (the screen where there is none), to the rectangle layout gives it now, on the motion it
states: its position and its size, with its corners and its border its own at every frame. A hero seen for the first
time, one whose tag was not drawn the frame before and one that states no motion SHALL be drawn in place. Rectangles
SHALL be compared in the scope's own coordinates. A hero SHALL change no layout, no order of focus and nothing a
screen reader hears, and every realizer SHALL draw it or fail to build.

#### Scenario: A mark that moves to another box

- **WHEN** three boxes 80, 160 and 60 wide stand in a row, a tagged mark is drawn under the first, and a rebuild draws
  it under the third
- **THEN** half way through its motion the mark's left edge and its width are each half way between the two, and at the
  end they are the third box's, on the web and on Photon

#### Scenario: Two scopes

- **WHEN** two such rows stand in two `HeroScope`s and the mark of the first moves
- **THEN** the mark of the second does not

#### Scenario: A page that scrolls

- **WHEN** the page scrolls by 300 between two frames and no hero changed its place in its scope
- **THEN** no hero travels

#### Scenario: Reduce Motion

- **WHEN** the person asked for reduced motion and a mark moves to another box
- **THEN** it is drawn at its new place with no travel

#### Scenario: No script

- **WHEN** a page with a hero is served and its scripts do not run
- **THEN** the hero's child is drawn where layout puts it

#### Scenario: An email

- **WHEN** a tree with a hero is realized as an email
- **THEN** the child is drawn in place
