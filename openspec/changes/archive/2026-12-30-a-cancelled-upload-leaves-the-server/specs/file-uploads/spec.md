## MODIFIED Requirements

### Requirement: A page sends a file in resumable parts

`IUploads.Start(file, policy)` SHALL answer at once with an `Upload` that sends the `PickedFile` to the upload endpoint under the policy, in parts of at most 8 MB, and SHALL report its `State`, its `Sent` bytes, counting the part in flight, and its `Size`. The uploads one page starts SHALL send at most three files at a time: the others SHALL stay `Waiting`, and SHALL start in the order they were started as one of the three completes, fails, is paused or is cancelled, or, for one paused or cancelled while the server creates it, once the server answers that creation or ten seconds passed without an answer. Until the server first answers one of them, they SHALL go one at a time, so the cookie that names a visitor's browser is written once, by the first. Once the last byte arrived its `State` SHALL be `Completed` and its `Result` an `UploadedFile` whose id is the last segment of the upload's address, and the upload SHALL forget the address it remembered. `Subscribe` SHALL call its listener on every change from then on and stop when disposed.

#### Scenario: Three parts

- **WHEN** a page starts a file of 20 bytes under a policy that accepts it, with parts of 8 bytes
- **THEN** the browser creates the upload with `Upload-Length: 20` and the policy, the file's name and its type in `Upload-Metadata`, sends parts at the offsets 0, 8 and 16, and the upload completes with an `UploadedFile` of size 20 under the policy's name

#### Scenario: More files than the page sends at once

- **WHEN** a page starts five files at once
- **THEN** no creation arrives while three uploads are unfinished, the creations arrive in the order the files were started, and all five complete

#### Scenario: A visitor's first files

- **WHEN** a visitor with no upload cookie drops seven files on a page
- **THEN** the second creation is sent only once the first is answered, and all seven complete for the same browser

#### Scenario: A visitor's first file, cancelled as it is created

- **WHEN** a visitor with no upload cookie starts two files and cancels the first before the server answers its creation
- **THEN** the second creation is sent only once the first is answered, the first upload is removed, and the second completes

### Requirement: A reloaded page goes on with the same file

The browser SHALL remember an unfinished upload's address under the policy and the file's name, size and date, and starting the same file under the same policy again SHALL ask the server's offset and send only the rest. An address the server answers 403, 404 or 410 for SHALL be forgotten and the file started over. A pause SHALL stop sending, and a resume SHALL go on from the server's offset. A pause while the server creates the upload SHALL let the creation end and remember the address it answers, and a resume SHALL go on with that upload and create no other, whether the creation was answered by then or not. A creation not answered within ten seconds of the pause SHALL be given up, and a resume SHALL create the upload again. A late answer SHALL NOT replace the address the browser remembers for the same file started again.

#### Scenario: Reloaded halfway

- **WHEN** a page sent the first part of a file and is gone, and the same file is started again
- **THEN** the browser asks the offset of the remembered upload, creates none, and sends from that offset to the end

#### Scenario: Paused while it is created

- **WHEN** a page pauses an upload the server has made and not answered yet, and resumes it
- **THEN** the server received one creation, and the upload completes with every byte held once

### Requirement: A cancelled upload is removed

`Cancel` SHALL stop the part in flight, set the state to `Cancelled` at once, forget the address, and ask the server to delete the upload. While the server answers 409, 423 or a server error, or does not answer, the browser SHALL ask again after a pause of 0, 1, 3, 5 and then 10 seconds, and past the last leave the upload to its expiry. Any other answer SHALL end it. A cancel while the server creates the upload SHALL let the creation end, for at most ten seconds, and then ask the server to delete what it made, leaving alone the address the browser remembers for the same file started again.

#### Scenario: Cancelled after a part

- **WHEN** a page cancels an upload after its first part arrived
- **THEN** the server receives a DELETE for it and holds nothing of it

#### Scenario: Cancelled while the server takes a part

- **WHEN** a page cancels an upload over a line that is still delivering the part to the server, which answers the first DELETE 423
- **THEN** the browser asks again until the server answers 204, and a HEAD for the upload answers 404

#### Scenario: Cancelled while it is created

- **WHEN** a page cancels an upload the server has made and not answered yet
- **THEN** the upload is `Cancelled` at once, and once the creation is answered the server receives a DELETE for it and holds nothing of it

#### Scenario: Cancelled in a creation nobody answers

- **WHEN** a visitor's first file is cancelled over a connection that dropped without closing, and another file is started
- **THEN** the other file is created once ten seconds passed

#### Scenario: Started again while the first creation is unanswered

- **WHEN** a page cancels or pauses a file as it is created, starts the same file again, and the first creation is answered last
- **THEN** the browser still remembers the address of the second upload

## ADDED Requirements

### Requirement: A page waits for an upload's end

`Upload.WaitForEndAsync(cancellationToken)` SHALL answer the upload's `Result` once it is `Completed`, and null once it is `Failed` or `Cancelled`. It SHALL go on waiting while the upload is `Waiting`, `Sending` or `Paused`. An upload that has already ended SHALL be answered at once, whatever the token says. Otherwise a cancelled token SHALL end the wait with an `OperationCanceledException` and leave the upload as it stands. The browser SHALL answer as .NET does.

#### Scenario: One step of a page's own work

- **WHEN** a page starts a file its policy accepts and awaits `WaitForEndAsync`
- **THEN** the await answers the `UploadedFile` once the last byte arrived, and a Server Action receives it

#### Scenario: Refused by the policy

- **WHEN** a page starts `setup.exe` under a policy of `stl` and awaits `WaitForEndAsync`
- **THEN** the await answers null, and nothing was sent

#### Scenario: Paused and resumed

- **WHEN** a page awaits an upload, which is paused, resumed and completes
- **THEN** the await answers once, with the `UploadedFile`

#### Scenario: The page stops waiting

- **WHEN** the token a page awaits an upload with is cancelled while the file is being sent
- **THEN** the await throws an `OperationCanceledException`, and the upload goes on and completes
