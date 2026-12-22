# scrolling Specification Delta

## ADDED Requirements

### Requirement: The first movement of a scroll view starts where the view stands

On Photon a wheel's notch, or a line or a page by the keyboard, SHALL glide from where the view stands on screen, the
view's own `Offset` when nothing has moved it yet, and every offset it reports on the way SHALL lie between there and
its target. A movement that moves nothing SHALL leave the view at its own `Offset`, so building it again with another
one moves it.

#### Scenario: A view opened at an offset

- **WHEN** a scroll view 200 high over content 3000 high is built with an offset of 1000 and the wheel moves it down
  by 100
- **THEN** every offset it reports is between 1000 and 1100, and it lands at 1100

#### Scenario: A notch that moves nothing

- **WHEN** the wheel moves up over a view built at offset 0, and the app builds it again with an offset of 500
- **THEN** it stands at 500
