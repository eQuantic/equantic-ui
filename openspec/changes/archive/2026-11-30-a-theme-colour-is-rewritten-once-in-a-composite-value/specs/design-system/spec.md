## ADDED Requirements

### Requirement: A theme colour is read through its own variable

On the web, a value the realizer writes for a theme colour SHALL be read through that role's variable, with the
role's own Standard pair as the fallback, alone and inside a composite value. A value that is a role's whole value
SHALL be that role's variable before any colour is looked for inside it, and a composite value SHALL be read once, so
no colour is looked for inside a fallback the rewrite wrote. The server and the runtime SHALL write the same text.

#### Scenario: A role whose Standard pair another role shares

- **WHEN** a theme gives BorderStrong a More pair and gives Border, with no More pair, BorderStrong's Standard pair
- **THEN** BorderStrong's colour reads `var(--eq-color-border-strong, <the Standard pair>)` and Border's reads `var(--eq-color-border, <the Standard pair>)`

#### Scenario: Inside a composite value

- **WHEN** that theme's BorderStrong is written in a border, or both roles in one shadow
- **THEN** the value reads `1px solid var(--eq-color-border-strong, <the Standard pair>)`, each fallback is the role's own pair, and no variable is written inside another's fallback

#### Scenario: The two atomizers

- **WHEN** the server and the runtime atomize the same composite value under that theme
- **THEN** they write the same text and the same class, as the atomizer's shared fixture pins
