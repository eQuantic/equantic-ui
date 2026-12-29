#!/usr/bin/env bash
# Builds the three BenchBoard apps and the proxy, serves them, measures them and writes the report.
#
#   ./benchmarks/run.sh                 the main run: 16 rounds (the first is the warm-up), the full matrix,
#                                       written under benchmarks/results/<run>/ and published into
#                                       benchmarks/REPORT.md, benchmarks/REPORT.json and the README's benchmark
#                                       section. It commits nothing.
#   ./benchmarks/run.sh --quick         a smoke run: two rounds, a few repetitions, written under
#                                       benchmarks/.smoke/ and never published. It proves the chain works.
#   ./benchmarks/run.sh --editors       the code editor beside Monaco and CodeMirror 6 (benchmarks/editors), its main
#                                       run or, with --quick, its smoke run. Published into benchmarks/editors/ alone.
#                                       --setup defaults leaves each editor as it ships, and is never published.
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
EDITORS=0
PUBLISHED=1
ARGS=()
for argument in "$@"; do
  case "$argument" in
    --quick) QUICK=1; PUBLISHED=0 ;;
    --editors) EDITORS=1 ;;
    --setup) PUBLISHED=0 ;;
  esac
  ARGS+=("$argument")
done

ARTIFACTS="$ROOT/benchmarks/.artifacts"
if [ "$PUBLISHED" = 0 ]; then OUT="$ROOT/benchmarks/.smoke"
elif [ "$EDITORS" = 1 ]; then OUT="$ROOT/benchmarks/editors/results"
else OUT="$ROOT/benchmarks/results"; fi
APPS="$ROOT/benchmarks/apps"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDDISABLENODEREUSE=1
WRAPPER=(${BENCH_BUILD_WRAPPER:-})

now() { python3 -c 'import time; print(f"{time.time():.3f}")'; }

# build <command> : quiet while it works, and everything it said when it fails, since MSBuild writes its errors to stdout.
build() {
  local said; said="$(mktemp)"
  if "${WRAPPER[@]+"${WRAPPER[@]}"}" "$@" >"$said"; then rm -f "$said"; return; fi
  cat "$said" >&2
  rm -f "$said"
  return 1
}

declare -a BUILD_TIMES=()

# publish <id> <project> : the app as a deployment runs it, Release, into .artifacts/<id>. A main run of the
# frameworks builds it twice and times the second, from nothing but the restored packages: the clean build the
# report states. The editors' report states none.
publish() {
  local id="$1" project="$2"
  echo "== building $id"
  local timed=1
  if [ "$QUICK" = 1 ] || [ "$EDITORS" = 1 ]; then timed=0; fi
  if [ "$timed" = 1 ]; then
    build dotnet publish "$project" -c Release -o "$ARTIFACTS/$id" -p:UseSharedCompilation=false
    rm -rf "$ARTIFACTS/$id" "$(dirname "$project")/bin" "$(dirname "$project")/obj"
    if [ "$id" = "blazor-webassembly" ]; then rm -rf "$(dirname "$project")/../BenchBoard.BlazorWebAssembly.Client/bin" "$(dirname "$project")/../BenchBoard.BlazorWebAssembly.Client/obj"; fi
    if [ "$id" = "equantic-ui" ]; then rm -rf "$(dirname "$project")/wwwroot/_equantic"; fi
  fi
  local started; started="$(now)"
  build dotnet publish "$project" -c Release -o "$ARTIFACTS/$id" -p:UseSharedCompilation=false
  if [ "$timed" = 1 ]; then
    BUILD_TIMES+=(--build-seconds "$id=$(python3 -c "print(f'{$(now) - $started:.1f}')")")
  fi
}

rm -rf "$ARTIFACTS"
mkdir -p "$ARTIFACTS"
if [ "$EDITORS" = 1 ]; then
  WEB="$ROOT/benchmarks/editors/apps/web"
  echo "== the two npm packages, at the versions of their lockfile"
  (cd "$WEB" && npm ci --no-audit --no-fund && node build.mjs)
  publish editor-equantic-ui "$ROOT/benchmarks/editors/apps/equantic-ui/EditorBench.csproj"
  publish editors-web "$WEB/EditorBench.Web.csproj"
else
  publish equantic-ui "$APPS/equantic-ui/BenchBoard.csproj"
  publish blazor-server "$APPS/blazor-server/BenchBoard.BlazorServer.csproj"
  publish blazor-webassembly "$APPS/blazor-webassembly/BenchBoard.BlazorWebAssembly/BenchBoard.BlazorWebAssembly.csproj"
fi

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
if [ "$PUBLISHED" = 1 ]; then PUBLISH_ARGS=(--publish); fi

echo "== measuring"
dotnet "$ARTIFACTS/harness/BenchBoard.Harness.dll" run \
  --repo "$ROOT" --artifacts "$ARTIFACTS" --out "$OUT" --commit "$COMMIT" \
  "${TAG_ARGS[@]+"${TAG_ARGS[@]}"}" "${PUBLISH_ARGS[@]+"${PUBLISH_ARGS[@]}"}" \
  "${BUILD_TIMES[@]+"${BUILD_TIMES[@]}"}" "${ARGS[@]+"${ARGS[@]}"}"
