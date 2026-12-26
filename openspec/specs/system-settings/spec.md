# system-settings Specification

## Purpose
The settings a person sets on their device, the mode, the contrast level, less motion and the text size, reach every frame an app draws, on every target, and follow the person while the app runs. One record states all four, every shell reads its platform's own answer and announcement, and a component asks only for what its behaviour needs (`context.ReducedMotion`), so a tree stays free of the mode and the contrast, which each target resolves.

## Requirements

### Requirement: One record states the person's settings, and none can be left out

The vocabulary SHALL provide `SystemSettings`, a record of the mode a frame draws in, the contrast
level, whether the person asked for less motion, and the type scale, the person's text size as their
platform states it. Every member SHALL be `required`, so code that builds one without stating all
four does not compile, and the vocabulary SHALL offer no default record and no factory that states
them for a caller. The type scale SHALL be a `TypeScale`: the factor the platform's body text grows
by at the person's text size, 1 at the platform's default, and the size the platform itself sets a
text of a given size at it, which is the size times the factor where the platform has no function of
its own. `TypeScale.Proportional(factor)` and `TypeScale.OfPlatform(factor, size)` SHALL be the two
ways to state one, `TypeScale.None` SHALL be the factor 1, and a factor that is not a finite number
above 0 SHALL be refused. Two type scales SHALL be equal when their factors are and they answer
through the same function. `PhotonHost` and `PhotonRealizer.Realize` SHALL take the record, and
neither SHALL take a mode, a contrast, a type scale or a motion setting apart from it.

#### Scenario: A shell that leaves one out

- **WHEN** a shell builds `new SystemSettings { Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, TypeScale = TypeScale.None }`
- **THEN** its build fails with CS9035, naming `ReducedMotion`

#### Scenario: A host built by hand

- **WHEN** a test builds `new PhotonHost(root, theme, new SystemSettings { Mode = ThemeMode.Dark, Contrast = ContrastLevel.More, ReducedMotion = true, TypeScale = TypeScale.Proportional(1.3f) }, 400, 300)` and draws a frame
- **THEN** every token paints its dark leg at `ContrastLevel.More`, a text of a role that grows with the factor is laid out 1.3 times its size, and a transition draws its target at once

#### Scenario: A type scale of zero

- **WHEN** code calls `TypeScale.Proportional(0)`, or `TypeScale.OfPlatform(float.NaN, size => size)`
- **THEN** each throws an `ArgumentOutOfRangeException` naming the factor

#### Scenario: A read that states the same text size again

- **WHEN** a shell reads its system twice at a font scale of 1.3 and states `TypeScale.OfPlatform(1.3f, platformSize)` both times, with the function it holds
- **THEN** the two records are equal, and the host does not want a frame

### Requirement: A host draws at its settings, and a change asks for what it needs

`PhotonHost.Settings` SHALL be what every frame resolves its tokens, grows its type and runs its
motion at. Assigning a record equal to the one it holds SHALL ask for nothing. Assigning a different
one SHALL ask for a frame. In that frame a change of the contrast SHALL build no component, a change
of the mode SHALL build again the components that read the app's mode and no other, and a change of the motion setting or the type scale SHALL build again the components
that read a value of the frame and no other.

#### Scenario: The mode changes

- **WHEN** a host that has drawn a frame is assigned its settings with the other mode
- **THEN** it wants a frame, that frame paints the other legs, and no component builds in it but one
  that read `context.AppMode`

#### Scenario: The same settings again

- **WHEN** a host that has drawn a frame is assigned a record equal to its settings
- **THEN** it does not want a frame

#### Scenario: The motion setting changes

- **WHEN** a host shows one component that reads `context.ReducedMotion` beside one that reads nothing of the frame, and is assigned its settings with `ReducedMotion` turned on
- **THEN** it wants a frame, the first component builds again and reads true, and the second does not build

### Requirement: A shell follows what the system changed, and keeps what the app chose

A Photon shell SHALL hand each fresh read of its system's settings to a `SystemSettingsFollower`,
which SHALL lay over the host's settings only the members whose value in the system changed since
the read before. The mode the host draws in SHALL be the app's choice while it has one, and the
system's otherwise: `PhotonOptions.Mode` is the choice an app starts with, and `IThemeController.Apply`
replaces it. A change of the system's mode SHALL never replace a choice. A read in which nothing
changed SHALL leave the host as it is.

#### Scenario: The app switched the mode, then the person changed their text size

- **WHEN** the system is light, the app switches to dark through `IThemeController`, and the shell then reads the system again with a type scale of 1.3
- **THEN** the host draws dark, at a type scale of 1.3

#### Scenario: The system's mode changes under an app that fixed one

- **WHEN** an app set `PhotonOptions.Mode` to light and the system goes dark
- **THEN** the host stays light, and a change of the system's contrast still reaches it

#### Scenario: A read that changed nothing

- **WHEN** the shell reads the system again and every member is what it was
- **THEN** the host does not want a frame

#### Scenario: The app chose dark, then the system went dark and light again

- **WHEN** the system is light, the app applies dark through `IThemeController`, and the system then goes dark and back to light
- **THEN** the host draws dark throughout

#### Scenario: The app hands the mode back

- **WHEN** an app that fixed or applied dark applies null while the system is light
- **THEN** the host draws light, and follows the system's next change

#### Scenario: Applied before the window exists

- **WHEN** an app applies dark before its shell has a window
- **THEN** the window's first frame is dark

#### Scenario: Applied as a component mounts

- **WHEN** a component applies dark in its `OnMount`, which runs at the end of the frame that drew it light
- **THEN** the host wants a frame, that frame is dark, and it wants no other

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
SHALL answer the contrast.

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
read that module's answer. When the answer changes, the page SHALL build again. Every color's
mode and contrast SHALL stay the browser's own to resolve from the stylesheet. The runtime SHALL keep
no copy of the contrast, and one answer for the app's mode, which only what shows the mode reads.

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

### Requirement: A shell hands the function its platform sizes type by

A Photon shell whose platform sizes a text by a function of its own SHALL state it in the type scale
it hands its host, so a style that grows by `TypeScaling.Platform` is set at the size the platform
itself would set it:

- Android: the size `TypedValue.applyDimension` answers for that many scaled pixels against the
  activity's display metrics, over the display's density, which is Android's converter from
  Android 14 and the font scale below it.
- iOS: the size `UIFontMetrics.default` scales that value to at the screen's traits.
- Windows and macOS, whose systems state a factor and no function for an app's own type: the size
  times the factor.

The factor SHALL stay what each shell stated before: Body's size at the screen's traits over Body's
size at the default text size on iOS, computed in single precision, the configuration's font scale on
Android, the text size setting on Windows, and 1 on macOS. A change of the person's text size SHALL
reach the frame as a new type scale, with no restart of the app.

#### Scenario: Android 14 at a font scale of 2

- **WHEN** an app starts on an Android 14 or later device whose font size is at its largest, and shows a text of 14dp and a text of 45dp, both `TypeScaling.Platform`
- **THEN** each is laid out at the size `TypedValue.applyDimension` answers for it on that device, which on a stock image is 26dp and 51.285713dp (measured on an API 36 emulator), and not the 28dp and 90dp twice their size would be

#### Scenario: Android below 14

- **WHEN** the same app starts on Android 13 at a font scale of 1.3
- **THEN** the 14dp text is laid out at 18.199999dp, the size times the scale, which is what the platform answers there (measured on an API 28 emulator)

#### Scenario: An iPhone at the largest accessibility size

- **WHEN** an app starts on an iOS simulator whose content size is `accessibility-extra-extra-extra-large`, and shows a text of 17dp that grows by `TypeScaling.Platform`
- **THEN** it is laid out at the size `UIFontMetrics.default` answers for 17 at that content size, which is 48 on an iPhone simulator (Body's own size there is 53)

#### Scenario: The text size changes while the app runs

- **WHEN** the font scale goes from 1 to 1.5 on Android, or the content size changes on iOS, while the app is in front
- **THEN** the next frame lays every text out at its new size, and the app's state is as it was

### Requirement: A component reads the person's text size as its frame states it

`ComponentContext.TypeScale` SHALL answer the frame's `TypeScale`: the system's on Photon,
`TypeScale.None` on the server and in an email, and in the browser `TypeScale.None` while a served
page hydrates and the browser's own answer after it. A position SHALL read it from its owner's
frame, and a frame that hands another answer SHALL build again the components that read a value of
the frame. A size a component computes from a style SHALL come from `TypeStyle.ScaledSize` or
`ScaledLineHeight` at that type scale, so it is the size the text is drawn at.
A tree a `VisualNodeComponent` draws at a type scale its host stated SHALL be built at that scale on
the server and in the browser, with a theme of its own or without one, and a stated factor of 1 SHALL
be read as none stated, since its text follows the size around it.

#### Scenario: A component that computes a line's height

- **WHEN** a `CodeBlock` stands in a frame whose type scale is 1.5, on Photon and in a browser whose default font size is 24px
- **THEN** each of its rows is as tall as its code text's line box at that text size, and a click on a line's lower half places the caret on that line

#### Scenario: A component that asks for the factor

- **WHEN** a component reads `context.TypeScale.Factor` in a frame built at a type scale of 1.3
- **THEN** it reads 1.3, on Photon, and in the browser once the page settled at a default font size of 20.8px

#### Scenario: The server

- **WHEN** the server renders a page whose component writes `context.TypeScale.Factor` as text
- **THEN** the markup reads 1, whatever the browser that asked for it is set to

#### Scenario: A bridge that states a text size and no theme

- **WHEN** a page draws `new VisualNodeComponent(codeBlock, typeScale: TypeScale.Proportional(1.25f))` and hydrates
- **THEN** its text and its rows are both at 1.25, as the server wrote them

### Requirement: The browser's text size is read once, and followed

The runtime SHALL read the person's text size in one module, as the length `var(--eq-rem)` computes
to on the page over 16px, and SHALL follow it while the page is open, with no timer. Every
component's context SHALL read that module's answer. The page SHALL hydrate at a type scale of 1, as
the server built it, and SHALL then settle to the browser's answer in one render when the two
differ, and render again whenever the answer changes. The type itself SHALL need none of this: a
page whose script never runs SHALL still set every text at the person's size.

#### Scenario: A browser set to a larger font

- **WHEN** a page is served to a browser whose default font size is 24px, and hydrates
- **THEN** hydration finds no subtree that diverges, and after it a component that reads `context.typeScale.factor` reads 1.5

#### Scenario: The font size changes while the page is open

- **WHEN** the root's font size goes from 16px to 21px while a page is open
- **THEN** the page renders again, and its components read a factor of 1.3125

#### Scenario: A second read in the runtime's source

- **WHEN** a file of the runtime other than the frame's module reads the root's font size or the `--eq-rem` property
- **THEN** the guard that reads the runtime's source fails, naming the file

#### Scenario: No script

- **WHEN** a served page is opened with scripting off, in a browser whose default font size is 24px
- **THEN** a Body text under Photon's theme computes to 25.5px

### Requirement: A component asks which mode the app draws in

`ComponentContext.AppMode` SHALL answer the mode the app draws in: the one the app chose, or the
system's when it chose none. It SHALL answer for the app wherever the component stands, so a part of the
tree that states a mode of its own SHALL NOT change the answer. Reading it SHALL register the
component's position apart from the readers of the frame's other values, and a frame that hands another
mode SHALL build again those positions and no other. A context a realizer makes for a subtree SHALL
answer what the context it stands in answers. A context made with no host behind it, and an email's,
SHALL answer light.

#### Scenario: A switch in a window the system draws dark

- **WHEN** an app that chose no mode opens on a system in dark mode, and its switch builds from `context.AppMode`
- **THEN** the switch marks dark in the window's first frame

#### Scenario: The system changes the mode while the app runs

- **WHEN** a page shows a component that reads `context.AppMode`, one that reads `context.Theme` and one that reads neither, and the system goes dark
- **THEN** the first builds once and reads dark, and neither of the others builds, on the web and on Photon

#### Scenario: Another part of the app changes it

- **WHEN** a component other than the switch applies dark through `IThemeController`
- **THEN** the switch builds again and marks dark

#### Scenario: Nothing reads it

- **WHEN** the mode changes on a page where no component reads `context.AppMode`
- **THEN** the page builds and lowers nothing

### Requirement: The app chooses its mode, and null follows the system

`IThemeController` SHALL have one member, `Apply(ThemeMode? mode)`. A mode SHALL be the app's choice until
the app applies another, on every target, whatever the system does meanwhile. Null SHALL end the choice, so
the app draws in the system's mode and follows it. The controller SHALL answer no mode.

#### Scenario: A choice in the browser outlives the system's change

- **WHEN** a page applies dark, and `prefers-color-scheme` then reports dark and light again
- **THEN** the page stays dark, its themed images included, and a component that reads `context.AppMode` reads dark

#### Scenario: Null in the browser, over a mode the app declared

- **WHEN** a page whose app declared dark applies null under a system in light mode, and the system then goes dark
- **THEN** its colors, its themed images and `context.AppMode` are light, and then dark

#### Scenario: Null is remembered

- **WHEN** a visitor's page applied null, its app declares dark, and the visitor loads another page
- **THEN** the server draws that page to follow the system

### Requirement: The server answers the mode from one place

The mode a served page paints in and the mode its components read SHALL come from one answer per request: the
visitor's remembered choice, under the cookie name the app gave it, and only when the app remembers one;
else the mode the app declared, for the request when it declared a function of the request; else none,
which the page's colors follow the system by and `context.AppMode` reads as light. A function that throws SHALL
be reported to the app's log and SHALL count as none declared, so it never costs the app a page.

#### Scenario: A renamed cookie

- **WHEN** an app names its theme cookie `acme-theme` and a request carries `acme-theme=dark`
- **THEN** the page's `color-scheme` is dark and its components read dark

#### Scenario: An app that remembers nothing

- **WHEN** an app turned the theme cookie off and a request carries an old `eq-theme=dark`
- **THEN** the page follows the mode the app declared, or the system

#### Scenario: The mode a request asks for

- **WHEN** an app declares `UseInitialThemeMode(http => ModeOf(http.User))` and the request's person keeps dark
- **THEN** the page's `color-scheme` is dark and its components read dark

#### Scenario: The app's function throws

- **WHEN** that function throws because the store it reads is down
- **THEN** every page is served, the app's error page included, following the system or the visitor's remembered choice, and the app's log is told once for each request

### Requirement: A color is never chosen by the mode

The component libraries the SDK ships SHALL NOT read `ComponentContext.AppMode`: a color is a token that
carries its legs, and each target resolves it where it paints. A test SHALL read their source and fail on a
read, naming the file and the line.

#### Scenario: A component of the SDK that reads the mode

- **WHEN** a component of a library the SDK ships reads `context.AppMode`
- **THEN** the guard fails, naming its file and line
