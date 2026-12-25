## MODIFIED Requirements

### Requirement: The SDK's configuration lives under one root, Eq

Every configuration section the SDK binds SHALL be a child of the root `Eq`: `Eq:ServerActions`,
`Eq:FrameHost`, `Eq:ServerEvents`, `Eq:Uploads`, `Eq:ContentSecurityPolicy`, `Eq:UI`, `Eq:ThemeCookie`, `Eq:Gtm`,
`Eq:Images` and `Eq:Photon`, and every section a later change binds SHALL be one too. A key is matched as the
configuration system matches every key, without regard to case.

#### Scenario: A limit from the environment

- **WHEN** a web app's environment holds `Eq__ServerActions__MaxRequestBodySize=42`
- **THEN** the Server Action endpoint's options read a `MaxRequestBodySize` of 42

#### Scenario: A Photon setting from the command line

- **WHEN** a Photon app starts with `--Eq:Photon:MaxFrames 120`
- **THEN** it presents 120 frames and exits
