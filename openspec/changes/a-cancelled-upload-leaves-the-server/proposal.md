## Why

Closes #3387, a Bug, and #3388, a Task, both under the feature #1212. An app that lets a person put a photograph in a
post met the two ends of an upload the SDK left open.

**A cancelled upload could stay on the server.** `Upload.Cancel()` aborts the part in flight and sends one `DELETE` right
behind it. The server is often still taking the part that was cut and holds the upload's lock while it does, so it answers
423, and nothing asked again. What was left counted among the person's unfinished uploads until it expired, a day later by
default: over a slowed line, five cancels in a row left five uploads, and the next file was answered 429 each time it
asked. A cancel, or a pause, while the server was creating the upload lost it too: the creation was aborted, and its answer
is all that names what the server made.

**A page could not wait for an upload.** It hears an upload's changes through a listener, which client code cannot turn
into something to await, so an app asked for the state ten times a second until it moved.

## What Changes

- **A removal is asked again** while the server is busy with the upload (423), did not answer or failed, over the pauses of
  a part: 0, 1, 3, 5 and 10 seconds. Any other answer ends it. The page waits for none of it: `State` is `Cancelled` at
  once, as before.
- **A creation is let end.** A pause and a cancel abort the part in flight, and no longer the creation. Once it is
  answered, a cancelled upload is removed, and a paused one is remembered, so a resume goes on with it instead of making
  another. An upload paused or cancelled there gives its turn to the next file when the creation is answered, which also
  holds a visitor's second creation until the first has named the browser.
- **`Upload.WaitForEndAsync(CancellationToken)`** answers a `Task<UploadedFile?>`: the upload's `Result` once it completed,
  and null once it failed or was cancelled. A pause is no end. The token ends the wait and not the upload, and an upload
  that has ended answers at once.

  ```csharp
  if (await uploads.Start(file, Uploads.Photos).WaitForEndAsync() is { } photo) await AddPhoto(photo);
  ```

## Capabilities

### Modified Capabilities

- `file-uploads`: a removal is asked again, a creation is let end, and a page awaits an upload's end.

## Impact

- Public surface: `Primitives` gains `Upload.WaitForEndAsync`. It is written in the base, over the state and the
  subscription each target realizes, so a target or a test's own upload has nothing to add. No break. The developer
  surface outside C# does not move.
- Parts reached: the vocabulary, the runtime's `Upload` twin, the dashboard sample's `/uploads` page. The server, eqc, the
  component `FileUpload` and the Photon shells do not change.
- Principles: 4 (written once: whether an answer is worth asking again is one rule, for a part and for a removal, and the
  wait is one method over what each target already says).
