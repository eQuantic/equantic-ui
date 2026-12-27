## ADDED Requirements

### Requirement: What a build wrote once is compressed once

A module of the runtime's set, and a module of a published app, SHALL be answered with a copy compressed when it was
built or published, at the best level of the encoding, and SHALL NOT be compressed again for a request. The answer SHALL
say `Vary: Accept-Encoding`, and SHALL be in the encoding the request prefers, Brotli where it prefers none. A copy SHALL
be sent only when it decompresses to the module it stands for. A module without such a copy, as in an app that is not
published, SHALL be compressed as it is answered.

#### Scenario: The runtime's core

- **WHEN** a browser asks for a file of the core with `Accept-Encoding: br`
- **THEN** it receives no more bytes than Brotli's best quality makes of the file

#### Scenario: A published module

- **WHEN** a browser asks a published app for a page's module with `Accept-Encoding: gzip, br`
- **THEN** it receives the bytes of the `.br` file beside the module

#### Scenario: The request prefers gzip

- **WHEN** a request says `Accept-Encoding: gzip;q=1, br;q=0.5`
- **THEN** the answer is in gzip

#### Scenario: A module replaced in a published folder

- **WHEN** a module is replaced and the copy of the one before it is still beside it
- **THEN** the browser receives the new module, compressed as it is answered
