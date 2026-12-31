# native-images Specification

## ADDED Requirements

### Requirement: What a host keeps decoded is bounded

A Photon host SHALL keep no more than 100 MiB of decoded pictures and 1,000 sources once a frame is drawn, unless that frame itself
drew more, and SHALL let go of what was drawn longest ago first. It SHALL never let go of a picture the frame drew. A picture let go
SHALL be decoded again when it is drawn again. A source that could not be read SHALL be kept as such and not read again while it is kept.
A cache handed to `PhotonRealizer.Realize` without a host SHALL hold the same once its caller ends each frame with `EndFrame`.

#### Scenario: A feed longer than the budget

- **WHEN** a page of sixty pictures of four mebibytes each is scrolled to its end and back
- **THEN** no frame leaves more than 100 MiB kept, every frame draws the pictures in the window, and a frame that shows nothing new
  decodes nothing

#### Scenario: A screen that shows more than the budget

- **WHEN** forty such pictures are in the window at once, for five frames
- **THEN** each is decoded once, and what is kept is within the budget again in the frame after they are scrolled away

#### Scenario: A picture that comes in above the others

- **WHEN** a screen that shows more than the budget is scrolled up by one picture
- **THEN** one picture is decoded, and no other is

#### Scenario: A source that cannot be read

- **WHEN** ten sources nothing can read are in the window for five frames
- **THEN** each is asked for once, and scrolling past 1,200 of them leaves no more than 1,000 kept

#### Scenario: A frame drawn without a host

- **WHEN** thirty such pictures are drawn one to a frame, by a caller that ends each frame, and then the last and the first again
- **THEN** the last is not decoded again, and the first is

### Requirement: What the window does not show is not decoded

A Photon host SHALL neither decode nor draw an `Image` or an `ImagePattern` whose box no part of the window shows, under the transforms,
the clips and the blurs around it. What is drawn apart from the frame and then moved, and what the keyboard covers, SHALL be drawn whole.

#### Scenario: A long page as it opens

- **WHEN** a page of sixty pictures, three to a window, is drawn for the first time
- **THEN** three pictures are decoded

#### Scenario: A picture an inner scroll view hides

- **WHEN** a strip of ten pictures of 50 stands in a sideways scroll view of 100
- **THEN** two are decoded

#### Scenario: A blur that reaches into the window

- **WHEN** a picture stands 40 below the window in a box blurred by 20, or by 10
- **THEN** it is drawn for the first, whose blur spreads 60, and not for the second, whose blur spreads 30

#### Scenario: The copy of a carried card

- **WHEN** a card is carried whose second picture its list hides
- **THEN** the copy holds both
