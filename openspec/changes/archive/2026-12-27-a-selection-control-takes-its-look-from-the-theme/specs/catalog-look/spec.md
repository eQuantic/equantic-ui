## ADDED Requirements

### Requirement: The selection controls write no look of their own

`Checkbox.Build`, `RadioGroup.Build`, `Switch.Build` and `Slider.Build` SHALL read no variant's colours and no colour
of the theme: each part's look is its slot's. The census's lines for the four SHALL be `kept:` ones, each saying why
the look is the component's own.

#### Scenario: A look put back in a component

- **WHEN** `Checkbox.Build` paints a checked box with `theme.Colors(Variant.Primary).Base` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look
