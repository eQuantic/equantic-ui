## MODIFIED Requirements

### Requirement: A test renders a component with a theme and a culture, and no browser

`eQuantic.UI.Testing` SHALL provide `ComponentTester`, which a test in an ordinary xUnit or NUnit
project constructs with a theme, a culture, a viewport width in dp, a density, a service provider
and whether the person asked for less motion, each optional, and which depends on no test framework.
Without a theme it SHALL use the SDK's (`PhotonTheme`), and without a culture the invariant one.
Without a word on motion it SHALL build with motion as written. Every build, lowering and event
handler the tester runs SHALL see the culture as both `CultureInfo.CurrentCulture` and
`CurrentUICulture`, and the tester SHALL restore the caller's cultures when it returns.

#### Scenario: A component that reads the theme renders without one being registered

- **WHEN** a test pumps a `Select` of `One` and `Two` with `One` chosen, with a `ComponentTester`
  constructed with no argument
- **THEN** the frame draws, and announces one combo box whose value is `One`

#### Scenario: The culture a test names is the one a component formats with

- **WHEN** a test pumps a component that writes `1234.5.ToString("N1")` with a tester for `pt-BR`
- **THEN** the markup reads `1.234,5`, and `CultureInfo.CurrentCulture` after the call is the one the
  test had before it

#### Scenario: A component that rests under less motion

- **WHEN** a test pumps a component that writes `context.ReducedMotion` as text, with a tester
  constructed with `reducedMotion: true` and again with none
- **THEN** the markup reads true, then false

### Requirement: A test measures a component as Photon lays it out, with no window

`eQuantic.UI.Native.Testing` SHALL provide `PhotonTester`, which a test constructs with a theme, a
culture, a viewport width and height in dp, a density, a theme mode, a type scale, a contrast level
and whether the person asked for less motion, each optional, and which depends on no test framework.
`Pump(root)` SHALL draw the first frame of the root through a `PhotonHost` with no window and no GPU,
at the settings the tester was constructed with, and `Pump()` the next one, building what a
`SetState` marked. `Root` SHALL be the page's layout and `Layers` each shown overlay layer's, in
paint order, as `MeasuredNode`s carrying the node laid out, its box in dp, the lines its text
measured (null for a node that is not text), and its children. A measurement SHALL stay what its
frame measured after the next frame is drawn.

#### Scenario: A text's lines are the ones its width allows

- **WHEN** a test pumps a column holding a sentence of twelve words, at 1280 dp and again at 160 dp
- **THEN** the sentence's node measures one line at 1280 dp and more than one at 160 dp, and its box is
  inside the viewport in both

#### Scenario: The density a test names is the one the controls are laid out at

- **WHEN** a test measures the same button with a tester at `Comfortable` and another at `Compact`
- **THEN** the button's box is shorter at `Compact`

#### Scenario: A measurement held across a frame keeps what it measured

- **WHEN** a test keeps the measurement of a counter's text from its first frame, then twice marks the
  counter with a `SetState` that changes the text's length and pumps a frame, the second of which
  reuses the first frame's nodes, as a host that recycles frames does
- **THEN** the kept measurement still reads the first frame's box and line, and the newest root reads
  the newest text

#### Scenario: The motion setting a test names is the one a component reads

- **WHEN** a test pumps a component that shows one node under less motion and another without, with a
  tester constructed with `reducedMotion: true` and again with none
- **THEN** the first frame's root holds the resting node, and the second's the moving one
