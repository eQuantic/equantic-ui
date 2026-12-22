#!/usr/bin/env bash
# A tag's proof of what only a Mac answers, read from the CI runs of its own commit (#2184).
#
#   scripts/commit-proof.sh '<check name>'   pass when a run of the commit on main, in the merge queue or by hand passed that job
#   scripts/commit-proof.sh --self-test      prove every path against a stub of gh
#
# A release's tag points at a commit main already holds, and the CI has already run on it: in the
# merge queue, whose run of a group is the commit main fast-forwards to, or in main's push run when the
# queue did not prove the commit (scripts/queue-proof.sh, #2679). Either runs `test (macos-latest)` and
# `samples` on macOS. The tag's run asked for them again, in the very minutes main's push run asked for
# its own, and GitHub's macOS arm64 pool gave a runner to neither: 0.2.0-preview.80's tag run
# (48576014993) published nothing. So on a tag those two jobs run
# this on Linux instead, with the job's own check name, and pass only when a run of the same commit
# passed the job of that name.
#
# The runs read are the commit's runs of the workflow whose event is a push to main, a merge group, or
# a run by hand on any ref but this tag, never this run itself: a pull request's run skips the macOS
# jobs, and a tag's run is a reader like this one. A run by hand on a branch whose head is the commit
# runs the macOS jobs for real, so it is how a commit of documents, whose macOS jobs the queue skipped, or
# one whose main run a newer push replaced, gets its proof (`gh workflow run ci.yml --ref <that branch>`):
# rerunning that main run instead would take the place of a newer one that waits, since main's runs share
# one concurrency group. The jobs read are the latest attempt's,
# so a job a rerun passed counts and the one it replaced does not.
#
# While such a run is not completed it waits and reads again. A run that completed without the job
# passing may be about to run again (.github/workflows/rerun-starved-jobs.yml reruns a job no runner
# took), so it reads on for a grace after it first sees every run ended, and a run that starts again
# starts the grace over. It fails loudly, naming every run it read, when the commit has no such run,
# when every run ended and the grace passed without the job passing, at its deadline, and when a read
# fails in any other way than a 5xx, which it tries again. It never passes on reading nothing.
#
# The time it waits is the sum of its waits: a read takes about a second against a poll of a minute,
# and the job's own timeout-minutes bounds the wall clock whatever this counts.
#
# GITHUB_REPOSITORY  owner/name of the repository (set by Actions)
# GITHUB_SHA         the commit whose proof is read (set by Actions)
# GITHUB_RUN_ID      this run, which is never its own proof (set by Actions)
# GITHUB_REF_NAME    this run's tag, on which a run by hand is a reader too, never a proof (set by Actions)
# GH_TOKEN           a token that may read the workflow's runs and jobs (actions: read)
# EQ_WORKFLOW        the workflow whose runs are read; ci.yml by default
# EQ_PROOF_POLL      seconds between two reads; 60 by default
# EQ_PROOF_GRACE     seconds it reads on once every run ended without the job passing; 900 by default
# EQ_PROOF_DEADLINE  seconds it waits in all; 13800 by default, inside the job's 240 minutes
# EQ_PROOF_RETRIES   times a read that answered a 5xx is tried again, a poll apart; 5 by default
set -euo pipefail

# fail <what went wrong> [<what it read>]: the error annotation, the runs read below it, and exit 1.
fail() {
  echo "::error::$1" >&2
  [ -z "${2:-}" ] || printf '%s\n' "$2" >&2
  exit 1
}

# pause: one poll's wait, counted.
pause() {
  sleep "$poll"
  waited=$((waited + poll))
}

# read_api <path> <jq projection>: the answer of a GET, into $answer. A 5xx is tried again, a poll
# apart, up to the retries; any other failure returns 1 with the error in $last_error. Not called in a
# command substitution, so the waits it spends are counted.
read_api() {
  local path=$1 projection=$2 tries=0
  while :; do
    if answer=$(gh api "$path" --paginate --jq "$projection" 2>"$errors" </dev/null); then
      return 0
    fi
    last_error=$(cat "$errors")
    case "$last_error" in
      *"HTTP 5"[0-9][0-9]*) ;;
      *) return 1 ;;
    esac
    tries=$((tries + 1))
    [ "$tries" -le "$retries" ] || return 1
    echo "A read of $path answered a 5xx, read again in ${poll}s ($tries of $retries): $last_error"
    pause
  done
}

prove() {
  local check=$1
  local repo=${GITHUB_REPOSITORY:?GITHUB_REPOSITORY names the repository}
  local sha=${GITHUB_SHA:?GITHUB_SHA names the commit whose proof is read}
  local own=${GITHUB_RUN_ID:-} tag=${GITHUB_REF_NAME:-} workflow=${EQ_WORKFLOW:-ci.yml}
  local grace=${EQ_PROOF_GRACE:-900} deadline=${EQ_PROOF_DEADLINE:-13800}
  local runs id event branch status conclusion attempt job_conclusion name found state
  local candidates going report ended_at=""
  poll=${EQ_PROOF_POLL:-60}
  retries=${EQ_PROOF_RETRIES:-5}
  waited=0
  answer=""
  last_error=""
  errors=$(mktemp)
  trap 'rm -f "$errors"' EXIT

  echo "Reading the proof of '$check' for $sha from the runs of $workflow on main, in the merge queue and by hand."
  while :; do
    if ! read_api "repos/$repo/actions/workflows/$workflow/runs?head_sha=$sha&per_page=100" \
      '.workflow_runs[] | "\(.id)\t\(.event)\t\(.head_branch)\t\(.status)\t\(.conclusion)\t\(.run_attempt)"'; then
      fail "The runs of $sha could not be read, so nothing proves '$check': $last_error"
    fi
    runs=$answer
    candidates=0
    going=0
    report=""
    while IFS=$'\t' read -r id event branch status conclusion attempt; do
      [ -n "$id" ] || continue
      # This run is no proof of itself.
      [ "$id" != "$own" ] || continue
      case "$event" in
        merge_group) ;;
        push) [ "$branch" = main ] || continue ;;
        # By hand on this tag it is a reader like this run; on any other ref it ran the job.
        workflow_dispatch) [ "$branch" != "$tag" ] || continue ;;
        *) continue ;;
      esac
      candidates=$((candidates + 1))
      if ! read_api "repos/$repo/actions/runs/$id/jobs?filter=latest&per_page=100" \
        '.jobs[] | "\(.conclusion)\t\(.name)"'; then
        fail "The jobs of run $id could not be read, so nothing proves '$check': $last_error"
      fi
      found="no job of that name"
      while IFS=$'\t' read -r job_conclusion name; do
        [ "$name" = "$check" ] || continue
        if [ "$job_conclusion" = success ]; then
          echo "'$check' passed in run $id ($event on $branch, attempt $attempt) of $sha."
          return 0
        fi
        if [ "$job_conclusion" = null ]; then found="not ended"; else found=$job_conclusion; fi
      done <<< "$answer"
      # Any status but completed is a run that may still pass it: queued, in_progress, waiting, requested, pending.
      if [ "$status" = completed ]; then state="completed $conclusion"; else state=$status; going=$((going + 1)); fi
      report="$report"$'\n'"  run $id ($event on $branch, attempt $attempt), $state: '$check' $found"
    done <<< "$runs"

    if [ "$candidates" -eq 0 ]; then
      [ -n "$runs" ] || runs="(none at all)"
      fail "$sha has no run of $workflow on main, in the merge queue or by hand, so nothing proves '$check'. A tag reads the macOS proof of a commit main holds; run the workflow by hand on a branch at this commit to give it one. This one's runs are:" \
        "$(printf '%s\n' "$runs" | sed 's/^/  /')"
    fi
    if [ "$going" -gt 0 ]; then
      ended_at=""
      echo "After ${waited}s, $going run(s) of $sha still going:$report"
    else
      [ -n "$ended_at" ] || ended_at=$waited
      if [ $((waited - ended_at)) -ge "$grace" ]; then
        fail "Every run of $sha ended without '$check' passing, and none ran again within ${grace}s:" "${report#$'\n'}"
      fi
      echo "After ${waited}s, every run of $sha ended without '$check' passing; reading on for a rerun until $((ended_at + grace))s:$report"
    fi
    if [ "$waited" -ge "$deadline" ]; then
      fail "'$check' did not pass within ${deadline}s:" "${report#$'\n'}"
    fi
    pause
  done
}

# ---- the self-test ---------------------------------------------------------------------------------
# A stub of gh answers the two reads from files, as their --jq projections print them: `runs.N` is the
# commit's runs from the Nth read of them on, and `jobs-<id>.N` a run's jobs, the last one repeating. A
# file whose first line starts with `!` is an error, written to stderr. It answers only the queries the
# script must make, the commit's own SHA and the latest attempt's jobs, and refuses any other. A stub of
# sleep records each wait and returns at once, so the waits are asserted without being waited. Each
# case states its exit, its exact waits and a line its output must hold, so a reader that passes on
# nothing, waits for ever or gives up at once fails one.

self_test() {
  local work cases=0 failures=0 sha=f10e964e5de6d3c7721e2a8f3ab3659940d628de
  work=$(mktemp -d)
  trap 'rm -rf "$work"' RETURN
  mkdir -p "$work/bin"
  cat > "$work/bin/gh" <<'STUB'
#!/usr/bin/env bash
set -u
stub=$EQ_STUB
unexpected() { echo "stub: unexpected call: gh $*" >&2; exit 3; }
[ "$1" = api ] || unexpected "$@"
case "$2" in
  "repos/eQuantic/equantic-ui/actions/workflows/ci.yml/runs?head_sha=$EQ_STUB_SHA&per_page=100") key=runs ;;
  "repos/eQuantic/equantic-ui/actions/runs/"*"/jobs?filter=latest&per_page=100")
    id=${2#repos/eQuantic/equantic-ui/actions/runs/}; key=jobs-${id%%/*} ;;
  *) unexpected "$@" ;;
esac
n=$(( $(cat "$stub/count-$key" 2>/dev/null || echo 0) + 1 ))
echo "$n" > "$stub/count-$key"
# The answer from the latest read numbered up to this one: no file at all is an empty answer.
i=$n
while [ "$i" -gt 0 ] && [ ! -f "$stub/$key.$i" ]; do i=$((i - 1)); done
[ "$i" -gt 0 ] || exit 0
case "$(head -n 1 "$stub/$key.$i")" in
  '!'*) sed '1s/^!//' "$stub/$key.$i" >&2; exit 1 ;;
esac
cat "$stub/$key.$i"
STUB
  # A reader that never stops would hang the self-test: the fiftieth wait ends the script instead, and
  # its case fails on the signal's exit.
  cat > "$work/bin/sleep" <<'STUB'
#!/usr/bin/env bash
echo "$1" >> "$EQ_STUB/sleeps"
if [ "$(wc -l < "$EQ_STUB/sleeps")" -ge 50 ]; then
  echo "stub: fifty waits and still reading: the script would wait for ever" >&2
  kill "$PPID"
fi
STUB
  chmod +x "$work/bin/gh" "$work/bin/sleep"

  fixture() {
    rm -rf "$work/case"; mkdir -p "$work/case"
  }
  # run <id> <event> <branch> <status> <conclusion> <attempt>: one line of the commit's runs.
  run() { printf '%s\t%s\t%s\t%s\t%s\t%s\n' "$@"; }
  # job <conclusion> <name>: one line of a run's jobs.
  job() { printf '%s\t%s\n' "$1" "$2"; }

  # check <case> <check name> <expected exit> <expected waits, space-separated> <a line the output holds>
  check() {
    local name=$1 check_name=$2 want_exit=$3 want_waits=$4 want_line=$5 got_exit=0 got_waits
    cases=$((cases + 1))
    PATH="$work/bin:$PATH" EQ_STUB="$work/case" EQ_STUB_SHA=$sha \
      GITHUB_REPOSITORY=eQuantic/equantic-ui GITHUB_SHA=$sha GITHUB_RUN_ID=900 GITHUB_REF_NAME=v0.2.0-preview.80 \
      EQ_PROOF_POLL=60 EQ_PROOF_GRACE=180 EQ_PROOF_DEADLINE=300 EQ_PROOF_RETRIES=2 \
      bash "$self" ${check_name:+"$check_name"} > "$work/out" 2>&1 || got_exit=$?
    got_waits=$({ cat "$work/case/sleeps" 2>/dev/null || true; } | tr '\n' ' ' | sed 's/ $//')
    if [ "$got_exit" != "$want_exit" ] || [ "$got_waits" != "$want_waits" ] || ! grep -qF -- "$want_line" "$work/out"; then
      echo "FAIL $name: exit $got_exit (want $want_exit), waits [$got_waits] (want [$want_waits]), wants the line: $want_line" >&2
      sed 's/^/  | /' "$work/out" >&2
      failures=$((failures + 1))
    else
      echo "ok   $name"
    fi
  }

  # The merge queue's run of the group is the commit main holds, and it passed the job.
  fixture
  run 11 merge_group gh-readonly-queue/main/pr-2179-abc completed success 1 > "$work/case/runs.1"
  { job success "test (macos-latest)"; job success samples; } > "$work/case/jobs-11.1"
  check "the merge queue's run that passed the job is the proof, at once" "test (macos-latest)" 0 "" \
    "'test (macos-latest)' passed in run 11 (merge_group"

  # main's push run is the proof of the job it passed, whatever the run's own conclusion; the tag's
  # own run, still going, is not read.
  fixture
  { run 900 push v0.2.0-preview.80 in_progress null 1; run 12 push main completed failure 1; } > "$work/case/runs.1"
  { job cancelled "test (macos-latest)"; job success samples; } > "$work/case/jobs-12.1"
  check "main's push run is the proof of the job it passed" samples 0 "" \
    "'samples' passed in run 12 (push on main, attempt 1)"

  # main's run is still going: it reads again until the job passes, a poll apart.
  fixture
  run 13 push main in_progress null 1 > "$work/case/runs.1"
  job null "test (macos-latest)" > "$work/case/jobs-13.1"
  job success "test (macos-latest)" > "$work/case/jobs-13.3"
  check "it waits while the run goes, then passes" "test (macos-latest)" 0 "60 60" \
    "'test (macos-latest)' passed in run 13"

  # Runs that prove nothing: a pull request's, which skips the macOS jobs, a push to another branch, a
  # tag's, a reader like this one, and a run by hand on this tag, a reader too. Each passed the job, and
  # none counts.
  fixture
  {
    run 14 pull_request feat/x completed success 1
    run 15 workflow_dispatch v0.2.0-preview.80 completed success 1
    run 16 push feat/y completed success 1
    run 17 push v0.2.0-preview.80 completed success 1
  } > "$work/case/runs.1"
  for id in 14 15 16 17; do job success "test (macos-latest)" > "$work/case/jobs-$id.1"; done
  check "a commit with no run on main, in the queue or by hand fails at once" "test (macos-latest)" 1 "" \
    "has no run of ci.yml on main, in the merge queue or by hand"

  # main repeated nothing the queue had proved, so its run skipped the job, and the queue's run, read
  # after it, is the proof.
  fixture
  { run 30 push main completed success 1; run 31 merge_group gh-readonly-queue/main/pr-2617-08c completed success 1; } > "$work/case/runs.1"
  job skipped samples > "$work/case/jobs-30.1"
  job success samples > "$work/case/jobs-31.1"
  check "main's run that repeated nothing leaves the proof to the queue's" samples 0 "" \
    "'samples' passed in run 31 (merge_group"

  # A run by hand on a branch at the commit ran the job on a Mac, and is the proof: the way back for a
  # commit whose main run a newer push replaced.
  fixture
  { run 28 push main completed cancelled 1; run 29 workflow_dispatch ci/prove-the-release completed success 1; } > "$work/case/runs.1"
  job cancelled "test (macos-latest)" > "$work/case/jobs-28.1"
  job success "test (macos-latest)" > "$work/case/jobs-29.1"
  check "a run by hand on a branch at the commit is the proof" "test (macos-latest)" 0 "" \
    "'test (macos-latest)' passed in run 29 (workflow_dispatch on ci/prove-the-release, attempt 1)"

  # This run is never its own proof, even were it a push to main.
  fixture
  run 900 push main completed success 1 > "$work/case/runs.1"
  job success "test (macos-latest)" > "$work/case/jobs-900.1"
  check "this run is never its own proof" "test (macos-latest)" 1 "" "has no run of ci.yml"

  # The run ended without the job passing (no runner took it) and nothing runs it again.
  fixture
  run 18 push main completed failure 1 > "$work/case/runs.1"
  job cancelled "test (macos-latest)" > "$work/case/jobs-18.1"
  check "a run that ended without the job fails after the grace" "test (macos-latest)" 1 "60 60 60" \
    "run 18 (push on main, attempt 1), completed failure: 'test (macos-latest)' cancelled"

  # The same run, rerun within the grace: the rerun is waited for, and its pass is the proof.
  fixture
  run 19 push main completed failure 1 > "$work/case/runs.1"
  run 19 push main queued null 2 > "$work/case/runs.3"
  run 19 push main completed success 2 > "$work/case/runs.5"
  job cancelled "test (macos-latest)" > "$work/case/jobs-19.1"
  job null "test (macos-latest)" > "$work/case/jobs-19.3"
  job success "test (macos-latest)" > "$work/case/jobs-19.5"
  check "a rerun within the grace is waited for, and passes" "test (macos-latest)" 0 "60 60 60 60" \
    "passed in run 19 (push on main, attempt 2)"

  # A rerun that ends without the job starts the grace over: it is the last completion that counts. The
  # run ends, runs again and ends again at 180s, so the grace would end at 360s, and the deadline at
  # 300s comes first.
  fixture
  run 27 push main completed failure 1 > "$work/case/runs.1"
  run 27 push main in_progress null 2 > "$work/case/runs.2"
  run 27 push main completed failure 2 > "$work/case/runs.4"
  job cancelled "test (macos-latest)" > "$work/case/jobs-27.1"
  check "a rerun that ends without the job starts the grace over" "test (macos-latest)" 1 "60 60 60 60 60" \
    "::error::'test (macos-latest)' did not pass within 300s"

  # No grace runs while another run of the commit is still going: the queue's run ended without the
  # job, main's run passes it after the grace would have run out.
  fixture
  { run 20 merge_group gh-readonly-queue/main/pr-1-a completed cancelled 1; run 21 push main in_progress null 1; } > "$work/case/runs.1"
  job cancelled samples > "$work/case/jobs-20.1"
  job null samples > "$work/case/jobs-21.1"
  job success samples > "$work/case/jobs-21.5"
  check "no grace runs out while a run still goes" samples 0 "60 60 60 60" "'samples' passed in run 21"

  # Only the job of that exact name proves it: a namesake's pass is no proof.
  fixture
  run 22 merge_group gh-readonly-queue/main/pr-2-b completed success 1 > "$work/case/runs.1"
  { job success "samples (macos-13)"; job success "test (ubuntu-latest, web)"; job skipped samples; } > "$work/case/jobs-22.1"
  check "only the job of that exact name is the proof" samples 1 "60 60 60" "'samples' skipped"

  # A run that has no job of that name at all, said so.
  fixture
  run 23 push main completed failure 1 > "$work/case/runs.1"
  job success test-runtime > "$work/case/jobs-23.1"
  check "a run without the job is named" samples 1 "60 60 60" "'samples' no job of that name"

  # A 5xx is read again, a poll later.
  fixture
  printf '!gh: Server Error (HTTP 502)\n' > "$work/case/runs.1"
  run 24 merge_group gh-readonly-queue/main/pr-3-c completed success 1 > "$work/case/runs.2"
  job success "test (macos-latest)" > "$work/case/jobs-24.1"
  check "a 5xx is read again" "test (macos-latest)" 0 "60" "passed in run 24"

  # A 5xx that does not end fails after the retries.
  fixture
  printf '!gh: Server Error (HTTP 503)\n' > "$work/case/runs.1"
  check "a 5xx that does not end fails" "test (macos-latest)" 1 "60 60" "::error::The runs of $sha could not be read"

  # Any other failure of a read fails at once: a token that may not read the jobs.
  fixture
  run 25 push main completed failure 1 > "$work/case/runs.1"
  printf '!gh: Resource not accessible by integration (HTTP 403)\n' > "$work/case/jobs-25.1"
  check "a read refused for another reason fails at once" "test (macos-latest)" 1 "" \
    "::error::The jobs of run 25 could not be read"

  # A run that never ends fails at the deadline, naming it.
  fixture
  run 26 push main in_progress null 1 > "$work/case/runs.1"
  job null "test (macos-latest)" > "$work/case/jobs-26.1"
  check "a run that never ends fails at the deadline" "test (macos-latest)" 1 "60 60 60 60 60" \
    "::error::'test (macos-latest)' did not pass within 300s"

  # A check name is required.
  fixture
  check "no check name is a usage error" "" 2 "" "usage:"

  if [ "$failures" -gt 0 ]; then
    echo "::error::The commit proof's self-test failed $failures of $cases cases." >&2
    return 1
  fi
  echo "The commit proof's self-test passed all $cases cases."
}

self=$(cd "$(dirname "$0")" && pwd)/$(basename "$0")
case "${1:-}" in
  --self-test) self_test ;;
  ""|-*) echo "usage: $0 '<check name>' | --self-test" >&2; exit 2 ;;
  *) prove "$1" ;;
esac
