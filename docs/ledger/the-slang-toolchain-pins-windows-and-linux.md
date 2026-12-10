- **2026-12-10 · The Slang toolchain resolves on Windows and Linux x86_64, not on a Mac alone**: a Task under #1649
  ([#2173](https://github.com/eQuantic/equantic-ui/issues/2173)). `scripts/slang-toolchain.sh` pinned the macOS arm64
  archive alone, so `./scripts/generate-shaders.sh` stopped on Windows ("unsupported OS") and on Linux x86_64 ("No
  pinned SHA-256"). It now pins both by SHA-256, each equal to the digest GitHub lists, reads Git for Windows' bash as
  `windows` and runs `slangc.exe` there. Windows' `slangc` writes the Metal text with CRLF, so the generator writes it
  as LF. Run on a Windows 11 host, the generator downloaded, verified and extracted the
  compiler and wrote `Sdf.metal` byte for byte, as Ubuntu 24.04 did; a wrong pin was refused. The Linux and Windows
  `slangc` write the same bytes, and number the vertex stage's `VertexIndex` and `BaseVertex` the other way from the Mac's, so two SPIR-V modules come out with two ids swapped and
  the same program: the committed files are kept, and `CLAUDE.md` says to commit them only with a shader change.
  Proposed and archived through OpenSpec, with no requirement of the product moving.
