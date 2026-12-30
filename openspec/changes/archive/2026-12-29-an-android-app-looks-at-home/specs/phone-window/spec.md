# phone-window

## ADDED Requirements

### Requirement: What Android's bars hold is read over the app

On Android, where the app's view is under the status bar or the navigation bar, the shell SHALL have the system draw what
that bar holds dark while the host draws in light mode, and light while it draws in dark mode. It SHALL follow the mode the
host draws in, whether the system's or the one the app chose, from the first frame and at each change while the app is open.
The window's ground, which Android lays under the navigation's buttons, SHALL be the app's in that mode. Where a bar does
not cover the view, the shell SHALL say nothing of it, since its ground is the system's own.

#### Scenario: A light app on Android 16

- **WHEN** an app that follows the system runs on Android 16 in light mode
- **THEN** the clock, the icons and the navigation are dark over it

#### Scenario: The system turns dark while the app is open

- **WHEN** the system's dark mode is turned on with that app in front, and off again
- **THEN** they turn light, and dark again, and the activity is the same one

#### Scenario: Three buttons over a dark app

- **WHEN** the phone navigates with three buttons and the app draws in dark mode on Android 16
- **THEN** the buttons are light, on the app's dark ground

#### Scenario: An app that chose its mode

- **WHEN** an app fixed in dark mode runs with the system in light mode
- **THEN** they are light over it

#### Scenario: Below Android 15

- **WHEN** a light app runs on Android 14, where its view stands between the bars
- **THEN** what the bars hold is drawn as before, on the system's own ground
