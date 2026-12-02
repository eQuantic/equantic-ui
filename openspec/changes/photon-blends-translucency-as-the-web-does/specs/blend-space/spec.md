## ADDED Requirements

### Requirement: Photon blends translucency in sRGB-encoded values, as the web does

Every target Photon draws into SHALL store sRGB-encoded, premultiplied values, and a translucent paint SHALL blend
over what is below it in those values, as the browsers and Flutter blend, on the Reference backend, Metal and Vulkan
alike. A group composited at an opacity SHALL blend the same way. An image SHALL be filtered in linear light, as
before, and encoded before it blends.

#### Scenario: White at half alpha over black

- **WHEN** a white paint at half alpha, or a white group at half opacity, is drawn over black
- **THEN** Photon reads 128, as Chromium 156 reads it, within 1, where a blend in linear light read 188

#### Scenario: A faint white over a dark colour

- **WHEN** white at an alpha of 31/255 is drawn over `#3E2723`, and a white group at 9% opacity over `#1B5E4B`
- **THEN** Photon reads (85, 65, 62) and (48, 108, 91), as Chromium 156 reads them, within 1

#### Scenario: Two colours

- **WHEN** red at half alpha is drawn over blue
- **THEN** Photon reads (128, 0, 127), as Chromium 156 reads it, within 1

#### Scenario: An image keeps its look

- **WHEN** an opaque image is drawn
- **THEN** each of its pixels reads the byte the image holds, as before
