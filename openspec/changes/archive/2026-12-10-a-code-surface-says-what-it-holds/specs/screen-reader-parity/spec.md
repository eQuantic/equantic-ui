## MODIFIED Requirements

### Requirement: A field that fails its validation says so as its state

A text field or a code surface whose value fails its validation SHALL say so as its state, never in its name: `aria-invalid` on the web, `SemanticNode.Invalid` on Photon. The macOS shell SHALL report it as `AXInvalid`, and the Android shell as the node's content-invalid flag. On iOS, whose public accessibility API has no such state, the field's message SHALL be what tells the reader, announced by the field's live region when it appears.

#### Scenario: An invalid field on both targets

- **WHEN** a `TextInput` labelled "Email" is given `error: "Enter a whole address"`
- **THEN** the web and Photon both read one text field named "Email" that is invalid

#### Scenario: A valid field

- **WHEN** the same field has no error
- **THEN** both targets read it as not invalid

#### Scenario: AppKit

- **WHEN** the macOS shell builds the elements of an invalid field and a valid one
- **THEN** AppKit answers `AXInvalid` "true" for the first and "false" for the second, and every other attribute as it did

#### Scenario: An invalid code surface on both targets

- **WHEN** a code surface labelled "Name box" is invalid
- **THEN** the web's door carries `aria-invalid="true"` and Photon's code field is invalid, and both are still named "Name box"

## ADDED Requirements

### Requirement: A code surface is described by its description

A code surface's description SHALL be heard after its name and value on every target, as a text field's is: on
the web its door SHALL carry an `aria-describedby` naming a hidden element that holds the description, present
from the first paint whether or not there is one, on the server's first pass and in the runtime alike; on
Photon the code field's node SHALL carry it as its description. A code surface with no description SHALL carry
none.

#### Scenario: A described code surface on both targets

- **WHEN** a code surface labelled "Name box" has the description "Reference isn't valid"
- **THEN** on the web its door's `aria-describedby` names a hidden element whose text is "Reference isn't
  valid", and on Photon its code field's description is "Reference isn't valid"

#### Scenario: No description

- **WHEN** the same surface has no description
- **THEN** its door carries no `aria-describedby`, the hidden element is still there and empty, and Photon's
  code field carries no description
