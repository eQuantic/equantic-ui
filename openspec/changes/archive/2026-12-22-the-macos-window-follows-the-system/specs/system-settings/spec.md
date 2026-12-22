## MODIFIED Requirements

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
