# Tasks

## 1. Measured

- [x] 1.1 On a Windows 11 host, `eq_slang_resolve` on main. Verify: it stops with "unsupported OS for the Slang toolchain"
- [x] 1.2 The release's assets for 2026.14.1 (`gh release view`). Verify: GitHub's digest for the macOS archive equals the committed pin

## 2. The pins

- [x] 2.1 `slang-toolchain.sh` reads MSYS2 and Cygwin as `windows`, names `slangc.exe` there, maps it to `Win64`, and pins Windows x86_64 and Linux x86_64. Verify: `./scripts/generate-shaders.sh` on Windows downloads, verifies and extracts the archive and writes every output, `Sdf.metal` byte for byte
- [x] 2.4 Windows' `slangc` writing `Sdf.metal` into a folder where it is absent. Verify: CRLF on main's generator, and with the generator's normalization the committed file byte for byte
- [x] 2.2 A wrong Windows pin. Verify: the download is refused with `CHECKSUM MISMATCH` and nothing is extracted
- [x] 2.3 `eq_slang_resolve` on Ubuntu 24.04 (WSL) with an empty cache. Verify: it downloads, verifies with `sha256sum` and extracts `bin/slangc`, which reports 2026.14.1 and writes `Sdf.metal` byte for byte

## 3. What the Windows compiler writes

- [x] 3.1 Decode the two SPIR-V modules that differ. Verify: Linux's `Sdf.spv` equals Windows' byte for byte, and against the Mac's, the same 47 and 3,123 instructions, the built-ins `VertexIndex` and `BaseVertex` numbered the other way, and the same `VertexIndex − BaseVertex` either way; the committed files are kept

## 4. Documentation

- [x] 4.1 `CLAUDE.md`'s Shader Toolchain section names the hosts and the numbering
- [x] 4.2 One ledger entry under `docs/ledger/` citing #2173
