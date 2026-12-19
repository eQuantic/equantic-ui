## MODIFIED Requirements

### Requirement: A change the activity handles reaches the host

The generated launcher activity SHALL handle a rotation, a resize (screen size, smallest screen size,
screen layout), a hardware keyboard (keyboard, keyboard hidden), the system's dark mode, a new
density and a new font scale itself, so Android does not rebuild it. A dark-mode or density change
SHALL reach the host, as light or dark (unless the app fixed one) and as the scale it rasters at,
and a new font scale SHALL reach it as the type scale its text is laid out at.

#### Scenario: Dark mode while away

- **WHEN** the Wallet sample is on its Cards tab, goes to the background, the system switches to dark
  mode and the app is opened again
- **THEN** it shows the Cards tab, in the dark theme

#### Scenario: A rotation

- **WHEN** the Wallet sample is on its Cards tab and the device turns to landscape and back
- **THEN** it shows the Cards tab

#### Scenario: The font size while away

- **WHEN** the Wallet sample is on its Cards tab, goes to the background, the system's font size is
  made larger and the app is opened again
- **THEN** it shows the Cards tab, with larger text

#### Scenario: A launcher that does not declare the font scale

- **WHEN** the same steps run against a launcher generated without the font scale among its changes
- **THEN** the app opens on its first tab, because Android built the activity again
