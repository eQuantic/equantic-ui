## MODIFIED Requirements

### Requirement: An input shape's hover is laid over its paint

While the pointer is over an input shape where a press would land, the members of its `Hover` that a path has SHALL apply: `Background` as its fill, `Border` as its stroke, its colour and its width, `Opacity` as its opacity. A path's stroke is one line: a `Border` whose sides differ, whose line is not solid, or that states an alignment or an overlay SHALL be refused when the shape is built, and so SHALL a `Hover` that sets any other member.

#### Scenario: A region that lightens

- **WHEN** an input shape declares `Hover = new StyleDiff { Background = token }` and the pointer moves over it
- **THEN** the web fills it with the token under its `:hover` rule, and Photon follows it as the hovered shape and fills it with the token

#### Scenario: A hover a path cannot draw

- **WHEN** a shape is built with `Hover = new StyleDiff { Elevation = 2 }`
- **THEN** building it throws, naming the members a shape's hover can change

#### Scenario: A border a path cannot stroke

- **WHEN** a shape is built with `Hover = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 1, token) }`
- **THEN** building it throws, naming `Border`
