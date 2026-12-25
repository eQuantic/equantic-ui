## ADDED Requirements

### Requirement: The build that writes the set compresses it

`eqc runtime-set` SHALL write, where it is handed a folder for them, a copy of each module of the set in Brotli at its
best quality and in gzip at its best level, and the Server SHALL embed them. A copy that already decompresses to its
module SHALL be left as it was, any other SHALL be written again, and a copy of a module the set no longer holds SHALL be
removed. A copy SHALL have no address of its own.

#### Scenario: A build that changed nothing

- **WHEN** the set is built twice from the same source
- **THEN** the second build compresses nothing and writes no copy

#### Scenario: A module changed

- **WHEN** a module's bytes change and its copies are of the bytes before
- **THEN** its copies are written again, whatever their dates say

#### Scenario: A copy's address

- **WHEN** a browser asks for `/_equantic/runtime/<set hash>/runtime.js.br`
- **THEN** the answer is 404
