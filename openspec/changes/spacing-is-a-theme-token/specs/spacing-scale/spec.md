## Purpose

A spacing is either a step of the theme's scale or a literal number of dp, and every target resolves a step
against the scale of the theme of the subtree it is drawn in, so a design system on another grid states its
steps once and every gap, padding, inset and offset follows it.

## ADDED Requirements

### Requirement: A spacing is a step of the theme's scale or a literal number

The vocabulary SHALL carry a spacing as a value that is either a step of the theme's spacing scale (`Space.S1`,
`S2`, `S3`, `S4`, `S5`, `S6`, `S8`, `S10`, `S12`, `S16`, and `Gutter`, which is `S4`) or a literal number of dp. A
number SHALL convert to a literal implicitly and keep meaning that number under every theme. A step SHALL NOT be a
compile-time constant: it is read at run time, so an app compiled against one theme draws in another. A step
multiplied by a number, or negated, SHALL stay that step with a factor. Two spacings SHALL NOT add: a sum is
written against the resolved numbers. A spacing SHALL NOT convert to a number without a theme.

#### Scenario: A number passed where a spacing is taken is that number

- **WHEN** C# passes `12` (an `int`) and `12.5f` to a parameter of type `Space`
- **THEN** each arrives as a literal of 12 and 12.5, as .NET's implicit conversion `int → float → Space` gives
  (measured: `Column(12)` is `Space { Step = None, Value = 12 }`)

#### Scenario: A step keeps its step through a factor

- **WHEN** C# evaluates `2 * Space.S2` and `-Space.S2`
- **THEN** the answers are `Space { Step = S2, Value = 2 }` and `Space { Step = S2, Value = -1 }`, as measured

#### Scenario: A step is not the number it resolves to under the default scale

- **WHEN** C# evaluates `Space.S4 == 16` and `default(Space) == 0`
- **THEN** the answers are `false` and `true`, as measured: a step and a literal are different values even where
  the default scale resolves them alike

#### Scenario: A step read where a number is wanted does not compile

- **WHEN** a component writes `float x = Space.S4`, `const float k = Space.S1 * 3` or `width - Space.S2`
- **THEN** the build fails with CS0029, CS0029 and CS0019 respectively, naming the line (measured)

#### Scenario: A step is not baked into the app's assembly

- **WHEN** a method returns `Space.S4` and its IL is read
- **THEN** it loads a static field (`ldsfld`), where today's constant compiles to `ldc.r4 16.0` in the caller

### Requirement: A theme states its spacing scale, and today's values are the default

A theme SHALL state the dp of each step of its spacing scale. A theme that states none SHALL resolve every step to
today's value (S1 4, S2 8, S3 12, S4 16, S5 20, S6 24, S8 32, S10 40, S12 48, S16 64). The SDK SHALL offer a scale
on a grid, every step its multiple of the grid's unit (S4 on a grid of 6 is 24). A theme built from another with a
slot laid over it SHALL answer the scale of the theme it wraps.

#### Scenario: A theme that states no scale draws as before

- **WHEN** an app's own theme implements every member it implemented before this change and nothing more
- **THEN** it compiles, and `Space.S4` resolves to 16 under it

#### Scenario: A grid of 6

- **WHEN** a theme states the scale on a grid of 6
- **THEN** `S1` resolves to 6, `S4` to 24, `S16` to 96, and the literal 12 to 12

### Requirement: The web resolves a step through a variable the theme writes

On the web, a step SHALL be written as the theme's variable for it (`var(--eq-space-s4)`, a factor as a `calc` of it),
and a literal as its px, identically by the server's lowering and the browser's. The page's root SHALL declare the
ten `--eq-space-*` from the app theme's scale. Under a subtree drawn in another theme whose scale differs from the
one in effect, the lowering SHALL declare the ten variables on the subtree's own element, adding no element; where
the scale is the one in effect it SHALL write nothing, so a page whose themes share a scale writes the same markup.

#### Scenario: The page's variables come from the theme

- **WHEN** a page is served under a theme on a grid of 6
- **THEN** the browser's computed `--eq-space-s4` on the root is `24px`, and under the SDK's own theme it is `16px`

#### Scenario: A section in another grid scopes its variables

- **WHEN** a screen draws a column with `gap: Space.S4`, and beside it the same column inside a subtree drawn in a
  theme on a grid of 6
- **THEN** the first column's computed gap is 16px and the second's is 24px, the second's variables are declared on
  its subtree's own element, and the server's markup and the browser's are byte-identical, so hydration reports no
  mismatch

#### Scenario: A state's border beside a padding that is a step

- **WHEN** a box with a padding of `new Space(SpaceStep.S4, 1)` and a border of 1 declares
  `Hover = new StyleDiff { Border = new Border(3, c) }`
- **THEN** the hover's rule writes the padding as `calc(var(--eq-space-s4) - 2px)`, on the server and in the browser, and
  the content does not move
- **AND** a side wider than the padding and the resting border together, the step read on the scale of the section the box
  is drawn in, has the rest of it drawn over the box as it has over a padding in dp

### Requirement: Photon resolves a step against the scale of the subtree it measures

Photon SHALL resolve every step when it lays a node out, against the scale of the nearest theme above the node, and
SHALL draw only resolved geometry.

#### Scenario: The same screen in two grids on Photon

- **WHEN** a screen of a `Column(gap: Space.S4, padding: EdgeInsets.All(Space.S2))` holding three 10dp boxes and a
  `Row(gap: 12)` is laid out under the SDK's theme and then under a theme on a grid of 6, the screen unchanged
- **THEN** the boxes stand 16dp apart behind an 8dp inset under the first, 24dp apart behind a 12dp inset under the
  second, and the row's gap is 12dp under both

### Requirement: An email resolves a step to its number

The email realizer SHALL write a step as the px its theme's scale resolves it to, since mail clients drop custom
properties.

#### Scenario: An email in a grid of 6

- **WHEN** a message's box has `Padding = EdgeInsets.All(Space.S4)` and the message renders under a theme on a grid
  of 6
- **THEN** the box's inline style says `padding:24px` and no `var(`
