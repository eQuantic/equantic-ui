# design-engine Delta

## ADDED Requirements

### Requirement: The property panel shows a content written as a string

`inspect` SHALL answer a parameter or a settable member declared as a node as a property of type `string`, with what the
file writes as its value, when the expression written for it has the type `string` itself and converts to the declared
type. It SHALL leave the member out when what is written builds a node, when nothing is written for it, and when it holds
a list of nodes. The rule SHALL be the same for an argument, for a member of an object initializer and for a member of a
value the construction carries.

#### Scenario: A button's label

- **WHEN** a node written as `Button("Add")` is inspected
- **THEN** its `child` is answered as an editable property of type `string` whose value is `"Add"`
- **AND** `setProperty` with `"Create"` answers the edit that makes it `Button("Create")`

#### Scenario: A content built as a node

- **WHEN** a node written as `Button(Text("Add"))`, or with a choice between a string and a node, is inspected
- **THEN** its `child` is not among the properties

#### Scenario: A content nobody wrote

- **WHEN** a node written as `Button("Add")`, whose `leading` is not written, is inspected
- **THEN** `leading` is not among the properties
