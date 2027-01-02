## ADDED Requirements

### Requirement: A CI artifact is kept for as long as something reads it

Every step that uploads an artifact, in a workflow or in a local action, SHALL say how many days it is kept. What one job hands to another
SHALL be kept for 3 days, and the packages and the extension of a release tag's run for 90, since a release is finished from them later. A
pull request's own run SHALL NOT upload a package that none of its jobs reads.

#### Scenario: An upload that says nothing

- **WHEN** a workflow gains an upload with no `retention-days`
- **THEN** the server suite fails, naming the file and the line

#### Scenario: A pull request is pushed

- **WHEN** a pull request's own run packs the per-OS runtime packages
- **THEN** it uploads none of them, and the merge queue's run uploads them for `pack`

#### Scenario: A release is finished by hand

- **WHEN** a tag's run stopped halfway through publishing and `publish-release.yml` is run weeks later
- **THEN** the run's `nupkgs` artifact is still there
