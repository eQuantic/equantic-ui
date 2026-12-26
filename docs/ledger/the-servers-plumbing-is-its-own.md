- **2026-12-25 · The server's plumbing is the server's**: a Task under #2353
  ([#2374](https://github.com/eQuantic/equantic-ui/issues/2374)). The shell's template, the hot-reload stream, the renderer
  and the capabilities of a render were public, so changing any of them would be a break after 1.0, and the template's
  helper offered `Set` on every `Dictionary<string, string>` of a Program.cs. The types nobody outside the Server names, the
  metadata's and the assets' tags among them, and `UIExtensions.BuildId` are internal. A test starts from the types an app
  names, each with what for, and walks their signatures: a public type it does not reach fails by its name, which found
  what the issue did not list (`openspec/specs/server-setup`).
