# native-app-lifecycle Specification

## Purpose
How a native app keeps its screen through what the platform does to its window: the surface taken
away and handed back, a rotation, a configuration change, and a swapchain rebuilt.

## Requirements

### Requirement: An Android app keeps its screen while it is away

The Android shell SHALL keep the app's host, and with it every component's state, for as long as the
activity lives. When Android takes the surface away (Home, another app in front, the screen turning
off), the shell SHALL release only what draws, and SHALL draw the same tree into the surface handed
back.

#### Scenario: Home and back

- **WHEN** the Wallet sample is on its Cards tab, Home is pressed and the app is opened again
- **THEN** it shows the Cards tab

#### Scenario: The screen turns off

- **WHEN** the Wallet sample is on its Cards tab and the screen is turned off and on again
- **THEN** it shows the Cards tab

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

### Requirement: A rotated window is drawn upright at its own size

The Vulkan swapchain SHALL be made at the size the window reports, inside the range the surface
accepts, and SHALL declare its images upright, so the compositor turns them to the panel. A present
that answers `VK_SUBOPTIMAL_KHR` SHALL count as a frame shown; one that answers
`VK_ERROR_OUT_OF_DATE_KHR` SHALL rebuild the swapchain; any other failure SHALL be an error.

#### Scenario: Turning with the app in front

- **WHEN** the Wallet sample is in front and the device turns to landscape and back
- **THEN** the app stays alive, drawn upright and filling the window in each orientation

#### Scenario: Launched sideways

- **WHEN** the Wallet sample starts while the device is already in landscape
- **THEN** it is drawn upright and fills the window

### Requirement: An iOS app runs under the scene life cycle

The iOS shell SHALL make its window in a `UIWindowSceneDelegate`, on the `UIWindowScene` the system
connects, and the app delegate SHALL own no window. The SDK SHALL declare the scene manifest, with one
scene, in the Info.plist of every iOS app it builds, so that an app built with the iOS 27 SDK launches.

#### Scenario: The manifest is in the app

- **WHEN** the Wallet sample is built for the iOS simulator
- **THEN** its Info.plist has `UIApplicationSceneManifest` with `UIApplicationSupportsMultipleScenes`
  false

#### Scenario: Built on Xcode 27, launched on iOS 27

- **WHEN** the Wallet sample is built on Xcode 27 and launched on an iOS 27 simulator with
  `Eq__Photon__MaxFrames` 60
- **THEN** it presents 60 frames

#### Scenario: No configuration error at launch

- **WHEN** the Wallet sample launches on an iOS simulator
- **THEN** UIKit logs no error about a missing scene configuration

### Requirement: An iOS app keeps its screen while it is away

The iOS shell SHALL keep the app's screen, and with it every component's state, for the life of the
process, across scenes the system disconnects and connects again. In the background the shell SHALL
present no frame, and coming back SHALL present the same tree again.

#### Scenario: Home and back

- **WHEN** the Wallet sample has its Income filter selected, Home is pressed and the app is opened
  again
- **THEN** it shows the Income filter selected, and a touch on Bills selects Bills

### Requirement: A macOS window gives back what each frame was handed

Each turn of the macOS window's event loop SHALL drain an autorelease pool of its own, so that what a
turn is handed autoreleased, the events it reads and the drawable, command buffer and render pass
descriptor of the frame it presents, is released when the turn ends. A call the Apple shell makes to
Objective-C on a thread of .NET's pool SHALL bring its own pool.

#### Scenario: A window that runs for a number of frames

- **WHEN** the desktop sample runs for 120 frames with `OBJC_DEBUG_MISSING_POOLS=YES`
- **THEN** it presents its frames, and the runtime reports, on the thread the loop runs on, no frame's
  drawable and no render pass descriptor autoreleased with no pool in place

#### Scenario: A loop without its pool

- **WHEN** the same run is made with the loop's turns outside any pool
- **THEN** every frame's drawable and render pass descriptor are reported on that thread, and the check
  in the macOS samples job fails naming how many were left behind over how many frames

#### Scenario: A run that proves nothing

- **WHEN** the run presents fewer frames than it asked for, or the runtime reports nothing at all
- **THEN** the check fails, saying which, rather than passing on a window that never ran or a runtime
  that never read the flag

### Requirement: An iOS screen follows the system's mode and contrast on every supported version

From iOS 17, the iOS shell's screen SHALL register for the light or dark mode and the contrast traits and
re-render when either changes, unless the app fixed the mode. On iOS 15 and 16 it SHALL follow them through
the trait-change callback, and from 17 that callback SHALL NOT answer as well.

#### Scenario: The appearance flips on iOS 17 or later

- **WHEN** an app runs on an iOS 27 simulator and the simulator's appearance goes from light to dark
- **THEN** the screen re-renders dark, and back to light when the appearance returns

#### Scenario: The contrast is increased

- **WHEN** the simulator's Increase Contrast setting is turned on
- **THEN** the screen re-renders with the theme's higher contrast, and back when it is turned off

#### Scenario: The registration is the path from iOS 17

- **WHEN** a build of the shell without the registration runs on the iOS 27 simulator and the appearance flips
- **THEN** the screen does not re-render
