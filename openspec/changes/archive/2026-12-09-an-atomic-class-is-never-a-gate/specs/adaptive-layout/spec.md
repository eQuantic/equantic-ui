## ADDED Requirements

### Requirement: A gate's name is no other class's

The web SHALL keep the class names that start `eq-v` and a gate's kind (`c`, `m` or `x`) for the gates
alone: both web producers SHALL name an atomic declaration's class outside them, alike, and the browser
SHALL read a class as a gate only when it is a gate's name as the producers spell one.

#### Scenario: A declaration whose hash starts as a gate's name

- **WHEN** a Box declares `Height = SizeValue.Fixed(38)`, whose declaration `height:38px` hashes to `vc191n`
- **THEN** the server and the browser both name its class `eq-_vc191n`, and the browser reads it as no gate

#### Scenario: A pressable's content is lifted alike

- **WHEN** a Pressable's child is a Box 38 dp tall that holds another Box
- **THEN** the inner Box carries no `eq-lift` in the browser, as on the server, and the page hydrates as
  it was served

#### Scenario: A name that only starts as a gate's

- **WHEN** the browser reads `eq-vc191n`, `eq-vx600-840` or `eq-vc0600`
- **THEN** none is a gate: it has no rules, and the element that carries it is not hidden by it
