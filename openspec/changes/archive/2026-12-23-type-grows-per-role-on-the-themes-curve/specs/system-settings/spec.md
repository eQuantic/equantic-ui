## MODIFIED Requirements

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

## ADDED Requirements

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
