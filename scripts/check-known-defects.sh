#!/usr/bin/env bash
# The open bugs that hold a stable major's tag (#2811).
#
#   scripts/check-known-defects.sh <version>             fail, naming each open bug that holds it
#   scripts/check-known-defects.sh <version> --run <id>  pass at once when that run already passed
#   scripts/check-known-defects.sh --self-test           prove every path against a stub of gh
#
# A release that opens a stable major line (1.0.0, then each major after it) goes out with no known
# defect on what it promises. On 2026-12-23, 88 open bugs of the web and the compiler sat outside the
# 1.0.0 milestone, and nothing would have said so on the day of the tag.
#
# So every open bug holds the tag, whatever its milestone, unless a label says why it does
# not. A bug nobody has read holds it: silence is not a reason. The labels:
#
#   native            the native track, which 1.0 ships as experimental (#324)
#   tooling           this repository's own tests, scripts and CI, which no app meets
#   known limitation  the owner accepted it, in words of their own on the issue, and the release says it
#
# Any other version, a preview or a minor, is answered without a question to GitHub. Every job that
# publishes waits for it, and a person runs it before the tag.
#
# --run is for the workflow that finishes a release by hand. A publish that stopped halfway has packages
# on nuget.org already, so a bug filed since must not keep the rest of them out: the answer the tag's own
# run got stands. A run whose check failed, or never ran, answers nothing, and the bugs are read.
#
# GITHUB_REPOSITORY  owner/name of the repository (set by Actions), eQuantic/equantic-ui by default
# EQ_WORKFLOWS       the workflows the self-test reads, this repository's by default
# GH_TOKEN           a token that may read issues (issues: read), and runs for --run (actions: read)
set -euo pipefail

self="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/$(basename "${BASH_SOURCE[0]}")"

# One line per bug: its number, its labels joined by commas ("-" for none, since an empty field between
# two tabs is no field to `read`), its title. A bug is an issue of type Bug, or one labelled "bug" with no
# type, which is how the bug form filed them before it set the type. What GitHub answers is read again
# here, so a parameter it one day ignored would not turn every open issue into a bug. A title is anyone's
# text and lands in a log, where "##[" opens a command of the runner's anywhere in a line, so it is
# broken. A title never opens a line either, which is where the runner looks for "::".
bugs() {
  local query answer all=""
  for query in type=Bug labels=bug; do
    answer=$(gh api --paginate "repos/$1/issues?state=$2&$query&per_page=100" --jq \
      '.[] | select(.pull_request == null)
           | select(.type.name == "Bug" or (.type == null and any(.labels[]; .name == "bug")))
           | [.number, (([.labels[].name] | join(",")) | if . == "" then "-" else . end), (.title | gsub("##\\["; "# ["))]
           | @tsv') || return 1
    all+="$answer"$'\n'
  done
  awk -F '\t' 'NF && !seen[$1]++' <<< "$all"
}

# The step of ci.yml's known-defects job that runs this script: --run reads its conclusion by this name, and the
# self-test holds the workflow to it.
step="No known defect holds a stable major"

passed_in() {
  STEP="$step" gh api --paginate "repos/$1/actions/runs/$2/jobs?filter=all&per_page=100" --jq \
    '.jobs[].steps[]? | select(.name == env.STEP and .conclusion == "success") | .name'
}

check() {
  local version=$1 run=${2:-} passed
  local repo=${GITHUB_REPOSITORY:-eQuantic/equantic-ui}
  local open closed number labels title held=0 native=0 tooling=0 accepted=0

  # No leading zero: NuGet reads 01.0.0 as 1.0.0, which would then pass as no major at all.
  if [[ ! $version =~ ^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z.-]+)?$ ]]; then
    echo "::error::The argument is not a version, such as 1.0.0." >&2
    return 2
  fi
  if [[ ! $version =~ ^[1-9][0-9]*\.0\.0$ ]]; then
    echo "$version opens no stable major line, so no open bug holds it."
    return 0
  fi

  if [ -n "$run" ]; then
    if ! passed=$(passed_in "$repo" "$run"); then
      echo "::error::Run $run could not be read, so nothing says it had passed for $version." >&2
      return 2
    fi
    if [ -n "$passed" ]; then
      echo "Run $run passed this check for $version before it published, and that answer stands."
      return 0
    fi
  fi

  if ! open=$(bugs "$repo" open); then
    echo "::error::The open bugs of $repo could not be read, so nothing says $version has none." >&2
    return 2
  fi
  # No open bug is the answer this waits for, and also what a renamed type would answer. The closed ones
  # tell the two apart: a repository that ever fixed a bug has some.
  if [ -z "$open" ]; then
    if ! closed=$(bugs "$repo" closed) || [ -z "$closed" ]; then
      echo "::error::$repo answers no bug, open or closed, so the question no longer finds them." >&2
      return 2
    fi
  fi

  while IFS=$'\t' read -r number labels title; do
    [ -n "$number" ] || continue
    case ",$labels," in
      *",known limitation,"*)
        accepted=$((accepted + 1))
        echo "accepted  #$number $title" ;;
      *",native,"*) native=$((native + 1)) ;;
      *",tooling,"*) tooling=$((tooling + 1)) ;;
      *)
        held=$((held + 1))
        echo "holds     #$number $title" ;;
    esac
  done <<< "$open"

  echo "Open bugs: $held hold $version, $accepted accepted as known limitations, $native native, $tooling tooling."
  if [ "$held" -gt 0 ]; then
    echo "::error::$held known defect(s) hold $version. Fix each one, or have the owner accept it on its issue and label it 'known limitation'." >&2
    return 1
  fi
}

# ---- the self-test ---------------------------------------------------------------------------------
# A stub of gh answers the issues as GitHub does, in JSON and through the script's own filter, so the
# filter is proved too. Each case states its exit and the exact bugs it must name as holding the tag.

self_test() {
  local work runs=0 failures=0 workflows=${EQ_WORKFLOWS:-"$(dirname "$self")/../.github/workflows"}
  work=$(mktemp -d)
  trap 'rm -rf "$work"' RETURN
  mkdir -p "$work/bin"
  cat > "$work/bin/gh" <<'STUB'
#!/usr/bin/env bash
set -u
echo "$*" >> "$EQ_STUB/calls"
[ "$1 $2 $4" = "api --paginate --jq" ] || { echo "stub: unexpected call: $*" >&2; exit 3; }
case "$3" in
  "repos/eQuantic/equantic-ui/issues?state=open&type=Bug&per_page=100") file=open ;;
  "repos/eQuantic/equantic-ui/issues?state=closed&type=Bug&per_page=100") file=closed ;;
  "repos/eQuantic/equantic-ui/issues?state=open&labels=bug&per_page=100") file=open-labelled ;;
  "repos/eQuantic/equantic-ui/issues?state=closed&labels=bug&per_page=100") file=closed-labelled ;;
  "repos/eQuantic/equantic-ui/actions/runs/77/jobs?filter=all&per_page=100") file=jobs ;;
  *) echo "stub: unexpected address: $3" >&2; exit 3 ;;
esac
[ -e "$EQ_STUB/$file.down" ] && { echo "gh: Server Error (HTTP 502)" >&2; exit 1; }
jq -r "$5" "$EQ_STUB/$file.json"
STUB
  chmod +x "$work/bin/gh"

  bug() { # bug <number> <title> [label...]: one issue as GitHub answers it
    local number=$1 title=$2
    shift 2
    jq -cn --argjson n "$number" --arg t "$title" \
      '{number: $n, title: $t, type: {name: "Bug"}, labels: [$ARGS.positional[] | {name: .}]}' --args "$@"
  }
  fixture() { # fixture [issue...]: a case's open issues; one closed bug exists unless the case removes it
    rm -rf "$work/case"
    mkdir -p "$work/case"
    { [ $# -eq 0 ] || printf '%s\n' "$@"; } | jq -s . > "$work/case/open.json"
    bug 1 "An old one" | jq -s . > "$work/case/closed.json"
    echo '[]' | tee "$work/case/open-labelled.json" > "$work/case/closed-labelled.json"
  }
  fail() {
    echo "FAIL $1" >&2
    sed 's/^/  | /' "$work/out" >&2
    failures=$((failures + 1))
  }
  ran() { # ran <conclusion>: the tag's run, whose publish job's step ended so
    jq -n --arg s "$step" --arg c "$1" \
      '{jobs: [{name: "pack"}, {name: "publish-nuget", steps: [{name: "Set up job", conclusion: "success"}, {name: $s, conclusion: $c}]}]}' \
      > "$work/case/jobs.json"
  }
  expect() { # expect <name> <version> <exit> <the numbers that hold it> [--run <id>]
    local name=$1 version=$2 want_exit=$3 want=$4 got_exit=0 got
    shift 4
    runs=$((runs + 1))
    PATH="$work/bin:$PATH" EQ_STUB="$work/case" GITHUB_REPOSITORY="eQuantic/equantic-ui" \
      bash "$self" "$version" "$@" > "$work/out" 2>&1 || got_exit=$?
    got=$(sed -n 's/^holds  *#\([0-9]*\) .*/\1/p' "$work/out" | tr '\n' ' ' | sed 's/ $//')
    if [ "$got_exit" != "$want_exit" ] || [ "$got" != "$want" ]; then
      fail "$name: exit $got_exit (want $want_exit), held by [$got] (want [$want])"
    else
      echo "ok   $name"
    fi
  }
  says() { # says <text>: the last case printed it
    grep -qF -- "$1" "$work/out" || fail "the last case does not say: $1"
  }

  : > "$work/out"
  fixture "$(bug 11 "A click reads the old state")" "$(bug 12 "A header is cut" bug)"
  expect "a bug nobody placed holds the tag, and so does one with another label" 1.0.0 1 "11 12"
  expect "the next major is held as 1.0.0 is" 2.0.0 1 "11 12"
  expect "a major of two digits is held too" 10.0.0 1 "11 12"
  expect "a preview of the major is not held" 1.0.0-preview.1 0 ""
  expect "a minor of the line is not held" 1.1.0 0 ""
  expect "a patch of the line is not held" 1.0.1 0 ""
  expect "a 0.x is no stable major" 0.4.0 0 ""
  expect "a tag's name is no version" v1.0.0 2 ""
  expect "a leading zero does not hide a major" 01.0.0 2 ""
  expect "nor does one in the minor" 1.00.0 2 ""

  rm -f "$work/case/calls"
  expect "a version that is not held passes" 0.3.0-preview.3 0 ""
  [ ! -e "$work/case/calls" ] || fail "a version that is not held asked GitHub"

  fixture "$(bug 21 "A camera frame tears" native)" "$(bug 22 "A test times out" tooling)" \
    "$(bug 23 "A wide table scrolls twice" bug "known limitation")"
  expect "a bug whose label says why does not hold it" 1.0.0 0 ""
  says "accepted  #23 A wide table scrolls twice"
  says "0 hold 1.0.0, 1 accepted as known limitations, 1 native, 1 tooling"

  fixture "$(bug 31 "A label that only looks like one" "native-looking" "not tooling")"
  expect "a label that contains a reason's name is not that reason" 1.0.0 1 "31"

  fixture "$(bug 41 "A task" | jq -c '.type.name = "Task"')" "$(bug 42 "No type" | jq -c '.type = null')"
  expect "an issue that is no bug does not hold it" 1.0.0 0 ""

  fixture "$(bug 43 "Answered to both questions" bug)"
  {
    bug 43 "Answered to both questions" bug
    bug 44 "Reported through the form" bug | jq -c '.type = null'
    bug 45 "A task about a bug" bug | jq -c '.type.name = "Task"'
    bug 46 "A pull request" bug | jq -c '.type = null | .pull_request = {}'
  } | jq -s . > "$work/case/open-labelled.json"
  expect "a bug a person reported with no type holds it, and each is named once" 1.0.0 1 "43 44"
  : > "$work/case/open-labelled.down"
  expect "a second question that cannot be read is no pass" 1.0.0 2 ""

  fixture "$(bug 51 "::error::A title that is a command ##[error]of the runner")"
  expect "a title that is a command of the runner's still holds it" 1.0.0 1 "51"
  if grep -qE '^::error::A title|##\[' "$work/out"; then fail "a title reached the log as a command"; fi

  fixture
  expect "no open bug, in a repository that closed some, is what the tag waits for" 1.0.0 0 ""

  fixture
  echo '[]' > "$work/case/closed.json"
  expect "no bug at all, open or closed, is a question that finds nothing" 1.0.0 2 ""

  fixture "$(bug 61 "Never read")"
  : > "$work/case/open.down"
  expect "open bugs that cannot be read are no pass" 1.0.0 2 ""

  fixture
  : > "$work/case/closed.down"
  expect "no open bug is no pass while the closed ones cannot be read" 1.0.0 2 ""

  fixture "$(bug 71 "Filed after half the packages were out")"
  ran success
  expect "a release its own run let through is finished" 1.0.0 0 "" --run 77
  ran failure
  expect "a run whose check failed answers nothing" 1.0.0 1 "71" --run 77
  ran skipped
  expect "a run whose check never ran answers nothing" 1.0.0 1 "71" --run 77
  : > "$work/case/jobs.down"
  expect "a run that cannot be read is no pass" 1.0.0 2 "" --run 77
  expect "a run's id is a number" 1.0.0 2 "" --run "77/x"

  # Nothing is published before the answer. In ci.yml the step, by the name --run reads, is in the job
  # that both publishing jobs need. publish-github runs under always(), so its condition names the result
  # too. publish-release.yml has one job, where the step comes before the login.
  : > "$work/out"
  local ci=$workflows/ci.yml by_hand=$workflows/publish-release.yml asked login job
  block() { awk -v job="  $1:" '$0 == job { on = 1; next } /^  [^ #]/ { on = 0 } on' "$ci" > "$work/block"; }
  block known-defects
  grep -qxF -- "      - name: $step" "$work/block" || fail "ci.yml's known-defects job has no step '$step'"
  for job in publish-github publish-nuget; do
    block "$job"
    grep -qE '^    needs: \[.*known-defects' "$work/block" || fail "ci.yml's $job does not wait for known-defects"
  done
  block publish-github
  grep -qF "&& needs.known-defects.result == 'success'" "$work/block" \
    || fail "ci.yml's publish-github runs whatever known-defects answered"
  asked=$(grep -nF -- "- name: $step" "$by_hand" | cut -d: -f1) || true
  login=$(grep -nF -- "- name: Log in to nuget.org" "$by_hand" | cut -d: -f1) || true
  [[ $asked =~ ^[0-9]+$ && $login =~ ^[0-9]+$ ]] && [ "$asked" -lt "$login" ] \
    || fail "publish-release.yml does not run '$step' once, before its one login to nuget.org"

  [ "$failures" -eq 0 ] || { echo "check-known-defects.sh: $failures failure(s) in $runs cases" >&2; return 1; }
  echo "check-known-defects.sh: $runs cases hold"
}

case "${1:-}" in
  --self-test) self_test ;;
  "") echo "usage: scripts/check-known-defects.sh <version> [--run <id>] | --self-test" >&2; exit 2 ;;
  *)
    if [ $# -eq 1 ]; then
      check "$1"
    elif [ $# -eq 3 ] && [ "$2" = --run ] && [[ $3 =~ ^[0-9]+$ ]]; then
      check "$1" "$3"
    else
      echo "::error::usage: scripts/check-known-defects.sh <version> [--run <id>], and a run's id is a number." >&2
      exit 2
    fi ;;
esac
