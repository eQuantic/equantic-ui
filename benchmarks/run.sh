#!/usr/bin/env bash
# Builds the three BenchBoard apps and the proxy, serves them, measures them and writes the report.
#
#   ./benchmarks/run.sh                 the main run: 16 rounds (the first is the warm-up), the full matrix,
#                                       written under benchmarks/results/<run>/ and published into
#                                       benchmarks/REPORT.md, benchmarks/REPORT.json and the README's benchmark
#                                       section. It commits nothing.
#   ./benchmarks/run.sh --quick         a smoke run: two rounds, a few repetitions, written under
#                                       benchmarks/.smoke/ and never published. It proves the chain works.
#
# Every other argument goes to the harness (--rounds N, --frameworks equantic-ui,blazor-server, ...).
#
# Two environment variables, for a machine that is shared:
#   BENCH_BUILD_WRAPPER   a command put in front of every build (a build lock, for instance).
#   BENCH_PLAYWRIGHT_DEPS set to 1 to install the browser's system libraries too (Linux CI; needs sudo).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

QUICK=0
ARGS=()
for argument in "$@"; do
  if [ "$argument" = "--quick" ]; then QUICK=1; fi
  ARGS+=("$argument")
done

ARTIFACTS="$ROOT/benchmarks/.artifacts"
if [ "$QUICK" = 1 ]; then OUT="$ROOT/benchmarks/.smoke"; else OUT="$ROOT/benchmarks/results"; fi
APPS="$ROOT/benchmarks/apps"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1
WRAPPER=(${BENCH_BUILD_WRAPPER:-})

now() { python3 -c 'import time; print(f"{time.time():.3f}")'; }

# build <command...> : quiet while it works, and everything it said when it fails. On a machine nobody watches,
# an exit code alone does not say which line of which app no longer compiles (#3385).
build() {
  local said; said="$(mktemp)"
  if "${WRAPPER[@]+"${WRAPPER[@]}"}" "$@" >"$said" 2>&1; then rm -f "$said"; return 0; fi
  cat "$said" >&2; rm -f "$said"
  return 1
}

declare -a BUILD_TIMES=()

# publish <id> <project> : the app as a deployment runs it, Release, into .artifacts/<id>. A main run builds
# it twice and times the second, from nothing but the restored packages: the clean build the report states.
publish() {
  local id="$1" project="$2"
  echo "== building $id"
  if [ "$QUICK" = 0 ]; then
    build dotnet publish "$project" -c Release -o "$ARTIFACTS/$id" -p:UseSharedCompilation=false
    rm -rf "$ARTIFACTS/$id" "$(dirname "$project")/bin" "$(dirname "$project")/obj"
    if [ "$id" = "blazor-webassembly" ]; then rm -rf "$(dirname "$project")/../BenchBoard.BlazorWebAssembly.Client/bin" "$(dirname "$project")/../BenchBoard.BlazorWebAssembly.Client/obj"; fi
    if [ "$id" = "equantic-ui" ]; then rm -rf "$(dirname "$project")/wwwroot/_equantic"; fi
  fi
  local started; started="$(now)"
  build dotnet publish "$project" -c Release -o "$ARTIFACTS/$id" -p:UseSharedCompilation=false
  if [ "$QUICK" = 0 ]; then
    BUILD_TIMES+=(--build-seconds "$id=$(python3 -c "print(f'{$(now) - $started:.1f}')")")
  fi
}

rm -rf "$ARTIFACTS"
mkdir -p "$ARTIFACTS"
publish equantic-ui "$APPS/equantic-ui/BenchBoard.csproj"
publish blazor-server "$APPS/blazor-server/BenchBoard.BlazorServer.csproj"
publish blazor-webassembly "$APPS/blazor-webassembly/BenchBoard.BlazorWebAssembly/BenchBoard.BlazorWebAssembly.csproj"

echo "== building the proxy and the harness"
build dotnet publish "$ROOT/benchmarks/infra/BenchBoard.Proxy" -c Release -o "$ARTIFACTS/proxy" -p:UseSharedCompilation=false
build dotnet publish "$ROOT/benchmarks/harness/BenchBoard.Harness" -c Release -o "$ARTIFACTS/harness" -p:UseSharedCompilation=false

echo "== the browser"
PLAYWRIGHT_CLI=("$ARTIFACTS"/harness/.playwright/node/*/node "$ARTIFACTS/harness/.playwright/package/cli.js")
INSTALL=(install chromium)
if [ "${BENCH_PLAYWRIGHT_DEPS:-0}" = 1 ]; then INSTALL=(install --with-deps chromium); fi
"${PLAYWRIGHT_CLI[@]}" "${INSTALL[@]}"

COMMIT="$(git rev-parse HEAD)"
TAG_ARGS=()
if TAG="$(git describe --tags --exact-match HEAD 2>/dev/null)" && [[ "$TAG" == v* ]]; then TAG_ARGS=(--tag "$TAG"); fi
PUBLISH_ARGS=()
if [ "$QUICK" = 0 ]; then PUBLISH_ARGS=(--publish); fi

echo "== measuring"
dotnet "$ARTIFACTS/harness/BenchBoard.Harness.dll" run \
  --repo "$ROOT" --artifacts "$ARTIFACTS" --out "$OUT" --commit "$COMMIT" \
  "${TAG_ARGS[@]+"${TAG_ARGS[@]}"}" "${PUBLISH_ARGS[@]+"${PUBLISH_ARGS[@]}"}" \
  "${BUILD_TIMES[@]+"${BUILD_TIMES[@]}"}" "${ARGS[@]+"${ARGS[@]}"}"
