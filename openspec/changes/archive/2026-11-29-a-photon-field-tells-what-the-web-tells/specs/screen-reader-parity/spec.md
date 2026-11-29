## ADDED Requirements

### Requirement: A field that fails its validation says so as its state

A text field whose value fails its validation SHALL say so as its state, never in its name: `aria-invalid` on the web, `SemanticNode.Invalid` on Photon. The macOS shell SHALL report it as `AXInvalid`, and the Android shell as the node's content-invalid flag. On iOS, whose public accessibility API has no such state, the field's message SHALL be what tells the reader, announced by the field's live region when it appears.

#### Scenario: An invalid field on both targets

- **WHEN** a `TextInput` labelled "Email" is given `error: "Enter a whole address"`
- **THEN** the web and Photon both read one text field named "Email" that is invalid

#### Scenario: A valid field

- **WHEN** the same field has no error
- **THEN** both targets read it as not invalid

#### Scenario: AppKit

- **WHEN** the macOS shell builds the elements of an invalid field and a valid one
- **THEN** AppKit answers `AXInvalid` "true" for the first and "false" for the second, and every other attribute as it did
