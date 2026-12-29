## ADDED Requirements

### Requirement: What a horizontal scroll view holds is as wide as it takes

A `ScrollView` on the horizontal axis SHALL lay its content out in a room with no end across, on the web as on Photon: the
content SHALL be as wide as it takes on one line, whatever part of the view it says it fills, and the view SHALL scroll to its
end, from the start as the reading direction has it. A width the content states, a fixed one or the window's, and the most it
says it may be SHALL stand, and a box that fills a view that fills its viewport and states its least width SHALL be the wider
of the two, as its own requirement says: on the web whatever draws it, a component, an adaptive child, a run or a wrapper that
takes its size, and in what fills the view, and on Photon where the view holds it itself. Where the outermost of what the view
holds takes its width from what is in it, a row, a column or a card that states none, such a box SHALL be as wide as it takes
on one line, and what stands after it SHALL be after all it holds. It SHALL be so in what fills the view too, inside a card of
a row, or of a column that starts, centres or ends its children, and in a grid with an `Auto` column that states no width.
Content narrower than the view fills it on both targets where the view fills its viewport. On the web it does without that
too, and there a control as wide as its own content SHALL keep that width. Content of a view that does not fill its viewport
SHALL keep its own height. A line, a column or a `Flexible` that holds the view itself SHALL be no wider for what the view
holds.

What fills has no width of its own to give the content: in a view that fills its viewport a `Canvas`, a `Drawing`, an `Image`
or a `WebFrame` that fills SHALL be as wide as the view, or as what stands with it where that is wider, and the view SHALL not
scroll for it. On the web it SHALL be so in a view that does not fill its viewport too, alone in the view and in whatever
takes its own width from what holds it: a box, a control the picture fills, a child that a column stretches, a layer of a
stack placed by its two edges, a cell of a grid whose columns all share or state their width, and a column itself, whichever
way it places its children. A control around a card or an adaptive child that holds the picture takes its width so where a view
that fills its viewport, a column that stretches, a `Flexible` or such a cell gives it one. What draws no box of its own between the two, an
adaptive child, a control of several nodes, a place watched for or what an animation builds, SHALL change none of this, however
many of them there are. In a row the picture takes, on its own as in a `Flexible`, what stands beside it leaves of the view, which is
nothing where that fills it. Anywhere else such a picture SHALL keep on the web the width the browser gives one, an image the
width of its file, so it is seen, and the view SHALL scroll to its end: in a card of a row, whether the row stretches it or
not, in a card a column starts, centres or ends, in a card in a control that nothing gives a width, in a layer that hugs, in a
scroll view in a row, and in every cell of a grid with an `Auto` column. Photon draws no `WebFrame`, so a frame's width is the web's alone to answer. A sideways view with no
width but that of what it holds SHALL take none from such a picture, on both targets, where it stands in no other, and on the
web where the other one holds a box that states its least width, which stands without a room.

`Flexible` children of a row
SHALL make the content as wide as what they hold takes together, and on the web each takes its share of that width.

#### Scenario: A line longer than the view

- **WHEN** a horizontal scroll view 342 wide holds a text of one line that takes 600, alone, in a box, in a column that
  starts its children, or beside another in a row, in a page that reads from left to right and in one that reads from right to
  left
- **THEN** the text is on one line with no ellipsis, and the view scrolls until its end is inside

#### Scenario: Cards of a fixed width

- **WHEN** the same view holds a row of three cards 160 wide, 8 apart, each with a word wider than it
- **THEN** the view scrolls by 154, and each word breaks inside its card

#### Scenario: A control narrower than the view

- **WHEN** the same view holds a `Button` that says "Save", on the web
- **THEN** the button is as wide as its own content, and as wide as the view where the view fills its viewport

#### Scenario: Content narrower than the view

- **WHEN** the same view, filling its viewport, holds a box around a short text
- **THEN** the box is 342 wide and the view has nothing to scroll

#### Scenario: A picture that fills a narrow view

- **WHEN** a horizontal scroll view 200 wide that fills its viewport holds a `Canvas`, a `Drawing`, an `Image` or a
  `WebFrame` that fills, alone or in a box or a column that fills
- **THEN** it is 200 wide, and the view has nothing to scroll

#### Scenario: A picture in a card, in a sideways view

- **WHEN** the same view holds a row of two boxes with padding, each with a picture that fills it, on the web
- **THEN** each picture is as wide as the browser makes one, and the view scrolls to the end of the second

#### Scenario: A picture in a card that is a control, in a sideways view

- **WHEN** a horizontal scroll view 200 wide holds a control around a box with a picture that fills it, in a column that
  stretches, in a `Flexible` or in a grid's `Flex(1)` column, on the web
- **THEN** the control and the picture are 200 wide, and the view has nothing to scroll

#### Scenario: A card in an adaptive child, in a sideways view

- **WHEN** a horizontal scroll view 200 wide holds an adaptive child, whose arm holds a watched control of several nodes around a box
  with a picture that fills it, alone, in a column that stretches or in a `Flexible`, on the web
- **THEN** the box and the picture are 200 wide, and the view has nothing to scroll

#### Scenario: A picture in a grid, in a sideways view

- **WHEN** a horizontal scroll view 200 wide holds a grid that fills, with a picture that fills in each of two `Flex(1)` columns, or
  with a label in an `Auto` column and such a picture in a `Flex(1)` one, on the web
- **THEN** each of the two is 100 wide and the view has nothing to scroll, or the picture is as wide as the browser makes one and
  the view scrolls to its end

#### Scenario: Shares in a sideways view

- **WHEN** the same view holds a row of two `Flexible` children that take 180 and 60
- **THEN** the content is 240 wide and the view scrolls by 40

#### Scenario: A view inside a row

- **WHEN** a row 342 wide holds such a view, over eight chips that take 616
- **THEN** the view is 342 wide and scrolls by 274

#### Scenario: A least width stated by what a component draws

- **WHEN** a view 400 wide that fills its viewport holds a component whose box fills its width and states a `MinWidth` of 300,
  around a text of sixty words, on the web
- **THEN** the box is 400 wide, the text takes several lines, and there is nothing to scroll, and in a view 200 wide the box is
  300 wide and the view scrolls by 100

#### Scenario: A least width in a row that takes its width from it

- **WHEN** a view 400 wide that fills its viewport holds a row that states no width, over a component whose box fills its width
  and states a `MinWidth` of 300 around content 900 wide, and a text after it, on the web
- **THEN** the box is 900 wide, the text is after it, and the view scrolls to the end of the text
