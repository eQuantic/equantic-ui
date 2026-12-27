## ADDED Requirements

### Requirement: The spacing scale is the theme's, beside its colours, type and shape

The theme SHALL state its spacing scale as it states its colours, its type, its shape and its elevation, and every
place the SDK printed or wrote a spacing step from a constant (the page's spacing variables, the design pages'
figures, the runtime's design system) SHALL read it from the theme it draws in.

#### Scenario: A design page prints the theme's step

- **WHEN** the design system's spacing page is drawn under the SDK's theme
- **THEN** it prints S4 as 16, read from the theme's scale and not from a constant

#### Scenario: The SDK's themes keep today's grid

- **WHEN** `PhotonTheme` and `MaterialTheme` are asked for their spacing scale
- **THEN** each answers S1 4, S2 8, S3 12, S4 16, S5 20, S6 24, S8 32, S10 40, S12 48 and S16 64
