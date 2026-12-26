# served-runtime

## ADDED Requirements

### Requirement: The runtime decides nothing by a class's name

The build of the served set renames every class, so the runtime SHALL NOT choose between two answers by the name of a class of its own.
A message the runtime writes about a component SHALL name the class as C# does, from the identity the class carries, and one about a node SHALL
name its `NodeKind`.

#### Scenario: A component of the SDK that fails

- **WHEN** the served set lowers an `Accordion` whose build throws
- **THEN** what it reports names `Accordion`

#### Scenario: Two value types given one name

- **WHEN** two value types of the vocabulary hold the same class name in the served set
- **THEN** two values of either are equal when their members are, and a value of one never equals a value of the other
