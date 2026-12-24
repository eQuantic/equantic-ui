## MODIFIED Requirements

### Requirement: The browser keeps a node's state on its position

In the browser, what the runtime keeps for a node between renders SHALL belong to the node's position and
SHALL leave the tree with it. This covers a scroll view's applied offset, its last honoured request, its
last reported viewport and its observer; a table viewport's last report; an `InView`'s observer and last
report; a filling canvas's observer; and a code surface's last revealed version. A node that takes a
position another node held SHALL start with its own state, even when the reconciler draws it on the
other node's DOM element. A node that keeps its position across a render SHALL keep its state. A heading whose level
changes is written as another element, and SHALL keep the focus a person had in it: the element at the same place in the
new heading takes it, without scrolling to it, where the new heading has the same kind of element there.

#### Scenario: A scroll view at another's place on the same DOM element

- **WHEN** a scroll view honoured a request of version 1 and was scrolled to 300, and a scroll view at
  another position is drawn on the same DOM element with a request of version 1 to 40
- **THEN** the element is scrolled to 40

#### Scenario: A scroll view at another's place that declares no offset

- **WHEN** a scroll view was scrolled to 300, and a scroll view at another position that declares no
  offset is drawn on the same DOM element
- **THEN** the element is scrolled to 0

#### Scenario: A scroll view keeps its position

- **WHEN** a scroll view was scrolled to 300 and its position draws it again
- **THEN** it is still at 300

#### Scenario: A scroll view leaves the tree

- **WHEN** a scroll view that reports its viewport leaves the tree
- **THEN** the observer watching its element is disconnected

#### Scenario: A title goes one level under with the focus in it

- **WHEN** the focus is on a link in the title of an open item, and the list beside it takes a title, so the open item's
  goes from an `h1` to an `h2`
- **THEN** the link in the `h2` has the focus, and nothing scrolled
- **AND** a title with another key, or one that has no link there, takes no focus

#### Scenario: A code surface at another's place

- **WHEN** a code surface's model moved its caret since the last render, and a surface with another key
  takes its place over a model whose caret has moved too
- **THEN** the caret of the surface that kept its position is brought into view, and the replacing
  surface's caret is not
