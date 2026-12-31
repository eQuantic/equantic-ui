- **2026-12-30 · A cancelled upload leaves the server, and a page awaits an upload's end**: `Upload.Cancel`
  asked for the removal once, right behind the part it cut, and a server still taking that part answered
  423 to nobody: over a slowed line, five cancels left five uploads, which counted among the person's
  unfinished ones for a day. The browser asks again now, over the pauses of a part. A pause and a cancel
  let a creation end, since its answer is all that names what the server made, so a cancelled one is
  removed and a paused one gone on with. A page heard an upload through a listener alone and asked for its
  state in a loop: `Upload.WaitForEndAsync` answers the uploaded file, or null when there is none
  ([#3387](https://github.com/eQuantic/equantic-ui/issues/3387),
  [#3388](https://github.com/eQuantic/equantic-ui/issues/3388)). Proposed and archived through
  OpenSpec (`openspec/specs/file-uploads`).
