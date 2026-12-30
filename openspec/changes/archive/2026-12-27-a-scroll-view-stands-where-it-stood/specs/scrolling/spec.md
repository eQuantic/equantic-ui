# scrolling Delta

## ADDED Requirements

### Requirement: What moves in the page stands where it was scrolled to

When a list reorders its keyed items, every scroller in an item that moves SHALL stand where it stood, on the web as on
Photon, on both axes and whichever way the page reads. A windowed list that moves SHALL show the rows at its offset, with no
scroll from the reader. It SHALL hold in a browser that moves an element whole and in one that takes it out and puts it in
again. A layer that fades out as it leaves SHALL stand where it was scrolled to while it does.

#### Scenario: Lists that change places

- **WHEN** three keyed `ListView`s of 500 rows are scrolled to 1000, 1100 and 1200, and the last becomes the first
- **THEN** each stands where it stood and shows the rows it showed, in Chromium, Firefox and WebKit

#### Scenario: A view inside the item that moves

- **WHEN** each keyed item is a box that holds a title and a scroll view, and the items change order
- **THEN** each view stands where it stood

#### Scenario: Sideways, where the page reads right to left

- **WHEN** three keyed views that scroll sideways are scrolled in a page that reads right to left, and change order
- **THEN** each stands where it stood

#### Scenario: A page around the list

- **WHEN** a page scrolled to 1500 holds a list that, in one build, replaces an item 2400 high and moves another whose own
  view is scrolled to 300
- **THEN** the page stands at 1500 and the view at 300

#### Scenario: A scroller shown as the list is reordered

- **WHEN** a scroller at 300 is in an element that is not shown, and one build shows it and reorders a list elsewhere
- **THEN** the scroller stands at 300

#### Scenario: Lines above what a reader looks at

- **WHEN** a build adds a line above what is in view in a scroller of the app's own, and reorders a list elsewhere
- **THEN** the scroller stands where the browser puts it when no list is reordered

#### Scenario: A reader who did not wait for the code

- **WHEN** a reader scrolls a view of the server's page before the runtime runs, and the list reorders after
- **THEN** the view stands where the reader left it

#### Scenario: A dialog scrolled to its foot

- **WHEN** a dialog whose content is scrolled to 320 is closed
- **THEN** the content stands at 320 while the dialog fades out

### Requirement: A scroll view stands where it is asked to once what it holds is there

A scroll view whose `Offset`, or whose `Request`, is past the end of what it holds SHALL stand there as soon as what it holds
reaches it, while a `LayoutBuilder` inside it has not built or a custom layout inside it was not laid out, on the web as on
Photon. A reader who scrolls it before that SHALL be left where they went. Once everything it holds is there it SHALL
stand at the end, and stay there when more comes.

#### Scenario: A view over what a builder builds

- **WHEN** a scroll view 200 high with an `Offset` of 500 holds a `LayoutBuilder` that builds a box 2400 high
- **THEN** it opens at 500

#### Scenario: The first request of a view over what a builder builds

- **WHEN** the same view has no `Offset` and a `Request` for 500
- **THEN** it stands at 500

#### Scenario: A builder inside a builder

- **WHEN** what the builder builds is a box 300 high over a second builder, which builds one 2400 high
- **THEN** the view opens at 500

#### Scenario: A custom layout

- **WHEN** the view holds a `CustomMultiChildLayout` that takes the height of its one child, 2400
- **THEN** the view opens at 500

#### Scenario: A request for the end of what grows with it

- **WHEN** a custom layout grows from 300 to 2400 in the build that asks its view for 2200
- **THEN** the view stands at 2200

#### Scenario: Everything is there and it is not enough

- **WHEN** the builder builds a box 400 high, and one 2400 high at the next build
- **THEN** the view stands at 200 after both

#### Scenario: A reader who does not wait

- **WHEN** the view holds a box 300 high over the builder, and the reader scrolls to 40 before the builder built
- **THEN** it stands at 40
