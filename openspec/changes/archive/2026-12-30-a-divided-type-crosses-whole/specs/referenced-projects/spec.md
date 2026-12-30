## MODIFIED Requirements

### Requirement: Two reached types of one name are refused

When a reached type of a referenced project has the name of a type the build already writes, the
app's own or another referenced project's, the build SHALL fail naming both declarations (EQ1005).
A type of a referenced project that is not reached SHALL NOT collide with anything.

#### Scenario: The app and the library both declare `Status`, and a page uses the library's

- **WHEN** a page reads a member of the referenced project's `Status` and the app declares a
  `Status` of its own
- **THEN** the build fails with EQ1005 naming the two files

#### Scenario: The app and the library each declare a type of one full name, and both are reached

- **WHEN** the app and the referenced project each declare `internal static class Guard` in the same
  namespace, a page calls the app's, and the page calls a type of the referenced project that calls
  its own
- **THEN** the build fails with EQ1005 at the referenced project's file

#### Scenario: One file of the library declares two types of one name, and a page reaches one

- **WHEN** a file of the referenced project declares a `Status` in each of two namespaces, the
  second of which reads a file, and a page builds the first
- **THEN** the build succeeds with the first as the module, and the second is not compiled

#### Scenario: The library's `Status` is never used by the browser code

- **WHEN** the app declares `Status`, the referenced project declares another, and no written
  module names the referenced project's
- **THEN** the build succeeds with the app's `Status` as the module
