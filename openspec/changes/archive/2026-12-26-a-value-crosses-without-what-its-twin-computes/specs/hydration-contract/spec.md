## ADDED Requirements

### Requirement: A value crosses without what its twin computes

Where the browser rebuilds a value on the twin eqc wrote for its type, the server SHALL leave out of what it writes the
members that twin answers from a getter of its own and has no setter for, in a page's state, in a Server Action's
result and in a topic's payload alike. A member the value was given SHALL cross, whatever its accessors: one with a
setter, one handed to a constructor, one that shapes a `field` of its own, and one a record's positional parameter
names.

#### Scenario: A total each row computes

- **WHEN** a page holds a `List<GridRow>` in a field, where `GridRow` stores `Qty` and `Price` and declares
  `public int Total => Qty * Price`
- **THEN** the served page's state holds no `total`, and the browser's rows answer `Total` as the server's do

#### Scenario: A member handed to the constructor

- **WHEN** a record's get-only member answers a field its constructor was handed by the member's name
- **THEN** the member crosses, and the browser's value answers it

#### Scenario: An action's result

- **WHEN** a Server Action answers a `GridRow`
- **THEN** its response holds no `total`, and the page reads the total from the row it received

#### Scenario: A server with no list

- **WHEN** the web root holds no `_equantic/derived-members.json`
- **THEN** every public member crosses

### Requirement: A value held in any of these positions crosses whole

Whatever the browser makes of it, the server SHALL write every public member of a value, and of what the value holds, in
each of these positions: under a declared `object` or an interface, inside a class or a package's type, in a shape the
browser holds as no class of its own, where the value's own type is not the one declared, and in a member a generic
component declares by a type parameter of its own. A member the app keeps from the wire SHALL stay out of it whichever way the value is written.

#### Scenario: The same record in a plain class

- **WHEN** a page holds a `List<GridRow>` in one field and a class whose member is a `GridRow` in another
- **THEN** the list's rows cross without `total`, the class's row crosses with it, and the page reads the same total from
  both

#### Scenario: Held as object

- **WHEN** a page's field declared `object` holds a `GridRow`
- **THEN** the row crosses with its `total`

#### Scenario: A derived record in a field of its base

- **WHEN** a page's field declared `Shape` holds a `Circle`, a record derived from it that computes `Area`
- **THEN** `area` crosses

#### Scenario: A row held by a generic component

- **WHEN** a page composes a `Feed<GridRow>`, whose loaded field is declared `T`
- **THEN** the row crosses with its `total`, which the component reads in the browser

#### Scenario: A member the app hides

- **WHEN** a modifier on the wire's options leaves a record's `Notes` out, and a Server Action answers that record
- **THEN** its response holds no `notes`

### Requirement: A derived twin reads its base's members back as their types

Where the browser rebuilds a value of a derived type, every member the value holds SHALL be read back as the type C#
declares it with, whichever type of the hierarchy declares it, and with the arguments the derived type gives a generic
base.

#### Scenario: A long and a decimal on the base

- **WHEN** `Priced(decimal Discount)` derives from `Entry(long Id, decimal Price)`, and a Server Action answers a `Priced`
- **THEN** the page adds one to its `Id` as a number, as the server does

#### Scenario: A generic base

- **WHEN** `LongBox` derives from `Boxed<long>`, whose member is declared `T`
- **THEN** a `LongBox`'s member is read back as a `long`

#### Scenario: A derived record that adds nothing to read back

- **WHEN** a derived record declares only members the wire carries as they are
- **THEN** its base's members are still read back as their types
