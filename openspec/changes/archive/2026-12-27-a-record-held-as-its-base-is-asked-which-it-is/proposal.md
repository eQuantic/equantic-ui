# A record held as its base is asked which it is

## Why

A record the server hands over in a member declared as the record it derives from reaches the browser as the base: its map names
the declared record, so `shape.Area()` answers the base's, `shape is Circle` is false, and its text and equality are the base's
(#3179). A class in the same place has failed the build with EQ2021 since #2922. Nothing said so of a record.

## What Changes

- EQ2021 refuses a prefetch that gives a member a record that may be of one below the record it is held as, and a Server Action
  that answers with one, where what the browser runs depends on which it is: a member one below overrides, a test, a cast, a loop or an
  `OfType` that names one, `GetType()`, its text and its equality.
- What C# writes for a record is counted as an override (`ToString`, `Equals`, `GetHashCode`), and its `==` and `!=` as a
  comparison, a test for null apart. Both are followed into what a record or a tuple holds, whose text and equality are its members'.
- A call that compares keys (`OrderBy(line => line.Name)`, `GroupBy`, `ToDictionary`, `Max` with a selector) or is handed the
  comparison compares no item, for a class too.
- **BREAKING** for a page that compiled and drew the base's answer: declare the record it is.

## Capabilities

### Modified Capabilities

- `hydration-contract`: a requirement for a record held as the one it derives from.

## Impact

`OwnState`, `BrowserCode` (`eQuantic.UI.Compiler`). No change to what is written for a page that builds.
