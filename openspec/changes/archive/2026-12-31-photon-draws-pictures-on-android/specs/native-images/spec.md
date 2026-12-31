## ADDED Requirements

### Requirement: Every shell decodes a picture to the same pixels

Each shell with a window, Android, iOS, macOS and Windows, SHALL give its host an image loader over the platform's own decoder. The
loader SHALL answer a file's path and a `data:` address, and SHALL answer null for a source it cannot read. The pixels SHALL be
straight sRGB, eight bits a channel, whatever the file holds: an alpha, a palette, one channel of grey or sixteen bits a channel.

#### Scenario: One table on every platform

- **WHEN** the PNG, JPEG and GIF files of the shared table are loaded by the loader of Android, Apple and Windows
- **THEN** each answers the size and the colours the table states for it

#### Scenario: Sixteen bits a channel on Android

- **WHEN** a PNG of sixteen bits a channel holding the colour 16, 128, 240 is loaded on Android 9 and on Android 16
- **THEN** both answer 16, 128, 240, where the system decodes linear light on the first and the encoded colour on the second

#### Scenario: A GIF on the oldest Android

- **WHEN** a GIF is loaded on Android 8, whose decoder leaves it in its palette with no configuration stated
- **THEN** it answers the same pixels as on every other version

#### Scenario: A picture on an Android page

- **WHEN** a page with an `Image` from a file, one from a JPEG in a `data:` address and one from a GIF opens on Android
- **THEN** the screen shows the three, each at the size its layout gives it

#### Scenario: A source that is no picture

- **WHEN** Android's loader is given a path with no file, a folder, a `data:` address whose bytes are no picture, or an address on
  the network
- **THEN** it answers null, and the page keeps the picture's place
