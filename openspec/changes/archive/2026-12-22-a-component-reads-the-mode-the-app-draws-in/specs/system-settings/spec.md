## MODIFIED Requirements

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

## ADDED Requirements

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
