# headless-screenshots Specification

## Purpose
What a picture of an app's screen shows when it is drawn with no window (`Eq:Photon:ScreenshotPath`), on the desktop
shells: the layout the window would have, and what of the window it leaves out.

## Requirements

### Requirement: A picture drawn with no window has the window's layout
The picture `Eq:Photon:ScreenshotPath` draws SHALL be laid out with the insets a window of the same `WindowChrome` tells its host: the safe area the system keeps, and the corner its controls sit in. Each desktop shell SHALL answer both from one function that its window calls too. A chrome whose title bar the system draws SHALL answer zero for both.

#### Scenario: A toolbar that is the title bar, on a Mac
- **GIVEN** an app with `WindowChrome.Unified` whose root is `SafeArea(toolbar, SafeEdges.WindowControls)`
- **WHEN** the macOS shell draws it with `--Eq:Photon:ScreenshotPath`
- **THEN** the toolbar starts 74 from the picture's left edge, after the traffic lights, and reaches its right edge

#### Scenario: A toolbar that is the title bar, on Windows
- **GIVEN** the same app
- **WHEN** the Windows shell draws it with `--Eq:Photon:ScreenshotPath`
- **THEN** the toolbar starts at the picture's left edge and ends 138 before its right one, where the three caption buttons are

#### Scenario: A screen below the strip
- **GIVEN** an app with `WindowChrome.Unified` whose root is `SafeArea(content)`
- **WHEN** a desktop shell draws it with `--Eq:Photon:ScreenshotPath`
- **THEN** the content starts below the title bar's strip, 28 on a Mac and 32 on Windows, and spans the picture's width

#### Scenario: The system's own title bar
- **GIVEN** either app with `WindowChrome.Standard`
- **WHEN** a desktop shell draws it with `--Eq:Photon:ScreenshotPath`
- **THEN** its content starts at the picture's top left corner and spans its width

### Requirement: A picture is drawn in the culture the app applied
The picture SHALL be drawn in the culture the app applied while it started, as the window is.

#### Scenario: A component applies a culture as it enters the tree
- **GIVEN** a component whose `OnMount` applies `pt-BR` and whose build reads the current UI culture
- **WHEN** a desktop shell draws it with `--Eq:Photon:ScreenshotPath`
- **THEN** the picture shows what it builds in `pt-BR`
