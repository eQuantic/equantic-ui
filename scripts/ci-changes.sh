#!/usr/bin/env bash
# What a change can affect, so CI runs that and skips what cannot fail because of it (#1421).
#
# Reads the paths a change touches, one a line on stdin, and prints its scope for $GITHUB_OUTPUT:
#
#   scope=docs        every path is a document: the build, the conformance suite, the runtime's
#                     tests, the Mac jobs, the samples and the extension cannot fail because of it.
#                     The `web` and `rest` test groups still run: Web.Tests, Compiler.Tests and
#                     Native.Engine.Tests read docs/, the ledger, the design handoff, the wiki and
#                     CLAUDE.md, and hold them.
#   scope=extension   every path is the VS Code extension's: only the extension is built.
#   scope=full        anything else, and whenever this cannot tell. It fails OPEN: a path it does
#                     not know, an empty list (a diff that could not be read) or a mix is `full`.
#
# and five switches the jobs read, each "false" only when the job's work cannot be affected, so an
# empty or missing output (this job failed) runs everything:
#
#   code          the build, the runtime's tests, conformance, the Mac jobs and the samples
#   dotnet_tests  the .NET test groups at all
#   extension     the VS Code extension
#   aot           the Photon desktop app's Native AOT publish on Windows (#2204): "false" for a change
#                 that touches nothing the publish is made of, the native track and the two SDKs, the
#                 build's own files and the job's. A merge group's run does not read it: the job runs in
#                 every one, which is where a change to a library the track only shares is met.
#   benchmarks    the benchmark harness's tests (benchmarks/harness/BenchBoard.Harness.Tests): "false" for a
#                 change that touches nothing they read or build, benchmarks/, the root README.md (whose
#                 benchmark section they hold to the report writer's output), global.json, the benchmark's
#                 workflow and the job's file.
#                 benchmarks/ stays a document for `scope`: the repository's build compiles none of it but the
#                 eQuantic.UI app, which the `rest` test group builds, so that app and its data are `full`.
#
#   scope=proved      nothing is asked of the paths: a push to main whose commit the merge queue's own run
#                     proved (scripts/queue-proof.sh, #2679), so every switch is "false".
#
#   scripts/ci-changes.sh < paths       classify
#   scripts/ci-changes.sh --proved      print the scope of a commit already proved
#   scripts/ci-changes.sh --self-test   prove the classification against its cases
set -euo pipefail

# A document: read by people and by the docs guards, built into nothing.
#   - Markdown anywhere but where it is packed or compiled (src/, tests/, samples/, templates/,
#     extensions/), and never the root README.md, which every package carries as its readme;
#   - docs/ whole (the design handoff's tokens included: the tests that read them run in `docs`);
#   - openspec/ and promotion/;
#   - the issue and pull request templates and Copilot's instructions;
#   - the skills and commands of .claude/ (its hooks and settings are the session-start job's);
#   - benchmarks/, which has a solution and a workflow of its own: the repository's build compiles
#     nothing of it, and the `web` and `rest` test groups that still run read what it holds. The
#     benchmark's eQuantic.UI app and the data it shows are the exception: CI compiles them (#3385).
is_doc() {
  case "$1" in
    README.md) return 1 ;;
    benchmarks/apps/equantic-ui/*|benchmarks/apps/shared-data/*) return 1 ;;
    benchmarks/*) return 0 ;;
    src/*|tests/*|samples/*|templates/*|extensions/*) return 1 ;;
    docs/*|openspec/*|promotion/*) return 0 ;;
    .github/ISSUE_TEMPLATE/*|.github/pull_request_template.md) return 0 ;;
    .github/copilot-instructions.md|.github/instructions/*) return 0 ;;
    .claude/skills/*|.claude/commands/*) return 0 ;;
    *.md) return 0 ;;
    *) return 1 ;;
  esac
}

# What the Photon desktop app's Native AOT publish is made of, or is judged by.
is_aot() {
  case "$1" in
    src/eQuantic.UI.Native*|src/eQuantic.UI.Sdk*|src/Shared/*) return 0 ;;
    samples/PhotonDesktop/*) return 0 ;;
    Directory.Build.*|Directory.Packages.props|global.json|NuGet.config|nuget.config) return 0 ;;
    scripts/check-aot-*|scripts/aot-warnings.baseline.txt) return 0 ;;
    .github/workflows/ci.yml|.github/actions/*) return 0 ;;
    *) return 1 ;;
  esac
}

# What the benchmark harness's tests build or read: the benchmark itself, the root README.md whose
# `eq:bench-summary` section they compare with the writer's output, the SDK pin, the workflow that runs
# benchmarks/publish-run.sh, whose self-test is in the same job, and the job's file.
is_benchmarks() {
  case "$1" in
    benchmarks/*|README.md|global.json) return 0 ;;
    .github/workflows/ci.yml|.github/workflows/benchmarks.yml) return 0 ;;
    *) return 1 ;;
  esac
}

is_extension() {
  case "$1" in
    extensions/vscode/*) return 0 ;;
    *) return 1 ;;
  esac
}

# The scope of the paths on stdin.
classify() {
  local path docs=0 extension=0 other=0 total=0
  while IFS= read -r path || [ -n "$path" ]; do
    [ -z "$path" ] && continue
    total=$((total + 1))
    if is_doc "$path"; then docs=$((docs + 1))
    elif is_extension "$path"; then extension=$((extension + 1))
    else other=$((other + 1))
    fi
  done
  if [ "$total" -eq 0 ] || [ "$other" -gt 0 ]; then echo full
  elif [ "$docs" -eq "$total" ]; then echo docs
  elif [ "$extension" -eq "$total" ]; then echo extension
  else echo full
  fi
}

# Whether any path is one the native publish is made of. An empty list is "yes": a diff that could not
# be read changes nothing it can vouch for.
touches_aot() {
  local path total=0
  while IFS= read -r path || [ -n "$path" ]; do
    [ -z "$path" ] && continue
    total=$((total + 1))
    if is_aot "$path"; then echo true; return; fi
  done
  if [ "$total" -eq 0 ]; then echo true; else echo false; fi
}

# Whether any path is one the benchmark harness's tests build or read. An empty list is "yes", as for aot.
touches_benchmarks() {
  local path total=0
  while IFS= read -r path || [ -n "$path" ]; do
    [ -z "$path" ] && continue
    total=$((total + 1))
    if is_benchmarks "$path"; then echo true; return; fi
  done
  if [ "$total" -eq 0 ]; then echo true; else echo false; fi
}

outputs() {
  local scope=$1 aot=${2:-true} benchmarks=${3:-true}
  echo "scope=$scope"
  case "$scope" in
    docs) echo "code=false"; echo "dotnet_tests=true"; echo "extension=false" ;;
    extension) echo "code=false"; echo "dotnet_tests=false"; echo "extension=true" ;;
    proved) echo "code=false"; echo "dotnet_tests=false"; echo "extension=false" ;;
    *) echo "code=true"; echo "dotnet_tests=true"; echo "extension=true" ;;
  esac
  echo "aot=$aot"
  echo "benchmarks=$benchmarks"
}

self_test() {
  local failures=0 cases=0
  check() {
    local expected=$1 actual
    shift
    cases=$((cases + 1))
    actual=$(printf '%s\n' "$@" | classify)
    if [ "$actual" != "$expected" ]; then
      echo "FAIL: expected $expected, got $actual, for: $*" >&2
      failures=$((failures + 1))
    fi
  }
  check_empty() {
    cases=$((cases + 1))
    local actual
    actual=$(printf '' | classify)
    [ "$actual" = full ] || { echo "FAIL: an empty list is $actual, not full" >&2; failures=$((failures + 1)); }
  }

  # Documents.
  check docs docs/PRINCIPLES.md
  check docs docs/ledger/an-entry.md CONTRIBUTING.md
  check docs docs/design/tokens.json
  check docs openspec/specs/working-agreement/spec.md openspec/changes/archive/2026-11-11-x/proposal.md
  check docs promotion/wallet-video/effectcraft/wallet.ecproj
  check docs .github/pull_request_template.md .github/ISSUE_TEMPLATE/bug_report.yml
  check docs .github/copilot-instructions.md .github/instructions/compiler.instructions.md
  check docs .claude/skills/roadmap/SKILL.md
  check docs benchmarks/README.md benchmarks/harness/BenchBoard.Harness/Program.cs benchmarks/run.sh
  check docs benchmarks/apps/blazor-server/Components/Pages/Grid.razor
  check full benchmarks/apps/equantic-ui/Pages/GridPage.cs
  check full benchmarks/apps/shared-data/BenchBoard.Data.csproj benchmarks/README.md
  check docs CLAUDE.md AGENTS.md ROADMAP.md

  # The extension.
  check extension extensions/vscode/package.json extensions/vscode/src/extension.ts

  # The native publish: what it is made of, and nothing else.
  check_aot() {
    local expected=$1 actual
    shift
    cases=$((cases + 1))
    actual=$(printf '%s\n' "$@" | touches_aot)
    if [ "$actual" != "$expected" ]; then
      echo "FAIL: aot expected $expected, got $actual, for: $*" >&2
      failures=$((failures + 1))
    fi
  }
  check_aot true src/eQuantic.UI.Native.Shell.Windows/PhotonWindow.cs
  check_aot true src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets docs/PRINCIPLES.md
  check_aot true src/eQuantic.UI.Sdk.Tasks/RunProgram.cs
  check_aot true samples/PhotonDesktop/Program.cs
  check_aot true Directory.Build.props
  check_aot true scripts/check-aot-warnings.cs
  check_aot true .github/workflows/ci.yml
  check_aot false src/eQuantic.UI.Compiler/CodeGen/CSharpToJsConverter.cs
  check_aot false src/eQuantic.UI.Server/Program.cs tests/eQuantic.UI.Compiler.Tests/A.cs
  check_aot false docs/PRINCIPLES.md extensions/vscode/package.json
  check_aot false samples/DefaultUIDashboard/Program.cs
  check_aot true
  [ "$(printf 'docs/A.md\n' | classify)" = docs ] || { echo "FAIL: the aot cases lost the classifier" >&2; failures=$((failures + 1)); }
  [ "$(outputs docs false | grep '^aot=')" = "aot=false" ] || { echo "FAIL: outputs does not carry the aot switch" >&2; failures=$((failures + 1)); }
  [ "$(outputs full | grep '^aot=')" = "aot=true" ] || { echo "FAIL: an unasked aot switch is not true" >&2; failures=$((failures + 1)); }
  cases=$((cases + 2))

  # The benchmark harness's tests: what they build or read, and nothing else.
  check_benchmarks() {
    local expected=$1 actual
    shift
    cases=$((cases + 1))
    actual=$(printf '%s\n' "$@" | touches_benchmarks)
    if [ "$actual" != "$expected" ]; then
      echo "FAIL: benchmarks expected $expected, got $actual, for: $*" >&2
      failures=$((failures + 1))
    fi
  }
  check_benchmarks true README.md
  check_benchmarks true benchmarks/REPORT.md
  check_benchmarks true benchmarks/harness/BenchBoard.Harness/Reporting/ReportWriter.cs
  check_benchmarks true benchmarks/apps/equantic-ui/BenchBoard.csproj docs/PRINCIPLES.md
  check_benchmarks true global.json
  check_benchmarks true .github/workflows/ci.yml
  check_benchmarks true .github/workflows/benchmarks.yml
  check_benchmarks true benchmarks/publish-run.sh
  check_benchmarks false docs/PRINCIPLES.md
  check_benchmarks false src/eQuantic.UI.Compiler/CodeGen/CSharpToJsConverter.cs
  check_benchmarks false src/eQuantic.UI.Compiler/README.md extensions/vscode/package.json
  check_benchmarks true
  [ "$(printf 'benchmarks/run.sh\n' | classify)" = docs ] || { echo "FAIL: the benchmark is no longer a document for the scope" >&2; failures=$((failures + 1)); }
  [ "$(outputs docs true false | grep '^benchmarks=')" = "benchmarks=false" ] || { echo "FAIL: outputs does not carry the benchmarks switch" >&2; failures=$((failures + 1)); }
  [ "$(outputs full | grep '^benchmarks=')" = "benchmarks=true" ] || { echo "FAIL: an unasked benchmarks switch is not true" >&2; failures=$((failures + 1)); }
  cases=$((cases + 3))

  # Code, and everything this cannot vouch for.
  check full README.md
  check full src/eQuantic.UI.Compiler/README.md
  check full tests/eQuantic.UI.Web.Tests/Fixtures/notes.md
  check full samples/WalletWeb/README.md
  check full templates/equantic-app/README.md
  check full .github/workflows/ci.yml
  check full .claude/hooks/session-start.sh
  check full .claude/settings.json
  check full scripts/ci-changes.sh
  check full Directory.Build.props
  check full docs/PRINCIPLES.md src/eQuantic.UI.Web/WebRealizer.cs
  check full docs/PRINCIPLES.md extensions/vscode/package.json
  check full assets/readme/web-charts.png
  check full LICENSE
  check_empty

  # The switches: "false" only where the work cannot be affected.
  [ "$(outputs docs | grep '^code=')" = "code=false" ] || { echo "FAIL: docs builds code" >&2; failures=$((failures + 1)); }
  [ "$(outputs docs | grep '^dotnet_tests=')" = "dotnet_tests=true" ] || { echo "FAIL: docs skips the tests that read documents" >&2; failures=$((failures + 1)); }
  [ "$(outputs extension | grep '^dotnet_tests=')" = "dotnet_tests=false" ] || { echo "FAIL: the extension runs the .NET tests" >&2; failures=$((failures + 1)); }
  [ "$(outputs full | grep -c '=false')" -eq 0 ] || { echo "FAIL: full skips something" >&2; failures=$((failures + 1)); }
  # A proved commit turns off every switch there is: as many as a full run turns on.
  [ "$("$0" --proved | grep -c '=false$')" -eq "$(outputs full | grep -c '=true$')" ] || { echo "FAIL: a proved commit runs something" >&2; failures=$((failures + 1)); }
  [ "$("$0" --proved | grep '^scope=')" = "scope=proved" ] || { echo "FAIL: a proved commit does not say so" >&2; failures=$((failures + 1)); }
  cases=$((cases + 6))

  if [ "$failures" -ne 0 ]; then
    echo "ci-changes self-test: $failures of $cases cases failed" >&2
    exit 1
  fi
  echo "ci-changes self-test: $cases cases pass"
}

case "${1:-}" in
  --self-test) self_test ;;
  --proved) outputs proved false false ;;
  "")
    paths=$(cat)
    outputs "$(printf '%s\n' "$paths" | classify)" "$(printf '%s\n' "$paths" | touches_aot)" "$(printf '%s\n' "$paths" | touches_benchmarks)" ;;
  *) echo "usage: scripts/ci-changes.sh [--self-test | --proved] < paths" >&2; exit 2 ;;
esac
