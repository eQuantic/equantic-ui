#!/usr/bin/env bash
# Runs scripts/publish-packages.sh against a stub of the push and of nuget.org's package index, and
# asserts every promise of openspec/specs/release-publishing (#759).
#
# The jobs that publish run only on a `v*` tag or by hand, so without this nothing would run the
# loop until the day a release depends on it, which is the day 0.2.0-preview.61 found the old one
# could not finish. CI's publish-packages job runs this on every pull request and on main.
#
#   ./scripts/check-publish-packages.sh
#
# PUBLISH_BASH  the shell the script under test runs in (`bash`). Both workflows publish on Linux
#               (#2184), and the script keeps to bash 3.2 for a person who runs it on a Mac, whose
#               /bin/bash that is: PUBLISH_BASH=/bin/bash on a Mac proves it.
#
# The stub `dotnet` records every push and answers from a plan written per package: one outcome a
# line (ok, 409, 500, 403, and taken-500 for a push nuget.org took before it answered 500), the
# last one repeating. The stub `sleep` records what it was asked to
# wait and returns at once, so the real waits are asserted without being waited. The index is a
# directory of JSON documents read through file://.
#
# Controls keep the check honest: each one breaks the script in one way a release has met or could
# meet, and the case that guards that promise has to fail on it. A control whose edit changed
# nothing fails too, or a renamed line would turn the control into a pass that proves nothing.
set -uo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
shell=${PUBLISH_BASH:-bash}
version=9.9.9-check.1
key=check-key-never-printed

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# --- the fixture -------------------------------------------------------------------------------

# A fresh fixture in $fx: empty packages, an empty index, the two stubs and their records.
fixture() {
  fx="$work/$1"
  rm -rf "$fx"
  mkdir -p "$fx/packages" "$fx/index" "$fx/stub" "$fx/plan"
  : > "$fx/calls"; : > "$fx/sleeps"; : > "$fx/arguments"
  cat > "$fx/stub/dotnet" <<'STUB'
#!/usr/bin/env bash
# Stands in for `dotnet nuget push <file> --source <url> --api-key <key> --skip-duplicate`.
here="$(cd "$(dirname "$0")/.." && pwd)"
file=$(basename "$3")
echo "$file" >> "$here/calls"
printf '%s\n' "$*" >> "$here/arguments"
calls=$(grep -cxF "$file" "$here/calls")
outcome=ok
if [ -f "$here/plan/$file" ]; then
  outcome=$(sed -n "${calls}p" "$here/plan/$file")
  [ -n "$outcome" ] || outcome=$(tail -n 1 "$here/plan/$file")
fi
echo "Pushing $file to 'https://www.nuget.org/api/v2/package'..."
echo "  PUT https://www.nuget.org/api/v2/package/"
case "$outcome" in
  ok)
    echo "  Created https://www.nuget.org/api/v2/package/ 578ms"
    echo "Your package was pushed."
    ;;
  409)
    echo "  Conflict https://www.nuget.org/api/v2/package/ 297ms"
    echo "Package '$3' already exists at feed 'https://www.nuget.org/api/v2/package'."
    ;;
  500|taken-500)
    if [ "$outcome" = taken-500 ]; then
      # The fixture's ids have no dot, so the id ends at the first one and the version follows.
      id=${file%%.*}; rest=${file#*.}
      mkdir -p "$here/index/$(printf '%s' "$id" | tr '[:upper:]' '[:lower:]')"
      printf '{"versions":["%s"]}' "${rest%.nupkg}" > "$here/index/$(printf '%s' "$id" | tr '[:upper:]' '[:lower:]')/index.json"
    fi
    echo "  InternalServerError https://www.nuget.org/api/v2/package/ 65ms"
    echo "error: Response status code does not indicate success: 500 (Internal Server Error)."
    exit 1
    ;;
  403)
    echo "  Forbidden https://www.nuget.org/api/v2/package/ 120ms"
    echo "error: Response status code does not indicate success: 403 (The specified API key is invalid, has expired, or does not have permission to access the specified package.)."
    exit 1
    ;;
  *) echo "stub: unknown outcome '$outcome'" >&2; exit 99 ;;
esac
STUB
  cat > "$fx/stub/sleep" <<'STUB'
#!/usr/bin/env bash
echo "$1" >> "$(cd "$(dirname "$0")/.." && pwd)/sleeps"
STUB
  chmod +x "$fx/stub/dotnet" "$fx/stub/sleep"
}

# package <id> [listed|elsewhere]: a package of the release, which the index lists at the release's
# version, lists only at another one, or has never seen.
package() {
  : > "$fx/packages/$1.$version.nupkg"
  local lower
  lower=$(printf '%s' "$1" | tr '[:upper:]' '[:lower:]')
  case "${2:-}" in
    listed) mkdir -p "$fx/index/$lower"; printf '{"versions":["0.1.0","%s"]}' "$version" > "$fx/index/$lower/index.json" ;;
    elsewhere) mkdir -p "$fx/index/$lower"; printf '{"versions":["0.1.0","%s0"]}' "$version" > "$fx/index/$lower/index.json" ;;
  esac
}

# plan <id> <outcome...>: what the push of that package answers, call after call.
plan() {
  local id=$1; shift
  printf '%s\n' "$@" > "$fx/plan/$id.$version.nupkg"
}

# publish [package-id ...]: runs the script under test over the fixture. Sets $status, and leaves
# what it printed in $fx/output. The key is the fixture's own ($handed), never one the caller's
# environment happens to export.
handed=$key
publish() {
  PATH="$fx/stub:$PATH" NUGET_API_KEY=$handed PUBLISH_INDEX="file://$fx/index" \
    PUBLISH_WAITS="30 60 120 240" PUBLISH_PAUSE=15 PUBLISH_SOURCE="" \
    "$shell" "$script" "$fx/packages" "$version" "$@" > "$fx/output" 2>&1
  status=$?
}

calls() { tr '\n' ' ' < "$fx/calls" | sed "s/\.$version\.nupkg//g; s/ $//"; }
sleeps() { tr '\n' ' ' < "$fx/sleeps" | sed 's/ $//'; }

# --- the cases: each prints one line per broken promise, and nothing when it holds ---------------

problem() { echo "$case_name: $1"; }
expect() { [ "$2" = "$3" ] || problem "$1: expected '$3', got '$2'"; }

case_listed_is_skipped() {
  case_name="a package nuget.org already lists is not pushed again"
  fixture listed
  package Alpha listed; package Beta; package Gamma listed; package Delta elsewhere; package Epsilon
  publish
  expect "exit" "$status" 0
  expect "pushes" "$(calls)" "Beta Delta Epsilon"
  grep -q 'listed on nuget.org already: 2' "$fx/output" || problem "the summary does not count the two listed"
}

case_failed_push_is_tried_again() {
  case_name="a push that fails for a reason outside the package is tried again"
  fixture again
  package Alpha; package Beta
  plan Alpha 500 500 ok
  publish
  expect "exit" "$status" 0
  # Every package once, then Alpha alone after a wait, and again after a longer one.
  expect "pushes" "$(calls)" "Alpha Beta Alpha Alpha"
  expect "waits" "$(sleeps)" "15 30 60"
}

case_waits_are_shared_by_the_list() {
  case_name="a feed that fails everything still lets the list finish, on one schedule of waits"
  # Five rounds over the three, and each wait spent ONCE: a schedule per package would wait
  # 30 + 60 + 120 + 240 seconds for Alpha before Beta was tried at all, 50 times over in a release.
  fixture outage
  package Alpha; package Beta; package Gamma
  plan Alpha 500; plan Beta 500; plan Gamma 500
  publish
  expect "exit" "$status" 1
  expect "pushes" "$(calls)" "Alpha Beta Gamma Alpha Beta Gamma Alpha Beta Gamma Alpha Beta Gamma Alpha Beta Gamma"
  expect "waits" "$(sleeps)" "15 15 30 15 15 60 15 15 120 15 15 240 15 15"
  grep -q 'Not pushed after every try: Alpha Beta Gamma\.' "$fx/output" || problem "the failure does not name the three"
}

case_taken_before_the_failure_is_not_pushed_twice() {
  case_name="a package nuget.org took before it answered 500 is not pushed again"
  fixture taken
  package Alpha; package Beta
  plan Alpha taken-500
  publish
  expect "exit" "$status" 0
  expect "pushes" "$(calls)" "Alpha Beta"
  expect "waits" "$(sleeps)" "15 30"
  grep -q 'on nuget.org after all: Alpha' "$fx/output" || problem "the log does not say Alpha was there after all"
}

case_goes_on_and_fails_at_the_end() {
  case_name="publishing goes on after a package it could not push and fails at the end"
  fixture goes-on
  package Alpha; package Beta; package Gamma
  plan Beta 500
  publish
  expect "exit" "$status" 1
  expect "pushes" "$(calls)" "Alpha Beta Gamma Beta Beta Beta Beta"
  expect "waits" "$(sleeps)" "15 15 30 60 120 240"
  grep -q 'Not pushed after every try: Beta\.' "$fx/output" || problem "the failure does not name Beta alone"
}

case_refused_push_is_not_tried_again() {
  case_name="a push refused for the key is not tried again, and the list goes on"
  # A key whose scope lacks one package: that one is refused once, and the rest go through.
  fixture key
  package Alpha; package Beta; package Gamma
  plan Beta 403
  publish
  expect "exit" "$status" 1
  expect "pushes" "$(calls)" "Alpha Beta Gamma"
  expect "waits" "$(sleeps)" "15 15"
  grep -q 'refused the key (401 or 403), and these were not tried again: Beta\.' "$fx/output" || problem "the failure does not name Beta as refused"
  # An expired key: every package is refused once, with no wait spent on any.
  fixture expired
  package Alpha; package Beta
  plan Alpha 403; plan Beta 403
  publish
  expect "exit with an expired key" "$status" 1
  expect "pushes with an expired key" "$(calls)" "Alpha Beta"
  expect "waits with an expired key" "$(sleeps)" "15"
}

case_stray_version_is_refused() {
  case_name="a package at another version is refused, not left out"
  fixture stray
  package Alpha; package Beta
  : > "$fx/packages/Gamma.1.0.0.nupkg"
  publish
  expect "exit" "$status" 1
  expect "pushes" "$(calls)" ""
  grep -q 'Gamma.1.0.0.nupkg' "$fx/output" || problem "the failure does not name the stray package"
}

case_version_is_found_as_nuget_packs_it() {
  case_name="a package is found by the version as NuGet packs it"
  # Each row is a version as a release is given it, the version `dotnet pack` wrote in the file's
  # name for it, and the one the index lists. All measured, none reasoned: no build metadata, three
  # parts at least, a fourth only when it is not zero, no leading zero, and lower case in the index.
  local release=$version row typed packed listed
  for row in \
    "9.9.9-CHECK.1+build.7 9.9.9-CHECK.1 9.9.9-check.1" \
    "1.0 1.0.0 1.0.0" \
    "1.02.0-rc.1 1.2.0-rc.1 1.2.0-rc.1" \
    "2.0.0.0 2.0.0 2.0.0" \
    "1.2.3.4 1.2.3.4 1.2.3.4" \
    "0.2.0-preview.61 0.2.0-preview.61 0.2.0-preview.61"; do
    set -- $row
    typed=$1; packed=$2; listed=$3
    fixture packed
    : > "$fx/packages/Alpha.$packed.nupkg"; : > "$fx/packages/Beta.$packed.nupkg"
    mkdir -p "$fx/index/alpha"
    printf '{"versions":["0.1.0","%s"]}' "$listed" > "$fx/index/alpha/index.json"
    version=$typed
    publish
    expect "exit for $typed" "$status" 0
    expect "pushes for $typed" "$(tr '\n' ' ' < "$fx/calls")" "Beta.$packed.nupkg "
    : > "$fx/calls"
    publish Beta
    version=$release
    expect "exit for $typed with an id" "$status" 0
    expect "pushes for $typed with an id" "$(tr '\n' ' ' < "$fx/calls")" "Beta.$packed.nupkg "
  done
}

case_given_ids_only() {
  case_name="the packages it was given, and no other"
  fixture given
  package Alpha; package Beta; package Gamma
  publish Gamma Alpha
  expect "exit" "$status" 0
  expect "pushes" "$(calls)" "Gamma Alpha"
}

case_unknown_id_is_refused_first() {
  case_name="a package id the run did not build is refused before anything is pushed"
  fixture unknown
  package Alpha; package Beta
  publish Alpha Missing
  expect "exit" "$status" 1
  expect "pushes" "$(calls)" ""
  grep -q 'Missing' "$fx/output" || problem "the failure does not name the id"
  publish '../Alpha'
  expect "exit for a path" "$status" 2
  expect "pushes after a path" "$(calls)" ""
}

case_duplicate_counts_as_pushed() {
  case_name="a package pushed a moment ago and not listed yet counts as pushed"
  fixture duplicate
  package Alpha; package Beta
  plan Alpha 409
  publish
  expect "exit" "$status" 0
  expect "pushes" "$(calls)" "Alpha Beta"
}

case_key_is_handed_over_and_never_printed() {
  case_name="the key reaches the client and no log"
  fixture printed
  package Alpha
  plan Alpha 500 ok
  publish
  expect "exit" "$status" 0
  grep -q -- "--api-key $key --skip-duplicate" "$fx/arguments" || problem "the client was not handed the key with --skip-duplicate"
  if grep -qF "$key" "$fx/output"; then problem "the key is in the output"; fi
}

case_nothing_to_publish_fails() {
  case_name="a run with no package at the version, or no key, pushes nothing and fails"
  fixture nothing
  publish
  expect "exit with no package" "$status" 1
  package Alpha
  handed=""
  publish
  handed=$key
  expect "exit with no key" "$status" 1
  expect "pushes" "$(calls)" ""
}

run_cases() {
  script=$1
  case_listed_is_skipped
  case_failed_push_is_tried_again
  case_waits_are_shared_by_the_list
  case_taken_before_the_failure_is_not_pushed_twice
  case_goes_on_and_fails_at_the_end
  case_refused_push_is_not_tried_again
  case_stray_version_is_refused
  case_version_is_found_as_nuget_packs_it
  case_given_ids_only
  case_unknown_id_is_refused_first
  case_duplicate_counts_as_pushed
  case_key_is_handed_over_and_never_printed
  case_nothing_to_publish_fails
}

# --- the script as it is ---------------------------------------------------------------------------

failures=0
real="$root/scripts/publish-packages.sh"
problems=$(run_cases "$real")
if [ -n "$problems" ]; then
  echo "$problems" | sed 's/^/FAIL: /' >&2
  failures=$((failures + $(echo "$problems" | wc -l)))
else
  echo "ok: every promise holds for scripts/publish-packages.sh under $("$shell" --version | head -n 1)"
fi

# --- the controls ----------------------------------------------------------------------------------

# control <what it breaks> <the case that must fail> <sed expression>
control() {
  local broken="$work/control.sh"
  sed -e "$3" "$real" > "$broken"
  if cmp -s "$real" "$broken"; then
    echo "FAIL: the control '$1' changed nothing: its edit no longer matches the script" >&2
    failures=$((failures + 1))
    return
  fi
  # Collected whole, then matched in the shell: under pipefail a `grep -q` that stops at its first
  # match fails the pipeline, and every control would read as a pass that should have failed.
  local found
  found=$(run_cases "$broken")
  case $'\n'"$found" in
    *$'\n'"$2:"*) echo "ok: a script that $1 fails '$2'" ;;
    *)
      echo "FAIL: a script that $1 passes '$2'" >&2
      failures=$((failures + 1))
      ;;
  esac
}

control "stops at the first package it cannot push" \
  "publishing goes on after a package it could not push and fails at the end" \
  's/^      \*) again="\$again\$package"\$.\\n. ;;$/      *) echo "stopped on $id"; exit 1 ;;/'
control "pushes what nuget.org already lists" \
  "a package nuget.org already lists is not pushed again" \
  's/^listed() {$/listed() { return 1/'
control "tries a refused key again" \
  "a push refused for the key is not tried again, and the list goes on" \
  's/^    return 2$/    return 1/'
control "stops at a refused key" \
  "a push refused for the key is not tried again, and the list goes on" \
  's/^      2) refused="\$refused \$id" ;;$/      2) echo "refused on $id"; exit 1 ;;/'
control "leaves out a package at another version" \
  "a package at another version is refused, not left out" \
  's/^      \*) strays="\$strays \${file##\*\/}" ;;$/      *) : ;;/'
control "reads the index for the version as it was typed" \
  "a package is found by the version as NuGet packs it" \
  's/^listed_version=.*$/listed_version=$version/'
control "looks for a package's file by the version as it was typed" \
  "a package is found by the version as NuGet packs it" \
  's/^if ! packed=\$(normalized "\$version"); then$/packed=$version; if false; then/'
control "tries again without waiting" \
  "a push that fails for a reason outside the package is tried again" \
  's/^    sleep "\$delay"$/    :/'
control "pushes again what nuget.org took before it failed" \
  "a package nuget.org took before it answered 500 is not pushed again" \
  's/^    if listed "\$id"; then$/    if [ "$round" -eq 1 ] \&\& listed "$id"; then/'
control "prints the key" \
  "the key reaches the client and no log" \
  's/^  \[ "\$status" -eq 0 \] && return 0$/  echo "key $NUGET_API_KEY"; [ "$status" -eq 0 ] \&\& return 0/'

# --- the workflows that publish ----------------------------------------------------------------------

# Every job that runs scripts/publish-packages.sh gets its key from nuget.org's trusted publishing,
# for that run, and no workflow reads one from the secrets (#1224): a stored key expires, and
# 0.2.0-preview.66's tag run met nuget.org's 403 on all 52 packages because it had. The login is
# NuGet/login, its token needs `id-token: write`, and the policy for each workflow names the `nuget`
# environment, so a job missing any of the three is refused a key on the day of a release.

# jobs_running_the_script <workflow>: the jobs, each from its `  <id>:` line, whose steps run the
# script. A line at the left margin ends a block, so `on:` and `permissions:` are no job's.
jobs_running_the_script() {
  awk '
    function flush() { if (job != "" && runs) printf "%s", block; job = ""; block = ""; runs = 0 }
    /^  [A-Za-z0-9_-]+:[[:space:]]*$/ { flush(); job = $0; block = $0 "\n"; next }
    /^[^ #]/ { flush(); next }
    job != "" { block = block $0 "\n"; if ($0 ~ /scripts\/publish-packages\.sh/) runs = 1 }
    END { flush() }
  ' "$1"
}

# workflow_permissions <workflow>: the top-level `permissions:` block, which a job without its own
# inherits.
workflow_permissions() {
  awk '/^permissions:/ { on = 1; next } /^[^ #]/ { on = 0 } on' "$1"
}

# login_step_id <job block>: the `id:` of the step that uses NuGet/login, empty when it has none.
login_step_id() {
  printf '%s' "$1" | awk '
    /^      - / { id = "" }
    /^      (- )?  ?id:/ { sub(/.*id:[[:space:]]*/, ""); id = $0 }
    /^      (- )?  ?uses: NuGet\/login@/ { print id; exit }
  '
}

# check_workflow <workflow> <name>: prints one line per broken promise, nothing when they hold.
check_workflow() {
  local file=$1 name=$2 jobs login granted
  jobs=$(jobs_running_the_script "$file")
  if [ -z "$jobs" ]; then
    echo "$name: no job runs scripts/publish-packages.sh, so nothing here publishes"
    return
  fi
  # A comment may name the secret, as this one does. Only a line that is not one reads it.
  if grep -v '^[[:space:]]*#' "$file" | grep -q 'secrets\.NUGET_API_KEY'; then
    echo "$name: reads a stored key, secrets.NUGET_API_KEY, which expires"
  fi
  case "$jobs" in *'uses: NuGet/login@'*) ;; *) echo "$name: the job that publishes does not log in with NuGet/login" ;; esac
  login=$(login_step_id "$jobs")
  case "$jobs" in
    *"NUGET_API_KEY: \${{ steps.${login:-<no id>}.outputs.NUGET_API_KEY }}"*) ;;
    *) echo "$name: the push does not take its key from the login step" ;;
  esac
  case $'\n'"$jobs" in *$'\n    environment: nuget'$'\n'*) ;; *) echo "$name: the job that publishes does not run in the nuget environment" ;; esac
  # A job's own `permissions:` replaces the workflow's whole, so the workflow's grant counts only
  # for a job that declares none.
  case $'\n'"$jobs" in
    *$'\n    permissions:'*) granted=$jobs ;;
    *) granted=$jobs$'\n'$(workflow_permissions "$file") ;;
  esac
  case "$granted" in
    *'id-token: write'*) ;;
    *) echo "$name: neither the job nor the workflow grants id-token: write" ;;
  esac
}

workflows="$root/.github/workflows"
problems=$( { check_workflow "$workflows/ci.yml" ci.yml; check_workflow "$workflows/publish-release.yml" publish-release.yml; } )
if [ -n "$problems" ]; then
  echo "$problems" | sed 's/^/FAIL: /' >&2
  failures=$((failures + $(echo "$problems" | wc -l)))
else
  echo "ok: both workflows that publish log in through trusted publishing and read no stored key"
fi

# workflow_control <what it breaks> <workflow> <the line that must fail> <sed expression>: the same
# kind of control as the script's, over a broken copy of a workflow.
workflow_control() {
  local real_workflow="$workflows/$2" broken="$work/$2" found
  sed -e "$4" "$real_workflow" > "$broken"
  if cmp -s "$real_workflow" "$broken"; then
    echo "FAIL: the control '$1' changed nothing: its edit no longer matches $2" >&2
    failures=$((failures + 1))
    return
  fi
  found=$(check_workflow "$broken" "$2")
  case $'\n'"$found" in
    *$'\n'"$2: $3"*) echo "ok: a $2 that $1 fails" ;;
    *)
      echo "FAIL: a $2 that $1 passes" >&2
      failures=$((failures + 1))
      ;;
  esac
}

workflow_control "pushes with a stored key" ci.yml "reads a stored key" \
  's/NUGET_API_KEY: \${{ steps\.nuget\.outputs\.NUGET_API_KEY }}/NUGET_API_KEY: ${{ secrets.NUGET_API_KEY }}/'
workflow_control "never logs in" ci.yml "the job that publishes does not log in" \
  's/uses: NuGet\/login@/uses: NuGet\/elsewhere@/'
workflow_control "publishes outside the nuget environment" publish-release.yml "the job that publishes does not run in the nuget environment" \
  's/^    environment: nuget$/    environment: release/'
workflow_control "grants no OIDC token" publish-release.yml "neither the job nor the workflow grants id-token: write" \
  's/^  id-token: write.*$/  id-token: none/'
workflow_control "gives the job permissions of its own without the token" publish-release.yml \
  "neither the job nor the workflow grants id-token: write" \
  's/^    environment: nuget$/    environment: nuget\
    permissions:\
      contents: read/'
workflow_control "pushes with another step's key" ci.yml "the push does not take its key from the login step" \
  's/^        id: nuget$/        id: login/'

# The other way round: a comment that names the secret reads nothing, and must not fail the guard.
sed -e 's/^      # No key is stored: a stored one expires/      # secrets.NUGET_API_KEY is gone: a stored one expires/' \
  "$workflows/ci.yml" > "$work/ci.yml"
if cmp -s "$workflows/ci.yml" "$work/ci.yml"; then
  echo "FAIL: the comment control changed nothing: its edit no longer matches ci.yml" >&2
  failures=$((failures + 1))
elif found=$(check_workflow "$work/ci.yml" ci.yml); [ -n "$found" ]; then
  echo "FAIL: a ci.yml that names the stored key in a comment fails: $found" >&2
  failures=$((failures + 1))
else
  echo "ok: a ci.yml that names the stored key in a comment only passes"
fi

# --- the extension ------------------------------------------------------------------------------------

# The extension reaches the Marketplace through its trusted publishing in the same way (#1271): the
# job's OIDC token is exchanged for a credential that lives fifteen minutes, with `vsce publish
# --oidc`, which never falls back to a stored one. A secret read by that job is a credential that
# expires or leaks, and the Marketplace retires its personal access tokens on 2026-12-01.

# extension_job <workflow>: the publish-extension job's block, empty when the workflow has none.
extension_job() {
  awk '
    /^  publish-extension:[[:space:]]*$/ { on = 1; print; next }
    on && (/^  [A-Za-z0-9_-]+:[[:space:]]*$/ || /^[^ #]/) { exit }
    on
  ' "$1"
}

# check_extension <workflow>: prints one line per broken promise, nothing when they hold.
check_extension() {
  local job
  job=$(extension_job "$1")
  if [ -z "$job" ]; then
    echo "ci.yml: there is no publish-extension job"
    return
  fi
  if printf '%s\n' "$job" | grep -v '^[[:space:]]*#' | grep -q 'secrets\.'; then
    echo "ci.yml: publish-extension reads a stored credential"
  fi
  if ! printf '%s\n' "$job" | grep -v '^[[:space:]]*#' | grep -q 'vsce publish .*--oidc'; then
    echo "ci.yml: publish-extension does not publish with --oidc"
  fi
  # The job can mint the token the Marketplace takes, so it runs no package's install script.
  if ! printf '%s\n' "$job" | grep -v '^[[:space:]]*#' | grep -q 'npm ci .*--ignore-scripts'; then
    echo "ci.yml: publish-extension runs install scripts beside its token"
  fi
  # A comment may name the permission, as the job's own does. Only the grant counts.
  if ! printf '%s\n' "$job" | grep -q '^      id-token: write$'; then
    echo "ci.yml: publish-extension is not granted id-token: write"
  fi
}

problems=$(check_extension "$workflows/ci.yml")
if [ -n "$problems" ]; then
  echo "$problems" | sed 's/^/FAIL: /' >&2
  failures=$((failures + $(echo "$problems" | wc -l)))
else
  echo "ok: the extension publishes through trusted publishing and reads no stored credential"
fi

# extension_control <what it breaks> <the line that must fail> <sed expression>
extension_control() {
  local broken="$work/ci-extension.yml" found
  sed -e "$3" "$workflows/ci.yml" > "$broken"
  if cmp -s "$workflows/ci.yml" "$broken"; then
    echo "FAIL: the control '$1' changed nothing: its edit no longer matches ci.yml" >&2
    failures=$((failures + 1))
    return
  fi
  found=$(check_extension "$broken")
  case $'\n'"$found" in
    *$'\n'"ci.yml: $2"*) echo "ok: an extension job that $1 fails" ;;
    *)
      echo "FAIL: an extension job that $1 passes" >&2
      failures=$((failures + 1))
      ;;
  esac
}

extension_control "publishes with a stored token" "publish-extension reads a stored credential" \
  's/^        run: extensions\/vscode\/node_modules\/\.bin\/vsce publish --packagePath equantic-ui\.vsix --oidc$/        env:\
          VSCE_PAT: ${{ secrets.VSCE_PAT }}\
        run: extensions\/vscode\/node_modules\/.bin\/vsce publish --packagePath equantic-ui.vsix/'
extension_control "publishes without --oidc" "publish-extension does not publish with --oidc" \
  's/--packagePath equantic-ui\.vsix --oidc$/--packagePath equantic-ui.vsix --azure-credential/'
extension_control "runs install scripts" "publish-extension runs install scripts beside its token" \
  's/^        run: npm ci --no-audit --no-fund --ignore-scripts$/        run: npm ci --no-audit --no-fund/'
extension_control "is granted no OIDC token" "publish-extension is not granted id-token: write" \
  '/^  publish-extension:/,/^  publish-nuget:/s/^      id-token: write$/      id-token: none/'

if [ "$failures" -gt 0 ]; then
  echo "check-publish-packages.sh: $failures failure(s)" >&2
  exit 1
fi
echo "check-publish-packages.sh: the script and the workflows hold, and each control fails the case that guards it"
