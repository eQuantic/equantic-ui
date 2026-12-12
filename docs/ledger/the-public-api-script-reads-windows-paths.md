- **2026-12-10 · The public API script declares and retires on Windows, and fails on what it cannot place**:
  under Git for Windows' bash, `scripts/public-api.sh update` compared the build's `C:\...` paths with its
  own `/c/...` root. It declared nothing and said it succeeded, and it deleted a retired shipped entry from
  `PublicAPI.Shipped.txt` instead of writing its `*REMOVED*` line, so the break was lost to the release notes.
  Both parsers now convert the path, a retirement is told by the file's name, and an entry no declaration file
  can take fails the run, measured against a planted member and a planted shipped entry
  ([#2186](https://github.com/eQuantic/equantic-ui/issues/2186)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
