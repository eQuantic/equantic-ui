## ADDED Requirements

### Requirement: A layer that opens with a motion takes the focus as it opens

An `Overlay` with a `motion` SHALL be visible, and take the focus, from the frame it opens in, while it fades in, as one
with no motion does. It SHALL be hidden only once it has faded out. This holds under Reduce Motion, and in a tab whose
frames do not come.

#### Scenario: A field with autofocus

- **WHEN** a shortcut opens an `Overlay` with a motion whose field has `autofocus` and is not its first control
- **THEN** the field has the focus while the layer is still fading in, and what is typed next goes into it

#### Scenario: A layer that asks for nothing

- **WHEN** an `Overlay` with a motion and no `autofocus` in it is opened, closed and opened again
- **THEN** it starts on its first control both times, and closing gives the focus back to what opened it

#### Scenario: A layer closed before its first frame

- **WHEN** an `Overlay` with a motion is opened and closed before a frame is drawn
- **THEN** nothing in it is given the focus, and the focus stays on what opened it

#### Scenario: A tab that draws no frame

- **WHEN** an `Overlay` with a motion opens in a tab whose frames do not come
- **THEN** it takes the focus
