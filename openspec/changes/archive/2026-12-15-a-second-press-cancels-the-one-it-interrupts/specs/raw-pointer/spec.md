## MODIFIED Requirements

### Requirement: Photon hears every phase its shells deliver

The Photon host SHALL report a listener's down, move, up and cancel from the presses, moves and cancels its
shells deliver, its hover from a mouse's moves, its scroll from `ScrollBy`, and a secondary click from
`ContextRequest` as a down and an up with the secondary button, with the same rule and the same positions the
web reports. A frame with no listener SHALL record nothing for it. The host follows one press at a time: a press
that goes down while another is followed SHALL first end the followed one with a cancel, where it was last, with the
keys held as the new press went down, before it is heard. A secondary click is a second button of the followed press,
not a new press, and SHALL leave it followed.

#### Scenario: A secondary click on Photon

- **WHEN** a shell reports a secondary click over a listener
- **THEN** the listener hears a down with the secondary button, then an up with no button, at the click's
  point in its box

#### Scenario: A second press while one is followed

- **WHEN** a press goes down on one listener and moves, and a second press goes down on another listener with no up
  between them
- **THEN** the first listener hears its down, its move and a cancel where the move left it, before the second listener
  hears its down
