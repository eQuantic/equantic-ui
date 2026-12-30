# phone-window Specification

## Purpose
What a phone's window tells a Photon app: where in the app's view a touch lands, and how much of that view the
system's bars, the display's cutout and the keyboard cover, whether the view is the whole window or stands between the
bars.

## Requirements

### Requirement: A touch on Android lands where the finger is

The Android shell SHALL give the host each touch measured from the corner of the view the app is drawn in, whatever the
system stands above or beside that view in its window. It SHALL do so for every finger of a gesture, for a stylus and for
a mouse's click.

#### Scenario: A field and a button on Android 14

- **WHEN** a screen of a `SafeArea` with two fields and a row of two buttons runs on Android 14, where the view starts
  below the status bar, and the second field and then the first button are tapped at their middle
- **THEN** the second field is the one edited, and the first button runs

#### Scenario: Two fingers at once

- **WHEN** a finger is held on each of the two buttons and both lift
- **THEN** each button runs once

#### Scenario: A mouse

- **WHEN** a mouse clicks the middle of the second button on Android 14
- **THEN** the second button runs

#### Scenario: Android 15

- **WHEN** the same taps are made on Android 15, where the view is the whole window
- **THEN** they reach the same field and the same buttons

### Requirement: The safe area on Android is what covers the view

On Android, the host's safe area SHALL be how much of the app's view the system's bars and the display's cutout cover from
each side, and its view insets how much of it the keyboard covers. A side of the window the view does not reach SHALL
count nothing.

#### Scenario: A view between the bars

- **WHEN** a window 2400 pixels tall has a status bar of 128 and a navigation bar of 63, and the view stands from 128 to
  2337, as it does on Android 14
- **THEN** the safe area is empty, and a `SafeArea`'s content starts right below the status bar

#### Scenario: A view that is the whole window

- **WHEN** the view of the same window stands from 0 to 2400, as it does on Android 15
- **THEN** the safe area is 128 pixels at the top and 63 at the bottom, in dp

#### Scenario: A view that ends above the keyboard

- **WHEN** the system shortens the window's content to end where the keyboard begins
- **THEN** the view insets are empty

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
