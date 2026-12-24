## MODIFIED Requirements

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
