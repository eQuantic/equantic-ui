## MODIFIED Requirements

### Requirement: The dashboard's documents are held to their recorded size

Every route the dashboard sample declares SHALL have the size in bytes of its document, asked for in English, recorded
in a file of its own under `tests/eQuantic.UI.Server.Tests/Budgets/documents/`. The sample keeps the default, so each
record holds the shell's stylesheet the document carries. A change that moves a document SHALL record what it moved in a
delta of its own, `Budgets/documents/changes/<branch>.json`: `deltaBytes`, the bytes every route moved by, `routes`,
each route that moved by something else with its own bytes, and `bought`, what the bytes bought. A route's budget SHALL
be its record plus what each delta says of it. The record of a page added since the last release SHALL be the page's
whole size, and SHALL name in `holds` the changes whose deltas that size holds, its own included, which the budget and
the fold leave out. A document SHALL fail its check when it is more than 1% larger than its budget or more than 5%
smaller, and when a declared route has no record or a record names a route the sample no longer declares. A delta that
says nothing it bought, or records no bytes, SHALL fail.

`EQ_UPDATE_DOCUMENT_BUDGET=1` SHALL write the change's own delta: what each page weighs over what the commit the change
is measured from serves for it, that commit's own sample built and run. The commit SHALL be `EQ_DOCUMENT_BASE`, or the
branch's fork from `origin/main`. It SHALL NOT write a record another change wrote. It SHALL refuse on `main` or a
detached HEAD unless `EQ_BUDGET_CHANGE` names the change, and refuse a delta without `EQ_DOCUMENT_BOUGHT`. It SHALL
write the record of a page the change adds, and remove the record of a route the sample no longer declares.
`scripts/fold-document-budget.sh` SHALL add to each record every delta it does not hold, and remove the deltas and what
the records say they hold, and SHALL write nothing when one file is not a delta.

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
- **THEN** the page's record is its whole size and names the delta it holds, so its budget is what it weighs, and still is
  after a release folds that delta while the change is open

#### Scenario: Main moved with no delta

- **WHEN** `main` serves every page 3% under its record, with no delta, and two branches each add a few bytes and record them
- **THEN** each delta is the branch's own few bytes, and every page is inside its budget after both land

#### Scenario: A release folds the documents' deltas

- **WHEN** the fold runs over records of 1,000 bytes for `/` and 5,000 for `/sheet`, a delta of 743 bytes a document with
  800 for `/sheet`, a delta of 0 with -100 for `/sheet`, and a delta of 5 bytes a document
- **THEN** the records are 1,748 and 5,705, and the deltas are gone
- **AND** a page recorded at 2,743 bytes that holds the first of them is 2,748, and names none any more
