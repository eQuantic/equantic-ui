## ADDED Requirements

### Requirement: Windows tells the app what it was started with

On Windows `IDeepLinks.Launch` SHALL answer the URL among the process's arguments when the process opens its window,
and null for an app started without one, whatever arrives later. A URL that a second instance forwards while the app
runs SHALL be delivered to its subscribers and SHALL NOT become `Launch`. A process whose launch URL an instance
already showing a window takes SHALL end without telling its own relay anything.

#### Scenario: Started normally

- **WHEN** the runner starts with no URL among its arguments, and a URL then arrives through `WM_COPYDATA`
- **THEN** a subscriber hears the URL and `Launch` is null

#### Scenario: Started by a link

- **WHEN** the runner starts with `acme://first` among its arguments, and `acme://later` then arrives
- **THEN** `Launch` answers `acme://first`

#### Scenario: The running instance takes the link

- **WHEN** an instance already showing a window takes the launch URL
- **THEN** this process ends and its relay has no launch
