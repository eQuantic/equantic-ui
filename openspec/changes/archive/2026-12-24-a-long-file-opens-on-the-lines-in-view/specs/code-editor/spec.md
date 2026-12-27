## ADDED Requirements

### Requirement: A long file opens on the lines a view can show

A `CodeEditor` that scrolls its code SHALL build, on every frame, a number of lines that does not grow with the file. Before
its view is measured, on its first frame and in the page a server writes, it SHALL take the view for as tall as it can turn
out to be: its fixed `Height` or its `MaxHeight`, and never over 4,320 dp. The first frame SHALL leave no line of the view
blank in a window up to that height. An editor as tall as its code SHALL build all of it.

#### Scenario: Twenty thousand lines

- **WHEN** an editor that fills an 800 by 600 window opens a file of 20,000 lines
- **THEN** its first frame builds as many lines as that of a file of 1,000, and the lines at the top of the file are drawn

#### Scenario: A tall window

- **WHEN** the window is 4,000 dp tall
- **THEN** the first frame has a line everywhere the measured one has

#### Scenario: A view mounted again

- **WHEN** an editor that was asked to show line 5,000 grows with its code and then scrolls it again
- **THEN** the first frame of its new view, which stands at that line, holds the lines there

#### Scenario: A file kept under a tab

- **WHEN** a person scrolls an editor the app keeps, the app shows another tab in its place, and then the editor again
- **THEN** its new view stands at the top, or where the editor was last asked to go, and its first frame holds the lines there

#### Scenario: A pane closed to no height

- **WHEN** the pane an editor fills is closed to a height of zero after its person scrolled away from the line it was asked to
  show
- **THEN** no frame is asked for while the pane stays closed, and the editor stands where the person left it when it opens

#### Scenario: The page a server writes

- **WHEN** a server renders a page with that editor
- **THEN** its HTML holds the first lines of the file and not the 20,000
