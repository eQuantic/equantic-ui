## ADDED Requirements

### Requirement: A picture is drawn the way up its file says

Each shell's image loader SHALL answer a picture turned by the orientation its file states, the mirrored ones included, and the size
it answers SHALL be the turned one. A JPEG SHALL state it in the first EXIF block before its first scan and a PNG in an `eXIf` chunk
before its data. A number outside 1 to 8, or a block that cannot be read, SHALL leave the picture as it is stored. A WebP SHALL be
drawn as it is stored. A HEIF and an AVIF SHALL be turned by what the platform says of their container, on Apple and on Android. The
width and the height of a picture the user picked SHALL be the turned ones, for the formats whose header is read.

#### Scenario: The eight orientations

- **WHEN** eight JPEGs that store the same picture in each of the eight orientations are loaded on Apple, Windows and Android
- **THEN** each loader answers the same upright picture for all of them, 24 by 16 pixels

#### Scenario: A photograph from an iPhone

- **WHEN** a HEIF whose container turns it is loaded on Apple, or on Android 9 or later
- **THEN** it is answered upright

#### Scenario: What a browser does not read

- **WHEN** a PNG with an `eXIf` chunk after its data, or a WebP with an EXIF block, states orientation 6
- **THEN** each is answered as it is stored, as Chrome and Firefox show it

#### Scenario: A picked photograph

- **WHEN** the user picks a JPEG that stores 24 by 16 pixels on their side
- **THEN** its `ImageData` says the width and the height it is shown at
