# editor-benchmark Specification

## ADDED Requirements

### Requirement: Three editors show one document at one size

The benchmark SHALL hold one page per editor, eQuantic.UI's `CodeEditor`, Monaco and CodeMirror 6, each at a version a
lockfile or the repository pins. The three SHALL show the same generated document, in the same type, line height and
view, with the editor holding the keyboard once it is ready, and SHALL receive the document in the page the server answers.

#### Scenario: The same lines are in view

- **WHEN** the harness opens the document of 1,000 lines in the three pages
- **THEN** each draws the document's first line first, its lines are as tall as the others', and it shows as many whole lines as they do, give or take one

### Requirement: Nothing is measured until the three hold the same text

After each gesture of the run the harness SHALL read from each page the document's line count, its length, a hash of its
text, the caret and the number of carets, and SHALL end the run with a failure and measure nothing when one page's differ
from another's.

#### Scenario: A replace that misses a match

- **WHEN** one page's replace leaves a match behind
- **THEN** the run fails before any round, and names the gesture, the page and the two states that differ

#### Scenario: A gesture that agrees

- **WHEN** the three pages answer the same state after every gesture
- **THEN** the rounds run

### Requirement: A key is timed to the frame that shows it

The harness SHALL type with trusted keys and SHALL time each from the key's own timestamp to the first frame after the
editor's drawn text holds what was typed, for every editor by the same script, which SHALL not depend on which editor the
page holds. It SHALL report the median and p95, and beside them the main thread's time per key.

#### Scenario: A page that answers a frame late

- **WHEN** a page writes the character 100 ms after the key
- **THEN** the figure is 100 ms or more

#### Scenario: A key that is never shown

- **WHEN** a page does not show what was typed
- **THEN** the measurement is kept as a failure with its reason, and no figure is taken from it

### Requirement: A scroll is judged by its frames and by its holes

While a long document scrolls the harness SHALL record how long each frame took and whether the middle of the view held a
line of code, and SHALL report the frames that took longer than one refresh and the frames that showed a hole.

#### Scenario: Lines that arrive late

- **WHEN** a page draws the lines of its view two frames after a scroll reached them
- **THEN** those frames are counted as holes though each of them was on time

### Requirement: The report is the writer's, with every figure where eQuantic.UI loses

`benchmarks/editors/REPORT.md` and `REPORT.json` SHALL be written by the harness from a run's raw JSON, SHALL state each
editor's version and what was on in it, SHALL give the least figure of each row whoever has it, and SHALL hold the
placeholder in every value until a run is published. The committed files SHALL equal the writer's output for the latest
published run, or for none.

#### Scenario: No run

- **WHEN** the writer is given no run
- **THEN** every value is the placeholder

#### Scenario: A row another editor wins

- **WHEN** a published run's median for a row is least in Monaco
- **THEN** the row marks Monaco's figure, and the report counts that row among Monaco's

### Requirement: One command, and the workflow, run it

`./benchmarks/run.sh --editors` SHALL build the pages, serve them behind the benchmark's proxy, measure and write the run,
and the Benchmarks workflow SHALL run it by hand on a GitHub-hosted runner and SHALL open the pull request that publishes a
whole run, as it does for the frameworks. A run of the frameworks SHALL not run the editors' and SHALL not change their report.

#### Scenario: A quick run

- **WHEN** the command runs with `--quick`
- **THEN** every step runs with few rounds, the run is written under `benchmarks/.smoke/`, and nothing is published
