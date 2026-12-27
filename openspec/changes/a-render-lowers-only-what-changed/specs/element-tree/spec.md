# Element tree

## ADDED Requirements

### Requirement: A component nothing built in is not lowered again

In the browser, a render that lowers a page SHALL take the markup a component has, and lower nothing of it, when nothing at
its position or below it built since it was lowered, it is lowered with what it was lowered with, and all it holds says what
it has to say in its element. The DOM the render leaves SHALL be the DOM a render that builds and lowers every position
leaves. What an ancestor writes on that markup SHALL NOT change what the render before it drew. A component whose build
answers the very node it answered before SHALL count as one that did not build, except in a render that builds every
position.

#### Scenario: A page changes one of its rows

- **WHEN** a page of rows that are components hands one of them another configuration and the others the one they hold
- **THEN** one row is lowered, and the page's DOM is the DOM a render of every position leaves

#### Scenario: A row moves

- **WHEN** a page hands keyed rows back in another order
- **THEN** no row is lowered, and each row's element is the one it had, at its new place

#### Scenario: A row that holds a shortcut

- **WHEN** a row holds a `Shortcut` and the page renders again with the same row
- **THEN** the row is lowered again, and the shortcut is still live

#### Scenario: The theme changes

- **WHEN** the page's theme, density or language is another one
- **THEN** every component is lowered

### Requirement: A page's own state builds the page

In the browser, a `SetState` of the page SHALL build the page's position and, of what it holds, each component it made anew
or that was marked. A component it hands back as it was SHALL NOT build.

#### Scenario: A page that keeps a child

- **WHEN** a page keeps a component in a field and changes its own state
- **THEN** the page builds and the component does not

### Requirement: A part of a screen is kept while what it is drawn from is the same

`Memo` SHALL ask its builder once for a value and hand back what it answered while the value it is given is equal to the
one before (`object.Equals`), the theme, the density and the type scale it reads are the same, and the frame does not build
every position. Its content SHALL be measured, drawn and hit where the memo stands, on every target.

#### Scenario: One value changes

- **WHEN** a screen of memos over records builds again with one record changed
- **THEN** one builder is asked, and the screen shows the new record beside the others

#### Scenario: Another instance of an equal value

- **WHEN** the screen builds again with new instances of equal records
- **THEN** no builder is asked

#### Scenario: Another theme above it

- **WHEN** a `Theme` above a memo is given another theme
- **THEN** its builder is asked again
