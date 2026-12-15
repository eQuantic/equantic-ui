## MODIFIED Requirements

### Requirement: A password's field is said to be one

`SemanticNode.Obscured` SHALL be true for a text field whose `TextEntry.Obscure` is set, and false for every other node. The Windows bridge SHALL answer UI Automation's `IsPassword` true for such a node and raise a property change when it changes. The Android bridge SHALL set the node's password state. The macOS bridge SHALL give such a node's element AppKit's `AXSecureTextField` subrole, on the same element as the node changes, and take it away when the node is no longer a password's.

#### Scenario: A password field read through UI Automation

- **WHEN** a UI Automation client reads a password field holding "1234" and a name field
- **THEN** the password field's `IsPassword` is true and its document reads four dots, and the name field's `IsPassword` is false

#### Scenario: The dots are shown

- **WHEN** a password field a client holds comes to show what it holds and the frame draws
- **THEN** its element stays the same, and the bridge reports `IsPassword` changed from true to nothing and the value changed to the text

#### Scenario: A password field on Android

- **WHEN** the accessibility tree of a Photon window holding a password field is dumped on Android
- **THEN** the field is an `EditText` whose password state is true and whose text is its dots

#### Scenario: A password field read through AppKit

- **WHEN** AppKit is asked for the elements of a page holding a password field and a name field
- **THEN** the password field's element is an `AXTextField` with the `AXSecureTextField` subrole, which AppKit describes as "secure text field", and the name field's has no subrole

#### Scenario: The dots are shown on the Mac

- **WHEN** a password field comes to show what it holds and AppKit asks for the elements again
- **THEN** the field's element is the same one, and it has no subrole
