## MODIFIED Requirements

### Requirement: The dashboard's documents are held to their recorded size

Every route the dashboard sample declares SHALL have the size in bytes of its document, asked for in English, recorded
in a file of its own under `tests/eQuantic.UI.Server.Tests/Budgets/documents/`. The sample keeps the default, so each
record holds the shell's stylesheet the document carries. A change that moves a document SHALL record what it moved in a
delta of its own, `Budgets/documents/changes/<branch>.json`: `deltaBytes`, the bytes every route moved by, `routes`, each
route that moved by something else with its own bytes, and `bought`, what the bytes bought. A route's budget SHALL be its
record plus what each delta says of it. A document SHALL fail its check when it is more than 1% larger than its budget
or more than 5% smaller, and when a declared route has no record or a record names a route the sample no longer
declares. A delta that says nothing it bought, or records no bytes, SHALL fail.

`EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write the change's own delta, measured against the records and every other change's
delta, and SHALL NOT write a record that exists. It SHALL refuse on `main` or a detached HEAD unless `EQ_BUDGET_CHANGE`
names the change, and refuse a delta without `EQ_DOCUMENT_BOUGHT`. It SHALL write the record of a route that has none,
less what every delta says of it, and remove the record of a route the sample no longer declares.
`scripts/fold-document-budget.sh` SHALL add every delta to the records and remove the deltas, and SHALL write nothing
when one file is not a delta.

#### Scenario: A page grows

- **WHEN** a change grows what every document carries, the shell's stylesheet included
- **THEN** every route's check fails, naming its bytes and its budget, until the change records its delta, which says the
  bytes once and writes no record

#### Scenario: Two changes grow every document

- **WHEN** two branches each grow what every document carries, and each records its delta
- **THEN** they merge with no conflict in either order, and each route's budget is its record and both deltas

#### Scenario: A document grows past its deltas

- **WHEN** a document is more than 1% over its record and every delta
- **THEN** its check fails, naming its bytes, its budget and its record

#### Scenario: A page is added while another change grows the shell

- **WHEN** a change adds a page and records it, with a delta of 40 bytes a document already on `main`
- **THEN** the page's record is its size less those 40 bytes, so its budget is what it weighs

#### Scenario: A release folds the documents' deltas

- **WHEN** the fold runs over records of 1,000 bytes for `/` and 5,000 for `/sheet`, a delta of 743 bytes a document with
  800 for `/sheet`, and a delta of 0 with -100 for `/sheet`
- **THEN** the records are 1,743 and 5,700, and the deltas are gone
