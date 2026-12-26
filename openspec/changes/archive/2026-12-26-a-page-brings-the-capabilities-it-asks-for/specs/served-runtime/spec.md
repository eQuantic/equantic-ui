## ADDED Requirements

### Requirement: The core holds no capability

The core SHALL hold no module that answers a capability, nor one that only those share. Each capability a browser has SHALL be
an entry of the runtime's set, and the manifest SHALL name the class that answers each interface.

#### Scenario: A page that asks for nothing

- **WHEN** the runtime's set is built and its metafile is read
- **THEN** the closure of `runtime.js` holds no module of `shared/devices/`, and a page that asks for no capability reaches none

#### Scenario: A page that asks for the camera

- **WHEN** an app with a page that takes `ICamera` is built
- **THEN** the page's module graph holds the camera's entry and what it reaches, and no other capability's
