# Spec Delta

## ADDED Requirements

### Requirement: One concept is written once

The repository SHALL hold a guard, `NoRepeatedCodeTests` in `tests/eQuantic.UI.Web.Tests/Coverage/Repetition`, that
reads the runtime's hand-written TypeScript (never a spec, a fixture, a `*.generated.ts` file or `shared/components/`,
which the transpiler writes) and the C# source the transpiled twins are written from, and finds every window of six
consecutive lines of code that is written in two places. A blank line, a comment, an `import` and a `using` directive
SHALL NOT be lines of code, and a name the file declares as a local, a parameter or a catch binding SHALL be compared by
where it first appears in the window, never by its spelling. Nothing else SHALL be normalized.

The pairs of files that share windows, with the count of windows each, SHALL be a baseline,
`repeated-code.baseline.txt`, that may only SHRINK:

- a pair that is not in the baseline, or that shares more windows than the baseline records, SHALL fail the guard,
  naming both places by file and line;
- a pair that shares fewer SHALL fail it too, until the baseline is regenerated with
  `EQ_UPDATE_REPEATED_CODE_BASELINE=1`, which SHALL write a removal and refuse a pair that is new or has grown;
- an entry SHALL carry its reason, `not looked at yet` where nobody has decided whether the two are one concept.

The guard SHALL run in the test group of `Web.Tests`, which every leg of CI runs whole.

#### Scenario: A block of six lines is copied into another file

- **WHEN** a change copies six consecutive lines of code from one file into another, comments and blank lines between
  them aside, and the pair is not in the baseline
- **THEN** the guard fails, naming `first-file:first-line-last-line` and `second-file:first-line-last-line`

#### Scenario: A copy is renamed

- **WHEN** the copied block renames its locals and its parameters
- **THEN** the guard still finds it

#### Scenario: A listed pair grows

- **WHEN** a pair the baseline lists shares one window more than its count
- **THEN** the guard fails with the count it had and the count it has

#### Scenario: A listed pair is made one implementation

- **WHEN** a change removes the repetition of a listed pair
- **THEN** the guard fails until the baseline is regenerated, and the regenerated diff is that pair's line gone or its
  count lower

#### Scenario: The regenerator is asked to write a copy

- **WHEN** `EQ_UPDATE_REPEATED_CODE_BASELINE=1` is set and a pair is new or has grown
- **THEN** the run fails and the baseline is left as it was

#### Scenario: Five lines are not a window

- **WHEN** two files share five consecutive lines of code and no sixth
- **THEN** the guard finds nothing
