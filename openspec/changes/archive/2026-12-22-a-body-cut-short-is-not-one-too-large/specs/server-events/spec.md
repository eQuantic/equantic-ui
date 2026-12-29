## ADDED Requirements

### Requirement: The body that binds or releases a topic is read within its limit

The server SHALL read the body of a request that binds or releases a topic through a limit of 8 KB, whatever limit the
host has of its own, and SHALL answer one past it with 413, whether or not the request announced its length. A body the
server could not read whole SHALL be answered with the status the server gives it, and one that names no topic with 400.
A refused request SHALL bind and release nothing.

#### Scenario: A body past the limit that announces no length

- **WHEN** a chunked request to bind or to release a topic sends 16 KB
- **THEN** it is answered 413

#### Scenario: A body that comes too slowly

- **WHEN** a request to bind or to release a topic announces 251 bytes and stops sending until the server gives up
  waiting
- **THEN** it is answered 408
