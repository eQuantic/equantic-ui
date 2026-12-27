## MODIFIED Requirements

### Requirement: A member a realizer does not draw fails, naming both

For each member the suite SHALL draw one stage twice, with the member as the stage has it and at a sample that
differs, and SHALL fail when a realizer hands its target the same for both, naming the member's path and the
realizer, unless that realizer's baseline holds the member. What is compared SHALL be the whole of what the realizer
hands its target: on the web the lowered tree and the rules its classes name, on Photon the Reference backend's
pixels with the semantics tree and the frame's regions, in an email the message's markup. A sample of a paint member
SHALL leave the stage's layout as it was.

#### Scenario: Photon stops drawing a member the web draws

- **WHEN** Photon's emit of `BoxStyle.InsetHighlight` is removed
- **THEN** the suite fails naming `BoxStyle.InsetHighlight` and Photon, and the web's leg passes

#### Scenario: A member that shows only beside another

- **WHEN** the suite asks about `BorderSide.Color`
- **THEN** the stage already has a border of a width, the probe changes the colour alone, and every realizer that
  draws a border passes

#### Scenario: A member drawn only in a state

- **WHEN** the suite asks about `BoxStyle.Hover.Foreground`
- **THEN** the stage is drawn in the hovered state, and a realizer that draws the text in the same ink for the stage
  and for the probe fails

#### Scenario: A member that changes no pixel

- **WHEN** the suite asks Photon about `BoxStyle.Cursor`
- **THEN** the frame's cursor region differs between the stage and the probe, and the probe passes
