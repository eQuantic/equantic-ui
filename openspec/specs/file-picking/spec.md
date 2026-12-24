# file-picking Specification

## Purpose
How a person hands an app files: a picker that answers with what the person chose and nothing when they cancel, and an area that takes the files dropped on it, both as `PickedFile`s that never carry a path.

## Requirements

### Requirement: A person chooses files, answered as PickedFiles

`IFilePicker.PickFilesAsync` SHALL answer with a `PickedFile` for each file the person chose, carrying its name, its MIME type (`application/octet-stream` when the target names none), its size, and content that `ReadAllBytesAsync` and `ReadAllTextAsync` read whole. `PickFileAsync` SHALL answer with one file. Neither SHALL expose a path.

#### Scenario: Two models chosen in the browser

- **WHEN** a page calls `PickFilesAsync()` from a press and the person chooses `bracket.stl` (3 bytes) and `lid.stl` (bytes 4, 5)
- **THEN** the answer is two `PickedFile`s named `bracket.stl` and `lid.stl`, the first of size 3, and reading the second's bytes gives 4, 5

#### Scenario: A file the browser cannot type

- **WHEN** the person chooses `part.step` and the browser reports no type for it
- **THEN** its `MimeType` is `application/octet-stream`

### Requirement: Choosing nothing is an ordinary answer

When the person cancels the picker, `PickFileAsync` SHALL answer null and `PickFilesAsync` SHALL answer an empty list. A cancelled token SHALL answer the same and remove the input. Where the browser reports that no gesture is live, the picker SHALL answer nothing chosen without opening, since the browser would open nothing and report nothing.

#### Scenario: The person closes the picker

- **WHEN** the browser reports a cancel on the input
- **THEN** `PickFileAsync` answers null, `PickFilesAsync` answers an empty list, and no input is left in the document

#### Scenario: A call outside a gesture

- **WHEN** `navigator.userActivation.isActive` is false and a page calls `PickFilesAsync()`
- **THEN** it answers an empty list and no input is created

### Requirement: The filters are what the picker offers

The picker SHALL offer the extensions of every filter, each dotted once and lower-cased, and SHALL offer anything when there is no filter or a filter names no extension.

#### Scenario: Two filters

- **WHEN** the filters are `Images` (`png`, `JPG`) and `Models` (`.stl`)
- **THEN** the input's `accept` is `.png,.jpg,.stl`

### Requirement: A drop area hands over the files dropped on it

A `DropTarget` SHALL call `OnDropped` with a `PickedFile` for each file dropped on it, and `OnDragOverChanged` with true once when files are carried over it and with false once when they leave or land, however many of its children the drag crosses and whatever a re-render removes under the pointer. A drag that carries no files SHALL be ignored. A disabled area SHALL refuse the drop and call no `OnDropped`. Of nested areas, only the innermost SHALL take the files.

#### Scenario: Crossing the children

- **WHEN** files are dragged into an area, across its label and its button, and out again
- **THEN** `OnDragOverChanged` is called with true and then with false, once each

#### Scenario: A re-render removes the element under the pointer

- **WHEN** files are over an area's label, the label is removed, and the drag enters and leaves the button
- **THEN** `OnDragOverChanged` is called with true and then with false, once each

#### Scenario: Dropping two models

- **WHEN** `bracket.stl` and `lid.stl` are dropped on an enabled area
- **THEN** `OnDragOverChanged` reports false and `OnDropped` receives the two files in order

#### Scenario: A disabled area

- **WHEN** a file is dragged over and dropped on an area with `Enabled = false`
- **THEN** the drag is answered with the drop effect `none` and `OnDropped` is not called

### Requirement: A file that misses every drop area is refused

Once a page has shown a drop area, a file let go outside every area SHALL be refused rather than opened by the browser over the page. Text and links dragged across the page SHALL be left to the browser.

#### Scenario: A drop that misses

- **WHEN** a page has lowered a `DropTarget` and a file is dropped on the page outside it
- **THEN** the drop's default is prevented and the drag's drop effect is `none`

### Requirement: The web realizes a drop area as a transparent element on both producers

The server render and the client lowering SHALL write the same element for a `DropTarget`: a `div` that passes its child's fill through, marked `data-eq-drop` `on` or `off`, declaring `dragenter`, `dragover`, `dragleave` and `drop`. On Photon a `DropTarget` SHALL draw its child and SHALL be registered where it was drawn, for the host to answer the files a shell hands it.

#### Scenario: Both producers agree

- **WHEN** the component parity fixture lowers a `DropTarget` over a box that fills across, and a disabled one
- **THEN** the server's tree and the client's tree are identical

### Requirement: The Photon host takes dropped files by the browser's rules

`PhotonHost` SHALL answer files a shell carries over the window (`DragFilesOver`), carries away (`DragFilesLeft`) and
drops (`DropFiles`) by the rules of the drop area on the web: every `DropTarget` a press under the files would reach SHALL
be told it is over them once, an outer one and a disabled one included, and told it is not once when they leave or land; one
that something else stands over there SHALL hear nothing; the innermost target under a drop SHALL take the files when it is
enabled; a disabled innermost target SHALL refuse them, and no target around it SHALL take them. `DragFilesOver` SHALL answer
whether the innermost target there takes files.

#### Scenario: Nested areas

- **WHEN** files are carried over an inner area inside an outer one, then over the outer one alone, then away
- **THEN** the outer and the inner hear they are over, then the inner hears it is not, then the outer

#### Scenario: A disabled inner area

- **WHEN** files are dropped on a disabled area inside an enabled one
- **THEN** neither takes them, and `DragFilesOver` answered false there

#### Scenario: A box over the area

- **WHEN** a painted box that is no part of an area is drawn over it, and files are carried over the box and dropped
- **THEN** the area hears nothing, takes nothing, and `DragFilesOver` answered false there

### Requirement: A Windows window takes files from the file manager and the open dialog

On Windows the window SHALL register an OLE drop target on its single-threaded apartment that hands the host the
paths of a drag carrying CF_HDROP, as `PickedFile`s, at their point in the window in dp, shows a copy where the host
takes files and none elsewhere, and ignores a drag that carries no files. `IFilePicker` SHALL be answered through the
native open dialog, each chosen file read when asked, typed by the content type Windows declares for its extension,
and never exposing its path. A cancelled dialog SHALL choose nothing, and a chosen folder SHALL be no file.

#### Scenario: Files dragged from the file manager

- **WHEN** a data object carrying `a.txt` and `b.csv` as CF_HDROP enters, moves over and is dropped on the window's
  drop target at screen points that the window maps to (10, 20), (11, 21) and (12, 22)
- **THEN** the host is told the files are over at the first two points and receives `a.txt` and `b.csv` at the third,
  and each call answers a copy

#### Scenario: A chosen text file

- **WHEN** the open dialog answers a path to `notes.txt` holding "hello"
- **THEN** the picked file is named `notes.txt`, typed `text/plain`, five bytes long, reads "hello", and no member
  of it holds the folder it lies in
