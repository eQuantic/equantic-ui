# native-aot Specification

## Purpose
What it takes for a Photon app to be published as a native image with Native AOT, and what CI holds of it: the publish
itself, its trimming and AOT warnings against a baseline that may only shrink, and an image that starts, draws and
exits. One row of the platform matrix at a time; Windows is the first.

## Requirements

### Requirement: A Photon desktop app publishes with Native AOT on Windows

A Photon desktop app SHALL publish with `PublishAot=true` for `win-x64` through `eQuantic.UI.Sdk.Native`, as a
developer's app does, whether the property is set in the project or on the command line, and the publish SHALL
end in a native image with no managed assembly of the app beside it.

#### Scenario: The property on the command line

- **WHEN** `dotnet publish -r win-x64 -p:PublishAot=true` runs on `samples/PhotonDesktop` on a Windows runner
- **THEN** every project of the graph restores, including the two netstandard2.0 ones, and the publish folder holds
  `PhotonDesktop.exe` and no `PhotonDesktop.dll`

### Requirement: The publish's trimming and AOT warnings are held against a baseline that may only shrink

Every `IL2xxx` and `IL3xxx` warning of a Native AOT publish of a Photon desktop app SHALL be counted per code and per
source and compared with a baseline committed in the repository. A warning that is new, or above its entry's count,
SHALL fail the job and name its code and its source; an entry above what the publish reports SHALL fail it too; and
the baseline SHALL be regenerated only to a shorter list.

#### Scenario: A new warning

- **WHEN** a call that needs dynamic code is added to the sample and the publish reports `IL3050` for it
- **THEN** the job fails naming `IL3050` and the file, and the baseline is not changed by the failure

#### Scenario: A warning that went

- **WHEN** the baseline holds an entry the publish no longer reports
- **THEN** the job fails asking for the baseline to shrink, and regenerating it writes the shorter list

#### Scenario: A longer baseline

- **WHEN** the baseline is regenerated from a publish that reports a warning it does not hold
- **THEN** the regeneration refuses and writes nothing

#### Scenario: A log that proves nothing

- **WHEN** the publish's log never says the native compiler ran
- **THEN** the check fails, whatever the log holds, and a count of zero is not taken as a pass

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
