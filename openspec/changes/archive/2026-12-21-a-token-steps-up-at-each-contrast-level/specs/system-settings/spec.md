## ADDED Requirements

### Requirement: Android's contrast setting selects one of three levels

On Android 14 and later the shell SHALL state the contrast from the system's contrast, a number from
-1 to 1, as Material Components for Android selects a palette from it: `ContrastLevel.More` from 2/3,
`ContrastLevel.Medium` from 1/3, and `ContrastLevel.Standard` below it, a negative number included.
Before Android 14, where the system has no such setting, it SHALL state `ContrastLevel.Standard`. The
mapping SHALL be one function a test reaches without a device.

#### Scenario: The three settings the system offers

- **WHEN** the system's contrast is 0, 0.5 and 1
- **THEN** the shell states `Standard`, `Medium` and `More`

#### Scenario: A number between two settings

- **WHEN** the system's contrast is 0.3, 1/3, 0.6 and 2/3
- **THEN** the shell states `Standard`, `Medium`, `Medium` and `More`

#### Scenario: A number below standard

- **WHEN** the system's contrast is -1
- **THEN** the shell states `Standard`

#### Scenario: A phone set to medium contrast

- **WHEN** an app starts on an Android 14 or later device whose contrast is set to medium, and the setting is then moved to high
- **THEN** its host is built at `ContrastLevel.Medium`, and at `ContrastLevel.More` after the change
