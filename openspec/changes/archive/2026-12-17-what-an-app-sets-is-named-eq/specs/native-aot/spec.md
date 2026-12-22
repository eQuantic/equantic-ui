## MODIFIED Requirements

### Requirement: The image starts, draws and exits

The published image SHALL be run on the runner with a frame count, and the run SHALL fail unless the image exits by
itself with code 0 within the time, prints that it presented at least the frames asked for, reports a UI Automation
tree that is not empty, and reports no component contained by an error boundary and no font face not found. The run
SHALL read what the image printed, never only its exit code, and SHALL name the backend the frames were drawn through.

#### Scenario: The image draws on a runner with no GPU

- **WHEN** the image runs on a Windows runner with `--Eq:Photon:MaxFrames 120`
- **THEN** it prints `frames presented: 120` through the Reference backend, builds its accessibility tree and exits 0

#### Scenario: A process that never drew

- **WHEN** the image exits 0 without printing a frames line, or prints fewer frames than were asked for
- **THEN** the check fails

#### Scenario: A frame that contained an error

- **WHEN** the frames line says a component was contained by an error boundary
- **THEN** the check fails, though every frame was presented

#### Scenario: An executable that is not an image

- **WHEN** the executable has its managed assembly beside it
- **THEN** the check fails before it runs anything, since the publish was not Native AOT
