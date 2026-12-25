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
the system's temporary folder, a relative folder SHALL be under the app's content root, and the server SHALL log the
folder it uses.

#### Scenario: A deployment that serves PNG alone

- **WHEN** configuration holds `"Formats": [ "image/png" ]` under `Eq:Images`
- **THEN** the endpoint answers PNG, where the default WebP, kept in front of it, answered first

#### Scenario: A published app

- **WHEN** a published app calls `UseImageOptimization()` and names no folder
- **THEN** its copies are cached under the system's temporary folder, and nothing is written beside the app
