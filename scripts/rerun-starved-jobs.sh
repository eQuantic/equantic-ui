#!/usr/bin/env bash
# The jobs of a CI run that no runner took, run again (#2184).
#
#   scripts/rerun-starved-jobs.sh <run id>             rerun its failed jobs when every rule below holds
#   scripts/rerun-starved-jobs.sh --dry-run <run id>   say what it would do, and rerun nothing
#   scripts/rerun-starved-jobs.sh --self-test          prove every path against a stub of gh
#
# GitHub's hosted macOS arm64 pool sometimes gives a job no runner at all. The job ends cancelled, its
# check run says "The job was not acquired by Runner of type hosted even after multiple attempts", and
# the run fails for a reason outside the tree: 0.2.0-preview.80's tag run (48576014993) and main's push
# run of the same commit (48575871151) lost their macOS jobs that way, and .79's runs were rerun by
# hand. The jobs that run on a Mac are asked for again inside the run (#2678), so what reaches this is a
# run whose asks all went without, one whose other starved job has a single ask, as a tag's template
# gate does, or one that passed at a later ask, which GitHub calls failed too and which owes nothing. .github/workflows/rerun-starved-jobs.yml runs this when a run of the CI on a push or by hand
# fails, and it asks for the failed jobs again (`gh run rerun --failed`) only when all of these hold:
#
#   - the run has completed, and ran on a push or by hand: a pull request's run is replaced by its next
#     push, and a merge group's run is one the queue has already dropped;
#   - its attempt is below 4, so a run is rerun three times at most;
#   - at least one job failed, and every job that failed (failure, cancelled or timed_out) was starved:
#     its check run's annotations say it "was not acquired by Runner". A red test is never rerun. An ask
#     for a Mac, `<job>, ask <n>`, that no runner took is not a job that failed: the job of that name read
#     them all (scripts/mac-asks.sh), and says those words only when every one went without. An ask that
#     ended any other way is a job a runner took, and is held to the rule itself: the job that reads the
#     asks can be starved too, and then nothing else says that the test was red. In the same way
#     `build-packages` says them when no runner took `pack`, whose packages it checks;
#   - nothing published: publish-nuget, publish-github and release-github are each absent or skipped. A
#     publish that stopped halfway is finished by hand from its own run, never replayed (CLAUDE.md,
#     Version Management);
#   - a run of a push to main is of main's head: main's runs share one concurrency group, in
#     which a run that starts cancels any other that waits, so a rerun of an older head could cancel the
#     newer run (#1378, #2679).
#
# A run on a tag or by hand has a concurrency group of its own, so the last rule is main's alone. A
# rule that does not hold is said, and the script exits 0: this is a helper, and a refusal is an
# answer. GitHub runs again every job of the run that did not pass and what comes after it, so a starved
# ask before one that passed is asked for once more with the rest. A read the API fails, or a rerun GitHub refuses, reruns nothing and fails, so it is seen.
#
# GITHUB_REPOSITORY  owner/name of the repository (set by Actions)
# GH_TOKEN           a token that may read the run, its jobs and their check runs, and rerun it
#                    (actions: write, checks: read, contents: read)
set -euo pipefail

starved="was not acquired by Runner"

# refuse <the rule that does not hold>: no rerun, and exit 0.
refuse() {
  echo "Run $id is not run again: $*."
  exit 0
}

# read_api <path> <jq projection> [--paginate]: the answer of a GET, into $answer, or fail.
read_api() {
  local out
  if ! answer=$(gh api "$1" ${3:+"$3"} --jq "$2" 2>"$errors" </dev/null); then
    out=$(cat "$errors")
    echo "::error::Run $id: $1 could not be read, so nothing is run again: $out" >&2
    exit 1
  fi
}

rerun() {
  local dry_run=$1
  id=$2
  local repo=${GITHUB_REPOSITORY:?GITHUB_REPOSITORY names the repository}
  local status conclusion attempt event sha branch jobs job name failed=0 not_starved="" published="" out
  errors=$(mktemp)
  trap 'rm -f "$errors"' EXIT

  read_api "repos/$repo/actions/runs/$id" \
    '"\(.status)\t\(.conclusion)\t\(.run_attempt)\t\(.event)\t\(.head_sha)\t\(.head_branch)"'
  IFS=$'\t' read -r status conclusion attempt event sha branch <<< "$answer"
  echo "Run $id: $event on $branch at $sha, attempt $attempt, $status ($conclusion)."

  [ "$status" = completed ] || refuse "it is $status, not completed"
  case "$event" in
    push|workflow_dispatch) ;;
    *) refuse "it ran on $event, and only a push's run or one by hand is run again" ;;
  esac
  [ "$attempt" -lt 4 ] || refuse "it is at attempt $attempt, and three reruns are the most"

  read_api "repos/$repo/actions/runs/$id/jobs?filter=latest&per_page=100" \
    '.jobs[] | "\(.id)\t\(.conclusion)\t\(.name)"' --paginate
  jobs=$answer
  while IFS=$'\t' read -r job conclusion name; do
    [ -n "$job" ] || continue
    case "$name" in
      publish-nuget|publish-github|release-github)
        [ "$conclusion" = skipped ] || published="$published, $name ($conclusion)" ;;
    esac
    case "$conclusion" in
      failure|cancelled|timed_out) ;;
      *) continue ;;
    esac
    read_api "repos/$repo/check-runs/$job/annotations" '.[].message' --paginate
    if [[ $name =~ ,\ ask\ [0-9]+$ && $answer = *"$starved"* ]]; then
      echo "  $name ($conclusion): an ask for a Mac that no runner took, answered by the job that reads them."
      continue
    fi
    failed=$((failed + 1))
    case "$answer" in
      *"$starved"*) echo "  $name ($conclusion): no runner took it." ;;
      *) echo "  $name ($conclusion): a runner took it."; not_starved="$not_starved, $name ($conclusion)" ;;
    esac
  done <<< "$jobs"

  [ "$failed" -gt 0 ] || refuse "no job of it failed"
  [ -z "$not_starved" ] || refuse "a runner took these and they failed, which a rerun does not cure: ${not_starved#, }"
  [ -z "$published" ] || refuse "these publish, and a publish is finished by hand, never replayed: ${published#, }"
  if [ "$event" = push ] && [ "$branch" = main ]; then
    read_api "repos/$repo/git/ref/heads/main" .object.sha
    [ "$answer" = "$sha" ] || refuse "main has moved on to $answer, and a rerun of $sha could cancel main's newer run while it waits"
  fi

  if [ "$dry_run" = 1 ]; then
    echo "A dry run: run $id would run its $failed failed job(s) again, as attempt $((attempt + 1))."
    return 0
  fi
  if ! out=$(gh run rerun "$id" --failed --repo "$repo" 2>&1 </dev/null); then
    echo "::error::Run $id: GitHub refused to run its failed jobs again: $out" >&2
    exit 1
  fi
  echo "Run $id runs its $failed failed job(s) again, as attempt $((attempt + 1))."
}

# ---- the self-test ---------------------------------------------------------------------------------
# A stub of gh answers from files, as the --jq projections print them: the run, its latest attempt's
# jobs, each job's annotations (none when its file is missing) and main's head (an error when its file
# is missing, so a run that must not read it fails when it does). A file whose first line starts with
# `!` is an error, written to stderr. It records every rerun, and refuses any query the script must not
# make. Each case states its exit, the exact reruns and a line its output must hold, so a helper that
# reruns everything, or nothing, fails one.

self_test() {
  local work cases=0 failures=0 publisher each job_id event
  work=$(mktemp -d)
  trap 'rm -rf "$work"' RETURN
  mkdir -p "$work/bin"
  cat > "$work/bin/gh" <<'STUB'
#!/usr/bin/env bash
set -u
stub=$EQ_STUB
unexpected() { echo "stub: unexpected call: gh $*" >&2; exit 3; }
answer() {
  [ -f "$stub/$1" ] || { [ -n "${2:-}" ] && exit 0; echo "stub: $1 was not expected to be read" >&2; exit 3; }
  case "$(head -n 1 "$stub/$1")" in
    '!'*) sed '1s/^!//' "$stub/$1" >&2; exit 1 ;;
  esac
  cat "$stub/$1"
  exit 0
}
if [ "$1 $2" = "run rerun" ]; then
  [ "$#" = 6 ] && [ "$4 $5 $6" = "--failed --repo eQuantic/equantic-ui" ] || unexpected "$@"
  echo "$3" >> "$stub/reruns"
  [ ! -f "$stub/rerun-refused" ] || { cat "$stub/rerun-refused" >&2; exit 1; }
  exit 0
fi
[ "$1" = api ] || unexpected "$@"
case "$2" in
  "repos/eQuantic/equantic-ui/actions/runs/$EQ_STUB_RUN/jobs?filter=latest&per_page=100") answer jobs ;;
  "repos/eQuantic/equantic-ui/actions/runs/$EQ_STUB_RUN") answer run ;;
  "repos/eQuantic/equantic-ui/check-runs/"*"/annotations")
    job=${2#repos/eQuantic/equantic-ui/check-runs/}; answer "annotations-${job%/annotations}" none ;;
  "repos/eQuantic/equantic-ui/git/ref/heads/main") answer main ;;
esac
unexpected "$@"
STUB
  chmod +x "$work/bin/gh"

  local run_id=501 head=f10e964e5de6d3c7721e2a8f3ab3659940d628de
  fixture() {
    rm -rf "$work/case"; mkdir -p "$work/case"
  }
  # run_is <status> <conclusion> <attempt> <event> <branch>: the run read, at $head.
  run_is() { printf '%s\t%s\t%s\t%s\t%s\t%s\n' "$1" "$2" "$3" "$4" "$head" "$5" > "$work/case/run"; }
  # job <id> <conclusion> <name>: one job of its latest attempt.
  job() { printf '%s\t%s\t%s\n' "$1" "$2" "$3" >> "$work/case/jobs"; }
  # starve <job id>: its check run says no runner took it, beside GitHub's notice, as 48575871151's did.
  starve() {
    printf '%s\n' "The job was not acquired by Runner of type hosted even after multiple attempts" \
      "Due to capacity constraints, jobs targeting macOS arm64 runners may experience longer queue times." \
      > "$work/case/annotations-$1"
  }
  # The release's macOS jobs, two of them starved, and nothing published: 48576014993's first attempt.
  starved_tag() {
    run_is completed failure "${1:-1}" push v0.2.0-preview.80
    job 1 success changes
    job 2 success samples
    job 3 cancelled "test (macos-latest)"
    job 4 cancelled build-packages
    job 5 skipped gate-templates
    job 6 skipped publish-nuget
    job 7 skipped publish-github
    job 8 skipped release-github
    starve 3; starve 4
  }

  # check <case> <expected exit> <expected reruns> <a line the output holds> [--dry-run]
  check() {
    local name=$1 want_exit=$2 want=$3 want_line=$4 mode=${5:-} got_exit=0 got
    cases=$((cases + 1))
    rm -f "$work/case/reruns"
    PATH="$work/bin:$PATH" EQ_STUB="$work/case" EQ_STUB_RUN=$run_id GITHUB_REPOSITORY=eQuantic/equantic-ui \
      bash "$self" ${mode:+"$mode"} ${run_id:+"$run_id"} > "$work/out" 2>&1 || got_exit=$?
    got=$({ cat "$work/case/reruns" 2>/dev/null || true; } | tr '\n' ' ' | sed 's/ $//')
    if [ "$got_exit" != "$want_exit" ] || [ "$got" != "$want" ] || ! grep -qF -- "$want_line" "$work/out"; then
      echo "FAIL $name: exit $got_exit (want $want_exit), reruns [$got] (want [$want]), wants the line: $want_line" >&2
      sed 's/^/  | /' "$work/out" >&2
      failures=$((failures + 1))
    else
      echo "ok   $name"
    fi
  }

  # The tag's run whose macOS jobs no runner took: its failed jobs run again, and main is not read.
  fixture
  starved_tag
  check "a tag's starved jobs run again" 0 "$run_id" "Run $run_id runs its 2 failed job(s) again, as attempt 2."

  # The same in a dry run: said, not done.
  check "a dry run reruns nothing" 0 "" "A dry run: run $run_id would run its 2 failed job(s) again" --dry-run

  # main's push run of main's head, its three macOS jobs starved: 48575871151.
  fixture
  run_is completed failure 1 push main
  job 1 success test-runtime
  job 2 cancelled "build-platform-runtimes (macos-latest, Osx64, OsxArm64)"
  job 3 cancelled "test (macos-latest)"
  job 4 cancelled samples
  job 5 skipped build-packages
  job 6 skipped publish-nuget
  job 7 skipped publish-github
  job 8 skipped release-github
  starve 2; starve 3; starve 4
  echo "$head" > "$work/case/main"
  check "main's run of main's head runs again" 0 "$run_id" "runs its 3 failed job(s) again"

  # The same run once main moved on: a rerun could cancel the newer run while it waits.
  echo 9deba1867a45fc2c21696e6a3938de86a5323d12 > "$work/case/main"
  check "main's run behind main's head is left" 0 "" "main has moved on to 9deba1867a45fc2c21696e6a3938de86a5323d12"

  # A run by hand on main has a group of its own: main's head is not read, and it runs again.
  fixture
  run_is completed failure 1 workflow_dispatch main
  job 3 cancelled "test (macos-latest)"
  starve 3
  check "a run by hand runs again wherever main is" 0 "$run_id" "runs its 1 failed job(s) again"

  # The third rerun is the last.
  fixture
  starved_tag 3
  check "a run at attempt 3 runs again" 0 "$run_id" "as attempt 4"
  fixture
  starved_tag 4
  check "a run at attempt 4 is left" 0 "" "three reruns are the most"

  # A job a runner took and failed: a red test is never rerun, beside a starved job or not.
  fixture
  starved_tag
  job 9 failure "test (ubuntu-latest, web)"
  printf 'Process completed with exit code 1.\n' > "$work/case/annotations-9"
  check "a job that ran and failed is not run again" 0 "" "a runner took these and they failed, which a rerun does not cure: test (ubuntu-latest, web) (failure)"
  fixture
  starved_tag
  job 9 timed_out samples-extra
  check "a job that ran out of time is not run again" 0 "" "samples-extra (timed_out)"

  # Every ask for a Mac went without, and the job that reads them failed saying so (#2678): it runs again.
  asks() { # <the job> <its ids start at> <conclusion of each ask>...: a cancelled one is one no runner took
    local reader=$1 at=$2 n=0 ended
    shift 2
    for ended in "$@"; do
      n=$((n + 1))
      job $((at + n)) "$ended" "$reader, ask $n"
      if [ "$ended" = cancelled ]; then starve $((at + n)); fi
    done
  }
  fixture
  run_is completed failure 1 push main
  asks samples 20 cancelled cancelled cancelled cancelled cancelled
  asks "test (macos-latest)" 30 cancelled success skipped skipped skipped
  job 40 failure samples
  job 41 success "test (macos-latest)"
  printf '%s\n' "GitHub gave it no Mac: each of its 5 asks was not acquired by Runner of type hosted. No test failed, and none ran." \
    "Process completed with exit code 1." > "$work/case/annotations-40"
  echo "$head" > "$work/case/main"
  check "a job none of whose asks got a Mac runs again" 0 "$run_id" "runs its 1 failed job(s) again"

  # No runner took the job that builds the packages, and the one that checks them failed saying so (#2678):
  # both run again. In any other words the second is a job a runner took.
  fixture
  run_is completed failure 1 push v0.2.0-preview.80
  job 2 success samples
  job 3 success "test (macos-latest)"
  job 4 cancelled pack
  job 5 failure build-packages
  job 6 skipped gate-templates
  job 7 skipped publish-nuget
  starve 4
  printf "No package was made: 'pack' was not acquired by Runner of type hosted.\nProcess completed with exit code 1.\n" > "$work/case/annotations-5"
  check "a tag whose packages no runner made runs again" 0 "$run_id" "runs its 2 failed job(s) again"
  printf "The job that builds the packages ended in failure. Its log is in 'pack'.\n" > "$work/case/annotations-5"
  check "a tag whose packages did not build is not run again" 0 "" "a runner took these and they failed, which a rerun does not cure: build-packages (failure)"

  # Nothing failed but an ask no runner took, before one that passed: it owes nothing.
  fixture
  run_is completed failure 1 push main
  asks samples 20 cancelled cancelled success skipped skipped
  job 40 success samples
  check "a run that passed at a later ask is left" 0 "" "no job of it failed"

  # A Mac took an ask and the test was red: never rerun, whatever the asks before it.
  fixture
  run_is completed failure 1 push main
  asks "test (macos-latest)" 30 cancelled failure skipped skipped skipped
  job 41 failure "test (macos-latest)"
  printf "Ask 2 ended in 'failure', and nothing asks for it again.\n" > "$work/case/annotations-41"
  check "a test that was red on a Mac is not run again" 0 "" "a runner took these and they failed, which a rerun does not cure: test (macos-latest), ask 2 (failure), test (macos-latest) (failure)"

  # The same red test, and no runner took the Linux job that reads the asks: its words are a starved job's, and the
  # ask is what says the test was red.
  fixture
  run_is completed failure 1 push main
  asks "test (macos-latest)" 30 failure skipped skipped skipped skipped
  job 41 cancelled "test (macos-latest)"
  starve 41
  echo "$head" > "$work/case/main"
  check "a red test whose reader no runner took is not run again" 0 "" "a runner took these and they failed, which a rerun does not cure: test (macos-latest), ask 1 (failure)"

  # An ask that ran out of time is cancelled as a starved one is, and its own words tell them apart.
  fixture
  run_is completed failure 1 push main
  asks samples 20 cancelled
  printf 'The job has exceeded the maximum execution time of 1h0m0s\n' > "$work/case/annotations-21"
  job 40 cancelled samples
  starve 40
  check "a job out of time whose reader no runner took is not run again" 0 "" "a runner took these and they failed, which a rerun does not cure: samples, ask 1 (cancelled)"

  # Nothing failed: nothing to run again.
  fixture
  run_is completed failure 1 push v0.2.0-preview.80
  job 1 success changes
  job 2 skipped publish-nuget
  check "a run where no job failed is left" 0 "" "no job of it failed"

  # A job that publishes ran: the release is finished by hand, never replayed. Each of the three, even
  # when the publishing job is itself the one no runner took.
  for publisher in publish-nuget publish-github release-github; do
    fixture
    run_is completed failure 1 push v0.2.0-preview.80
    job 3 cancelled "test (macos-latest)"
    starve 3
    job_id=6
    for each in publish-nuget publish-github release-github; do
      if [ "$each" = "$publisher" ]; then job "$job_id" cancelled "$each"; starve "$job_id"; else job "$job_id" skipped "$each"; fi
      job_id=$((job_id + 1))
    done
    check "a run where $publisher ran is left" 0 "" "these publish, and a publish is finished by hand, never replayed: $publisher (cancelled)"
  done

  # A pull request's run is replaced by its next push, and a merge group's the queue has dropped.
  for event in pull_request merge_group; do
    fixture
    starved_tag
    run_is completed failure 1 "$event" some-branch
    check "a $event run is left" 0 "" "it ran on $event"
  done

  # A run still going (one rerun already asked for, say) is left.
  fixture
  starved_tag
  run_is in_progress null 2 push v0.2.0-preview.80
  check "a run still going is left" 0 "" "it is in_progress, not completed"

  # A read that fails reruns nothing, and fails so it is seen.
  fixture
  starved_tag
  printf '!gh: Server Error (HTTP 500)\n' > "$work/case/annotations-4"
  check "an annotation that cannot be read reruns nothing and fails" 1 "" "::error::Run $run_id: repos/eQuantic/equantic-ui/check-runs/4/annotations could not be read"

  # A rerun GitHub refuses fails.
  fixture
  starved_tag
  printf 'gh: Resource not accessible by integration (HTTP 403)\n' > "$work/case/rerun-refused"
  check "a rerun GitHub refuses fails" 1 "$run_id" "::error::Run $run_id: GitHub refused to run its failed jobs again"

  # A run id is required.
  fixture
  run_id=""
  check "no run id is a usage error" 2 "" "usage:"

  if [ "$failures" -gt 0 ]; then
    echo "::error::The starved-job rerun's self-test failed $failures of $cases cases." >&2
    return 1
  fi
  echo "The starved-job rerun's self-test passed all $cases cases."
}

usage() {
  echo "usage: $0 <run id> | --dry-run <run id> | --self-test" >&2
  exit 2
}

self=$(cd "$(dirname "$0")" && pwd)/$(basename "$0")
case "${1:-}" in
  --self-test) self_test ;;
  --dry-run) [[ ${2:-} =~ ^[0-9]+$ ]] || usage; rerun 1 "$2" ;;
  *) [[ ${1:-} =~ ^[0-9]+$ ]] || usage; rerun 0 "$1" ;;
esac
