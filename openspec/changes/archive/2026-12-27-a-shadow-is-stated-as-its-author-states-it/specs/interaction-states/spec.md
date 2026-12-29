## RENAMED Requirements

- FROM: `### Requirement: A state's custom shadows glide on Photon`
- TO: `### Requirement: A change of a box's shadows glides layer by layer`

## MODIFIED Requirements

### Requirement: A state's shadow list composes the way the base's does

While a state is active, the box's shadow list SHALL be the state's own shadows (or the base's), then the list of
the state's elevation (or of the base's), so a state that changes one keeps the other. The web's `box-shadow` writes that
list's outer shadows before its inner ones, which CSS paints apart.

#### Scenario: A hover that deepens the elevation of a glowing card

- **WHEN** a box with a glow and an inner highlight in its `Shadows` declares `Hover = new StyleDiff { Elevation = 3 }`
- **THEN** the web's `:hover` `box-shadow` lists the glow, the layers of level 3 and the inner highlight, where a
  state that wrote its level alone would drop the other two

#### Scenario: A hover that replaces the box's own shadows

- **WHEN** a box at elevation 2 with a glow declares `Hover = new StyleDiff { Shadows = [larger] }`
- **THEN** both targets draw the larger glow over level 2's layers

#### Scenario: A hover that drops the shadow

- **WHEN** a box whose only shadow is elevation 2 declares `Hover = new StyleDiff { Elevation = 0 }`
- **THEN** the web's `:hover` writes no layer of its own, so the base's shadow does not show through

### Requirement: A shadow with no geometry is not drawn

A shadow whose two offsets, blur and spread are all zero SHALL draw nothing on either target, inner or outer. The
web SHALL leave it out of the `box-shadow` list, on both of its producers, except where it stands for a layer
another of the box's states has, as the blank layer that state glides from.

#### Scenario: A list with a zero shadow in it

- **WHEN** a box declares `Shadows = [new ShadowSpec(0, 0, 0, 0, c), new ShadowSpec(0, 2, 4, 0, c)]`
- **THEN** the web's `box-shadow` lists the second shadow alone, and Photon draws one shadow

### Requirement: The focus ring keeps the box's shadows

The focus ring SHALL be drawn beside a focused control's own shadows, inner and outer, and its elevation's, on both
targets, over all of them, and a simulated focus SHALL draw it as a real one does.

#### Scenario: A raised button takes focus on the web

- **WHEN** a `Pressable` over a box at elevation 2 takes keyboard focus
- **THEN** the box's computed `box-shadow` lists the 2dp Surface gap, the 2dp focus ring and the level's layers

### Requirement: A change of a box's shadows glides layer by layer

A box with a `Transition` over the shadow channel SHALL glide its shadow list between states on both targets,
layer by layer within each kind: the n-th outer layer to the n-th outer layer and the n-th inner to the n-th inner,
each its offsets, blur, spread and colour, and a layer with no counterpart from or to a transparent one of no
size. A change of elevation SHALL glide every layer of the level the same way.

#### Scenario: A glow that deepens on hover

- **WHEN** a box with `Transition = new TransitionSpec(StyleChannels.Shadow, 100)` and a shadow of its own is
  hovered and its hover replaces that shadow with a larger one
- **THEN** the frame 50ms later draws a shadow between the two, on Photon, and the computed `box-shadow` halfway
  holds one, in a browser

#### Scenario: A level that rises under a two-layer theme

- **WHEN** a card under `MaterialTheme` glides from elevation 1 to elevation 3
- **THEN** halfway its ambient layer and its key layer are each between their two values, on both targets

#### Scenario: A state that adds an outer layer to a box with an inner one

- **WHEN** a box whose `Shadows` hold one outer and one inner shadow is hovered and its hover holds two outer
  shadows and the same inner one
- **THEN** halfway the second outer layer is at half its size and alpha and the inner one is unchanged, in a
  browser and on Photon, where a list written as it stands would jump to its end
