# Proposal

Closes #2173, a Task under #1649.

## Why

`scripts/slang-toolchain.sh` resolved the pinned `slangc` on one platform, macOS arm64. On Windows it stopped with
"unsupported OS for the Slang toolchain: MINGW64_NT-10.0-26300", and on Linux x86_64 with "No pinned SHA-256", so a
framework developer off a Mac could not run `./scripts/generate-shaders.sh`. The Vulkan backend's tiled-texture
divergence (#2175) shows on a Windows host with an NVIDIA GPU, and the shader could not be rebuilt there.

## What Changes

- `scripts/slang-toolchain.sh` pins the release archives of Linux x86_64 and Windows x86_64 by SHA-256, as the macOS
  one is pinned, and refuses a mismatch. Each pin equals the digest GitHub lists for the asset; the Windows archive was
  downloaded, verified and run on a Windows 11 host, and the Linux one on Ubuntu 24.04 (WSL) on the same machine.
- Git for Windows' bash (MSYS2) and Cygwin read as `windows`, the program is `bin/slangc.exe` there, and the toolchain
  package's suffix for it is `Win64`, as the runtime packages name it.
- `scripts/generate-shaders.sh` writes `Sdf.metal` with LF line endings: Windows' `slangc` writes it with CRLF, and
  git keeps `*.metal` as binary, so nothing would normalize it on the way in.
- The digest is taken with `sha256sum` where coreutils has it and with `shasum` (Perl's) otherwise: a minimal Linux
  image has no Perl, and an empty digest would read as a mismatch nobody measured.
- `CLAUDE.md`'s Shader Toolchain section names the three hosts, and says that the Linux and Windows `slangc`, which
  write the same bytes, number the vertex stage's two built-ins in the other order from the Mac's: `Sdf.spv` and `spirv/fullscreen_vertex.spv` come out with
  two ids swapped and the same program, so they are committed only with a shader change.
- Nothing a developer using the SDK writes or meets changes: app developers consume the committed shaders.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the change is in a framework developer's script and its documentation, and no requirement of the product
moves, so the change sets `skip_specs`.)

## Impact

- **Scripts**: `scripts/slang-toolchain.sh`, and `scripts/generate-shaders.sh`.
- **Generated shaders**: unchanged. `Sdf.metal` regenerates byte for byte on Windows and on Linux; the SPIR-V differs
  only in the numbering above, and the committed files stay as they are.
- **Public surface**: none.
