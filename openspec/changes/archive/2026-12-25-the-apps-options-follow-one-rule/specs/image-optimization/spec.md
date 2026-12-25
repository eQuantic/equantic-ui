## MODIFIED Requirements

### Requirement: Formats takes only what an encoder writes

`ImageOptimizationOptions.Formats` SHALL accept `image/webp`, `image/png` and `image/jpeg`, and its
validation SHALL refuse any other, `image/avif` included, so an app that asks for a format no encoder
writes stops at startup. The endpoint SHALL label a response with the content type of its bytes.

#### Scenario: AVIF listed first

- **WHEN** the optimizer is configured with `Formats = ["image/avif", "image/webp"]`
- **THEN** the app does not start, and the error names `Eq:Images:Formats` and `image/avif`, where every browser that takes AVIF was answered with a JPEG labelled `image/avif`

## ADDED Requirements

### Requirement: The optimizer's settings are read from configuration

Every setting of the optimizer SHALL be read from `Eq:Images`, under what `UseImageOptimization(images => …)` says, and
checked as the app starts, with an error that names the key. A list the section names SHALL take the place of the default
one whole. The optimized copies SHALL be cached, unless a setting names the folder, in a folder of the app's own under
the system's temporary folder, which no other user of the machine can open, a relative folder SHALL be under the app's
content root, and the server SHALL log the folder it uses. A copy that cannot be kept SHALL cost the copy alone: the image
is answered, and the log says it once.

#### Scenario: A deployment that serves PNG alone

- **WHEN** configuration holds `"Formats": [ "image/png" ]` under `Eq:Images`
- **THEN** the endpoint answers PNG, where the default WebP, kept in front of it, answered first

#### Scenario: A library and the app register the optimizer

- **WHEN** a library calls `AddImageOptimization(images => images.CacheTtlSeconds = 60)`, configuration names another time, and the app calls `AddImageOptimization()`
- **THEN** the copies are kept for 60 seconds, since the second call reads no configuration over the first one's code

#### Scenario: A published app

- **WHEN** a published app calls `UseImageOptimization()` and names no folder
- **THEN** its copies are cached under the system's temporary folder, and nothing is written beside the app

#### Scenario: Two apps, two users of one machine

- **WHEN** two apps that name no folder run as two users of one Linux machine
- **THEN** each caches in a folder of its own user's, and neither can open the other's

#### Scenario: A folder the app may not write to

- **WHEN** the folder a setting names cannot be written
- **THEN** each image is optimized and answered, and the log says that no copy is kept
