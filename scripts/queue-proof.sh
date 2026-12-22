#!/usr/bin/env bash
# The merge queue's run that already proved a commit of main (#2679).
#
#   scripts/queue-proof.sh              print the id of that run, or nothing
#   scripts/queue-proof.sh --self-test  prove every path against a stub of gh
#
# The queue runs the whole CI on the commit main then fast-forwards to, and merges it when every check
# the ruleset requires has passed. The push to main asked for all of it again, on the same commit: from
# 2026-12-19 to 2026-12-22 that was 81 macOS jobs, in the minutes the next group wanted the same
# machines. So a push to main reads this first, and repeats nothing when it answers.
#
# The proof is the queue's own rule, read and never assumed: a run of the workflow on a merge group, at
# this very commit, in which each check main's rules require ended in success or was skipped, as GitHub
# counts them. A commit that did not come through the queue has no such run.
#
# It fails OPEN. No run, a check that did not pass, no rule to read or a read the API failed prints
# nothing, says why on stderr and exits 0, and the caller runs everything. Main moves within seconds of
# the queue's last check, so a check that has not ended is read again, a bounded number of times.
#
# GITHUB_REPOSITORY  owner/name of the repository (set by Actions)
# GITHUB_SHA         the commit whose proof is read (set by Actions)
# GH_TOKEN           a token that may read the workflow's runs and jobs (actions: read)
# EQ_WORKFLOW        the workflow whose runs are read; ci.yml by default
# EQ_PROOF_POLL      seconds between two reads of a check that has not ended; 10 by default
# EQ_PROOF_READS     times it is read; 6 by default
set -euo pipefail

# unproved <why>: nothing on stdout, and the caller runs everything.
unproved() {
  echo "Nothing in the merge queue proves ${GITHUB_SHA:-this commit}, so everything runs: $1" >&2
  exit 0
}

# read_api <path> <jq projection>: the answer of a GET, into $answer, or unproved.
read_api() {
  answer=$(gh api "$1" --paginate --jq "$2" 2>"$errors" </dev/null) || unproved "$1 could not be read: $(cat "$errors")"
}

prove() {
  local repo=${GITHUB_REPOSITORY:?GITHUB_REPOSITORY names the repository}
  local sha=${GITHUB_SHA:?GITHUB_SHA names the commit whose proof is read}
  local workflow=${EQ_WORKFLOW:-ci.yml} poll=${EQ_PROOF_POLL:-10} reads=${EQ_PROOF_READS:-6}
  local required runs id jobs check why going read=1
  answer=""
  errors=$(mktemp)
  trap 'rm -f "$errors"' EXIT

  read_api "repos/$repo/rules/branches/main" \
    '.[] | select(.type == "required_status_checks") | .parameters.required_status_checks[].context'
  required=$answer
  [ -n "$required" ] || unproved "main's rules require no check, so nothing says what a proof is"

  read_api "repos/$repo/actions/workflows/$workflow/runs?event=merge_group&head_sha=$sha&per_page=100" '.workflow_runs[].id'
  runs=$answer
  [ -n "$runs" ] || unproved "no merge group ran $workflow on it"

  while :; do
    why=""
    going=0
    for id in $runs; do
      read_api "repos/$repo/actions/runs/$id/jobs?filter=latest&per_page=100" '.jobs[] | "\(.conclusion)\t\(.name)"'
      jobs=$answer
      while IFS= read -r check; do
        if grep -qxF -e "success"$'\t'"$check" -e "skipped"$'\t'"$check" <<< "$jobs"; then continue; fi
        if grep -qxF -e "null"$'\t'"$check" <<< "$jobs"; then going=1; fi
        why="run $id did not pass '$check'"
        continue 2
      done <<< "$required"
      echo "Run $id of the merge queue passed every check main requires on $sha." >&2
      echo "$id"
      return 0
    done
    if [ "$going" -eq 0 ] || [ "$read" -ge "$reads" ]; then unproved "$why"; fi
    read=$((read + 1))
    sleep "$poll"
  done
}

# ---- the self-test ---------------------------------------------------------------------------------
# A stub of gh answers from files, as the --jq projections print them: main's required checks, the
# commit's merge-group runs, and `jobs-<id>.N`, a run's jobs from the Nth read on. A file whose first line
# starts with `!` is an error, written to stderr. It refuses any query the script must not make, a run of
# another event or another commit among them. A stub of sleep counts the waits and returns at once. Each
# case states what is printed, the waits and a line stderr must hold, and every case must exit 0.

self_test() {
  local work cases=0 failures=0 sha=97b2f42584f0146d10c4744f577c2f5a203a025f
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
  repos/eQuantic/equantic-ui/rules/branches/main) key=required ;;
  "repos/eQuantic/equantic-ui/actions/workflows/ci.yml/runs?event=merge_group&head_sha=$EQ_STUB_SHA&per_page=100") key=runs ;;
  "repos/eQuantic/equantic-ui/actions/runs/"*"/jobs?filter=latest&per_page=100")
    id=${2#repos/eQuantic/equantic-ui/actions/runs/}; key=jobs-${id%%/*} ;;
  *) unexpected "$@" ;;
esac
n=$(( $(cat "$stub/count-$key" 2>/dev/null || echo 0) + 1 ))
echo "$n" > "$stub/count-$key"
i=$n
while [ "$i" -gt 0 ] && [ ! -f "$stub/$key.$i" ]; do i=$((i - 1)); done
[ "$i" -gt 0 ] || exit 0
case "$(head -n 1 "$stub/$key.$i")" in
  '!'*) sed '1s/^!//' "$stub/$key.$i" >&2; exit 1 ;;
esac
cat "$stub/$key.$i"
STUB
  printf '#!/usr/bin/env bash\necho "$1" >> "$EQ_STUB/sleeps"\n' > "$work/bin/sleep"
  chmod +x "$work/bin/gh" "$work/bin/sleep"

  # A commit whose ruleset requires three checks, and whose queue's run is 11.
  fixture() {
    rm -rf "$work/case"; mkdir -p "$work/case"
    printf '%s\n' "test (ubuntu-latest, web)" samples openspec > "$work/case/required.1"
    echo 11 > "$work/case/runs.1"
  }
  # jobs <file> <conclusion of each required check, in order>: beside a job nothing requires, which failed.
  jobs() {
    { printf '%s\ttest (ubuntu-latest, web)\n' "$2"; printf '%s\tsamples\n' "$3"; printf '%s\topenspec\n' "$4"
      printf 'failure\taot-windows\n'; } > "$work/case/$1"
  }
  # check <case> <expected stdout> <expected waits> <a line stderr holds>
  check() {
    local name=$1 want=$2 want_waits=$3 want_line=$4 got got_exit=0 got_waits
    cases=$((cases + 1))
    got=$(PATH="$work/bin:$PATH" EQ_STUB="$work/case" EQ_STUB_SHA=$sha GITHUB_REPOSITORY=eQuantic/equantic-ui \
      GITHUB_SHA=$sha EQ_PROOF_POLL=10 EQ_PROOF_READS=3 bash "$self" 2> "$work/err") || got_exit=$?
    got_waits=$({ cat "$work/case/sleeps" 2>/dev/null || true; } | tr '\n' ' ' | sed 's/ $//')
    if [ "$got_exit" != 0 ] || [ "$got" != "$want" ] || [ "$got_waits" != "$want_waits" ] || ! grep -qF -- "$want_line" "$work/err"; then
      echo "FAIL $name: exit $got_exit, printed [$got] (want [$want]), waits [$got_waits] (want [$want_waits]), wants the line: $want_line" >&2
      sed 's/^/  | /' "$work/err" >&2
      failures=$((failures + 1))
    else
      echo "ok   $name"
    fi
  }

  fixture; jobs jobs-11.1 success success success
  check "the queue's run that passed every required check is the proof" 11 "" "Run 11 of the merge queue passed"

  # A change of documents: the queue skipped the Mac's jobs, and merged on it.
  fixture; jobs jobs-11.1 success skipped success
  check "a required check the queue skipped is one it merged on" 11 "" "Run 11"

  fixture; jobs jobs-11.1 success failure success
  check "a required check that failed is no proof" "" "" "run 11 did not pass 'samples'"

  # The Mac's job no runner took ends cancelled.
  fixture; jobs jobs-11.1 success cancelled success
  check "a required check that was cancelled is no proof" "" "" "run 11 did not pass 'samples'"

  fixture; printf 'success\ttest (ubuntu-latest, web)\nsuccess\tsamples (macos-13)\nsuccess\topenspec\n' > "$work/case/jobs-11.1"
  check "a check the run never reported is no proof, whatever has a name like it" "" "" "run 11 did not pass 'samples'"

  fixture; rm "$work/case/runs.1"
  check "a commit that did not come through the queue has none" "" "" "no merge group ran ci.yml on it"

  # The queue built the commit twice, and the second time it passed.
  fixture; printf '10\n11\n' > "$work/case/runs.1"; jobs jobs-10.1 success cancelled success; jobs jobs-11.1 success success success
  check "a second run of the commit is read when the first proves nothing" 11 "" "Run 11"

  fixture; jobs jobs-11.1 success null success; jobs jobs-11.2 success success success
  check "a check that has not ended is read again" 11 "10" "Run 11"

  fixture; jobs jobs-11.1 success null success
  check "a check that never ends is given up on" "" "10 10" "run 11 did not pass 'samples'"

  fixture; jobs jobs-11.1 success success success; rm "$work/case/required.1"
  check "with no required check nothing is a proof" "" "" "require no check"

  local broken
  for broken in required.1 runs.1 jobs-11.1; do
    fixture; jobs jobs-11.1 success success success; echo '!gh: Server Error (HTTP 502)' > "$work/case/$broken"
    check "a read of ${broken%.1} the API fails is no proof" "" "" "could not be read: gh: Server Error (HTTP 502)"
  done

  if [ "$failures" -ne 0 ]; then
    echo "::error::queue-proof self-test: $failures of $cases cases failed." >&2
    return 1
  fi
  echo "queue-proof self-test: $cases cases pass."
}

self=$(cd "$(dirname "$0")" && pwd)/$(basename "$0")
case "${1:-}" in
  "") prove ;;
  --self-test) self_test ;;
  *) echo "usage: scripts/queue-proof.sh [--self-test]" >&2; exit 2 ;;
esac
