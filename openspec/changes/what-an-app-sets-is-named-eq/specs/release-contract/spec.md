## MODIFIED Requirements

### Requirement: The developer surface keeps its contract lines at a stable version

When the version carries no prerelease label, a line of `developer-surface.baseline.txt` that is not
the native SDK's, the native template's or the `Eq:Photon` section's SHALL NOT leave the baseline, and
`EQ_UPDATE_DEVELOPER_SURFACE=1` SHALL refuse to drop it. While the version carries a prerelease label,
the regeneration SHALL write what it finds.

#### Scenario: A property of the web SDK goes at a stable version

- **WHEN** the version is `1.1.0` and an `Eq…` property the web SDK reads is removed
- **THEN** `DeveloperSurfaceContractTests` fails, and the regeneration refuses to drop the line

#### Scenario: A property of the native SDK goes at a stable version

- **WHEN** the version is `1.1.0` and a property the native SDK reads is removed
- **THEN** the regeneration drops the line, since the native track is experimental
