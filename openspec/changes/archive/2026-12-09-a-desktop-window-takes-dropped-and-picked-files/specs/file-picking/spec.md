## MODIFIED Requirements

### Requirement: The web realizes a drop area as a transparent element on both producers

The server render and the client lowering SHALL write the same element for a `DropTarget`: a `div` that passes its child's fill through, marked `data-eq-drop` `on` or `off`, declaring `dragenter`, `dragover`, `dragleave` and `drop`. On Photon a `DropTarget` SHALL draw its child and SHALL be registered where it was drawn, for the host to answer the files a shell hands it.

#### Scenario: Both producers agree

- **WHEN** the component parity fixture lowers a `DropTarget` over a box that fills across, and a disabled one
- **THEN** the server's tree and the client's tree are identical

## ADDED Requirements

### Requirement: The Photon host takes dropped files by the browser's rules

`PhotonHost` SHALL answer files a shell carries over the window (`DragFilesOver`), carries away (`DragFilesLeft`) and
drops (`DropFiles`) by the rules of the drop area on the web: every `DropTarget` under the files SHALL be told it is
over them once, an outer one and a disabled one included, and told it is not once when they leave or land; the
innermost target under a drop SHALL take the files when it is enabled; a disabled innermost target SHALL refuse them,
and no target around it SHALL take them. `DragFilesOver` SHALL answer whether the innermost target there takes files.

#### Scenario: Nested areas

- **WHEN** files are carried over an inner area inside an outer one, then over the outer one alone, then away
- **THEN** the outer and the inner hear they are over, then the inner hears it is not, then the outer

#### Scenario: A disabled inner area

- **WHEN** files are dropped on a disabled area inside an enabled one
- **THEN** neither takes them, and `DragFilesOver` answered false there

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
