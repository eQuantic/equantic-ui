# system-settings Specification

## Purpose
The settings a person sets on their device, the mode, the contrast level, less motion and the text size, reach every frame an app draws, on every target, and follow the person while the app runs. One record states all four, every shell reads its platform's own answer and announcement, and a component asks only for what its behaviour needs (`context.ReducedMotion`), so a tree stays free of the mode and the contrast, which each target resolves.

## Requirements

### Requirement: One record states the person's settings, and none can be left out

The vocabulary SHALL provide `SystemSettings`, a record of the mode a frame draws in, the contrast
level, whether the person asked for less motion, and the type scale, the factor the platform's body
text grows by at the person's text size, 1 at the platform's default. Every member SHALL be
`required`, so code that builds one without stating all four does not compile, and the vocabulary
SHALL offer no default record and no factory that states them for a caller. A type scale that is not
a finite number above 0 SHALL be refused. `PhotonHost` and `PhotonRealizer.Realize` SHALL take the record, and
neither SHALL take a mode, a contrast, a type scale or a motion setting apart from it.

#### Scenario: A shell that leaves one out

- **WHEN** a shell builds `new SystemSettings { Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, TypeScale = 1 }`
- **THEN** its build fails with CS9035, naming `ReducedMotion`

#### Scenario: A host built by hand

- **WHEN** a test builds `new PhotonHost(root, theme, new SystemSettings { Mode = ThemeMode.Dark, Contrast = ContrastLevel.More, ReducedMotion = true, TypeScale = 1.3f }, 400, 300)` and draws a frame
- **THEN** every token paints its dark leg at `ContrastLevel.More`, a text of a role whose ceiling allows it is laid out 1.3 times its size, and a transition draws its target at once

#### Scenario: A type scale of zero

- **WHEN** code builds a `SystemSettings` whose `TypeScale` is 0
- **THEN** it throws an `ArgumentOutOfRangeException` naming the member

### Requirement: A host draws at its settings, and a change asks for what it needs

`PhotonHost.Settings` SHALL be what every frame resolves its tokens, grows its type and runs its
motion at. Assigning a record equal to the one it holds SHALL ask for nothing. Assigning a different
one SHALL ask for a frame. In that frame a change of the mode or the contrast SHALL build no
component, and a change of the motion setting or the type scale SHALL build again the components
that read a value of the frame and no other.

#### Scenario: The mode changes

- **WHEN** a host that has drawn a frame is assigned its settings with the other mode
- **THEN** it wants a frame, that frame paints the other legs, and no component builds in it

#### Scenario: The same settings again

- **WHEN** a host that has drawn a frame is assigned a record equal to its settings
- **THEN** it does not want a frame

#### Scenario: The motion setting changes

- **WHEN** a host shows one component that reads `context.ReducedMotion` beside one that reads nothing of the frame, and is assigned its settings with `ReducedMotion` turned on
- **THEN** it wants a frame, the first component builds again and reads true, and the second does not build

### Requirement: A shell follows what the system changed, and keeps what the app chose

A Photon shell SHALL hand each fresh read of its system's settings to a `SystemSettingsFollower`,
which SHALL lay over the host's settings only the members whose value in the system changed since
the read before. It SHALL never lay the system's mode over a mode the app fixed. A read in which
nothing changed SHALL leave the host as it is.

#### Scenario: The app switched the mode, then the person changed their text size

- **WHEN** the system is light, the app switches to dark through `IThemeController`, and the shell then reads the system again with a type scale of 1.3
- **THEN** the host draws dark, at a type scale of 1.3

#### Scenario: The system's mode changes under an app that fixed one

- **WHEN** an app set `PhotonOptions.Mode` to light and the system goes dark
- **THEN** the host stays light, and a change of the system's contrast still reaches it

#### Scenario: A read that changed nothing

- **WHEN** the shell reads the system again and every member is what it was
- **THEN** the host does not want a frame

### Requirement: Every shell states all four settings from its platform when it starts

Each Photon shell SHALL build its host's settings from its platform, with nothing stated by the app
but a mode it fixed:

- iOS: the mode and the contrast from the screen's traits, less motion from Reduce Motion, and the
  type scale as Body's size at the screen's traits over Body's size at the default text size, both
  asked of the platform.
- Android: the mode from the configuration's night mode, the contrast from the system's contrast
  level from Android 14, less motion as the animators being disabled system-wide, and the type scale
  from the configuration's font scale.
- Windows: the mode from the system's app mode, the contrast from the high contrast feature, less
  motion as client-area animations being off, and the type scale from the system's text size
  setting.
- macOS: the mode from the app's effective appearance, the contrast from Increase Contrast, less
  motion from Reduce Motion, and a type scale of 1. macOS has a Text size setting, which applies to
  the apps System Settings lists and to the system's own surfaces, and it offers an app no public
  read of it and no announcement of its change: the shell reads no private preference in its place.

A tool that draws a host with no person's system behind it (the app icon's rasterizer, the design
host) SHALL state all four itself.

#### Scenario: A phone at a large text size

- **WHEN** an app starts on an iOS simulator whose content size is `accessibility-large`
- **THEN** its Body text is laid out larger than at `large`, by the ratio of the platform's two Body sizes, up to the role's ceiling

#### Scenario: Remove animations on Android

- **WHEN** an app starts on an Android device whose "Remove animations" setting is on
- **THEN** a component that reads `context.ReducedMotion` reads true on its first build, and a presence is drawn settled

#### Scenario: Windows with client-area animations off and a contrast theme on

- **WHEN** an app starts on Windows with animation effects turned off and a contrast theme chosen
- **THEN** its first frame is drawn with less motion and at `ContrastLevel.More`

#### Scenario: A Mac with Reduce Motion on

- **WHEN** an app starts on a Mac whose Reduce Motion setting is on
- **THEN** a component that reads `context.ReducedMotion` reads true on its first build

#### Scenario: A Mac at a larger text size

- **WHEN** an app starts on a Mac whose Text size setting is moved to its largest
- **THEN** its host's settings read a type scale of 1, and its Body text is laid out at the size the theme gives it

### Requirement: A shell follows each setting its platform announces while the app runs

While its app runs, every Photon shell SHALL read its system's settings again when the platform
announces a change, and the change SHALL reach the frame with no restart of the app and no loss of
its state:

- iOS: the mode, the contrast and the text size through one registration for the three traits from
  iOS 17 and through the trait-change callback below it, and Reduce Motion through its status
  notification.
- Android: the mode and the font scale as configuration changes, the contrast through its change
  listener, and the animators' switch through the duration-scale listener from Android 13, through an
  observer of the animator duration scale below it, and again whenever the activity resumes.
- Windows: all four whenever the system says a setting or the theme changed.
- macOS: all four whenever the window's content view is told its effective appearance changed, and
  whenever the workspace posts that its accessibility display options changed, observed on the
  workspace's own notification center and delivered on the main thread. A window that is closed
  observes nothing.

#### Scenario: Reduce Motion is turned on while an iOS app shows a clock

- **WHEN** the Wallet sample shows a screen that reads `context.ReducedMotion`, and Reduce Motion is turned on in the simulator's Settings
- **THEN** that screen builds again and reads true, and the app's other state is as it was

#### Scenario: The content size changes on an iOS simulator

- **WHEN** `xcrun simctl ui <device> content_size accessibility-large` runs while the app is in front
- **THEN** the screen is laid out again with larger text, with no relaunch

#### Scenario: Remove animations is turned on while an Android app runs

- **WHEN** the system's animator duration scale goes to 0 while the app is in front
- **THEN** the host's settings read less motion, and the components that read it build again

#### Scenario: Animation effects are turned off while a Windows app runs

- **WHEN** client-area animations are turned off through the system, which broadcasts the change, while a window shows a component that reads `context.ReducedMotion`
- **THEN** that component builds again and reads true, and it reads false again when they are turned back on

#### Scenario: A contrast theme is chosen while a Windows app runs

- **WHEN** the high contrast feature turns on while the window is open
- **THEN** the next frame paints at `ContrastLevel.More`

#### Scenario: The app's effective appearance turns dark while a Mac window is open

- **WHEN** a macOS window that follows the system's mode is open in light mode, and the application's effective appearance becomes dark
- **THEN** the host's settings read `ThemeMode.Dark`, the host asks for a frame, and no component builds again

#### Scenario: The workspace announces a change of its display options while a Mac window is open

- **WHEN** a macOS window shows a component that reads `context.ReducedMotion`, the system's read now answers less motion, and `NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification` is posted on the workspace's notification center
- **THEN** that component builds again and reads true, on the main thread, and the app's other state is as it was

#### Scenario: The same notification on the default notification center

- **WHEN** `NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification` is posted on the default notification center while a macOS window is open
- **THEN** the host's settings are as they were, and nothing is read again

#### Scenario: A Mac app that fixed its mode

- **WHEN** a macOS window whose app fixed `ThemeMode.Light` is open, and the application's effective appearance becomes dark
- **THEN** the host's settings still read `ThemeMode.Light`

#### Scenario: A person switches the settings while a Mac app runs

- **WHEN** a person switches Appearance, Increase Contrast and Reduce Motion in System Settings while `samples/PhotonDesktop` runs
- **THEN** the window writes one `the system's settings reached the host` line for each, naming the setting's new value, and the app keeps its screen and state

### Requirement: A component asks whether the person wants less motion

`ComponentContext.ReducedMotion` SHALL answer whether the person asked their system for less motion:
the system's setting on Photon, false on the server, and in the browser false while a served page
hydrates and the browser's own answer after it. A position SHALL read it from its owner's frame, and
a frame that hands another answer SHALL build again the components that read a value of the frame.
A context a realizer makes for a subtree SHALL answer what the context it stands in answers. A
context made with no host behind it, and an email's, SHALL answer false. No member of the context
SHALL answer the mode or the contrast.

#### Scenario: A screen that advances on a clock

- **WHEN** the dashboard sample's clock screen is shown with less motion asked for, on the web and on Photon
- **THEN** it shows its resting step and stays on it, and it advances again when the setting is turned off

#### Scenario: A component under a Theme

- **WHEN** a component that reads `context.ReducedMotion` stands under a `Theme` and under an `InFlow`, in a frame built with less motion
- **THEN** it reads true in both places, on the web and on Photon

#### Scenario: The server

- **WHEN** the server renders a page whose component writes `context.ReducedMotion` as text
- **THEN** the markup reads false, whatever the browser that asked for it prefers

### Requirement: The browser is asked for less motion once

The runtime SHALL ask the browser whether the person prefers reduced motion in one module, once,
and SHALL follow that query's change event. Everything of the runtime that rests under the setting
(a carried item's lean, an animated value, a table's glides) and every component's context SHALL
read that module's answer. When the answer changes, the page SHALL build again. The mode and the
contrast SHALL stay the browser's own to resolve from the stylesheet, and the runtime SHALL keep no
copy of either.

#### Scenario: The setting changes while a page is open

- **WHEN** the media query's change event reports that reduced motion is now preferred
- **THEN** the page renders again, a component that reads `context.reducedMotion` reads true, and an animated value draws its target at once

#### Scenario: One question

- **WHEN** a page mounts a table that glides, an animated builder and a sortable list, and a row is carried
- **THEN** the browser was asked for the media query once

#### Scenario: A second read in the runtime's source

- **WHEN** a file of the runtime other than the frame's module names the reduced motion media query
- **THEN** the guard that reads the runtime's source fails, naming the file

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
