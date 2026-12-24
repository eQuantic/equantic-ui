#!/usr/bin/env bash
# Regenerates the Photon shader outputs from the ONE normative Slang source (plan D3).
# The generated files are COMMITTED (never hand-edited); this script is the only writer.
#
# Usage: ./scripts/generate-shaders.sh
# The toolchain resolves itself (W2): the pinned slangc is found in the cache or acquired on first
# use, digest-verified. Set EQ_SLANGC to override with your own build.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
# shellcheck source=scripts/slang-toolchain.sh
source "$ROOT/scripts/slang-toolchain.sh"
eq_slang_resolve
SLANGC="${EQ_SLANGC:?the Slang toolchain could not be resolved}"
SHADERS="$ROOT/src/eQuantic.UI.Native.Engine/Shaders"
OUT="$SHADERS/Generated"
# slangc is run from the shader's folder and handed the source by its name: every #line it writes names
# the file as it was handed, so an absolute path named the machine that generated it, home folder
# included (#1416). GeneratedShaderPathTests fails on a path only one machine has.
SRC="Sdf.slang"
cd "$SHADERS"

mkdir -p "$OUT"
"$SLANGC" "$SRC" -target metal -o "$OUT/Sdf.metal"
# Windows' slangc writes the Metal text with CRLF, and the committed file is LF (git keeps *.metal as
# binary, so nothing normalizes it on the way in). Written here as LF, the same bytes on every host (#2173).
tr -d '\r' < "$OUT/Sdf.metal" > "$OUT/Sdf.metal.lf" && mv "$OUT/Sdf.metal.lf" "$OUT/Sdf.metal"
"$SLANGC" "$SRC" -target spirv -o "$OUT/Sdf.spv"

# SINGLE-ENTRY SPIR-V per stage for the Vulkan backend. Multi-entry modules are the rarity that
# breaks drivers — MoltenVK caches the SPIR-V→MSL conversion by the module BYTES plus state,
# without the entry-point name, so same-state pipelines out of one module can silently run each
# other's fragment. One entry per module is what the rest of the world ships; the explicit
# [[vk::binding]] annotations keep binding numbers stable across the split files.
mkdir -p "$OUT/spirv"
for entry in fullscreen_vertex:vertex sdf_fragment:fragment textured_fragment:fragment \
             textured_rgba_fragment:fragment layer_composite:fragment \
             blur_down:fragment blur_up:fragment tiled_rgba_fragment:fragment \
             opacity_mask_composite:fragment; do
  name="${entry%%:*}"; stage="${entry##*:}"
  "$SLANGC" "$SRC" -target spirv -entry "$name" -stage "$stage" -o "$OUT/spirv/$name.spv"
done

# Offline metallib (D3): zero runtime shader compilation on Metal. Requires the Xcode Metal
# Toolchain (xcodebuild -downloadComponent MetalToolchain); skipped with a warning if absent.
if xcrun metal --version >/dev/null 2>&1; then
  # Compiled for the oldest macOS an app of the SDK states (MacAppBundle's LSMinimumSystemVersion). With no version the
  # compiler targets the machine that runs it, and a Mac behind that one is outside what the library says it runs on.
  xcrun metal -mmacosx-version-min=11.0 -c "$OUT/Sdf.metal" -o "$OUT/Sdf.air"
  xcrun metallib "$OUT/Sdf.air" -o "$OUT/Sdf.metallib"
  rm -f "$OUT/Sdf.air"
  # The record of this compile, written here and nowhere else: which Sdf.metal went in, and which metallib came out.
  # The Mac loads the metallib first, so one left behind by a run without the toolchain, or copied in by hand, draws
  # another program. GeneratedShaderEntryTests compares both with what is committed.
  (cd "$OUT" && shasum -a 256 Sdf.metal Sdf.metallib > Sdf.metallib.source)
  echo "Generated: $OUT/Sdf.metallib ($(wc -c < "$OUT/Sdf.metallib") bytes)"
else
  echo "WARNING: Metal Toolchain missing, so Sdf.metallib is the one compiled before. A Mac loads it first, and" \
       "GeneratedShaderEntryTests fails while Sdf.metal is not the one it was compiled from." \
       "Get the toolchain with: xcodebuild -downloadComponent MetalToolchain"
fi
echo "Generated: $OUT/Sdf.metal ($(wc -c < "$OUT/Sdf.metal") bytes), $OUT/Sdf.spv ($(wc -c < "$OUT/Sdf.spv") bytes)"
