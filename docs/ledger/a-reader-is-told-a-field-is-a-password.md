- **2026-12-11 · A reader is told a field is a password's, on Windows and Android**: `SemanticNode.Obscured` carries
  `TextEntry.Obscure`. UI Automation answers `IsPassword`, watched so a field whose dots are shown tells Narrator, and
  Android sets the node's password state, read as `password="true"` in the emulator's accessibility dump. macOS and
  iOS follow under [#2256](https://github.com/eQuantic/equantic-ui/issues/2256). Proposed and archived through
  OpenSpec (`openspec/specs/native-accessibility`).
