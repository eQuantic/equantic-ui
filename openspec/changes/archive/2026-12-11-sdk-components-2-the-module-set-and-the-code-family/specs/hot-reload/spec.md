## ADDED Requirements

### Requirement: A hot reload imports every SDK module under its one URL

A hot reload SHALL import each module of the runtime's set under the URL the set's hash gives it,
the same before and after the reload, so that an owner module registers its lowering once per
document. A second lowering registered for a kind SHALL still throw.

#### Scenario: A page that shows a code surface reloads

- **WHEN** the dashboard sample runs under hot reload, `/code` is open, and `CodeScreen`'s C# is
  edited and saved
- **THEN** the page reloads showing the edit, it hydrates, no error is thrown, and the code surface's
  owner module is fetched under the same URL as before the save

#### Scenario: An owner module evaluated under a second URL

- **WHEN** the code surface's owner module is evaluated a second time under another URL in one
  document
- **THEN** its registration throws, naming the kind, and the earlier strategy stays in place
