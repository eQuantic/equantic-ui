#!/usr/bin/env bash
# What a job that runs on a Mac answered, in however many times CI asked GitHub for one (#2678).
#
#   EQ_ASKS='<toJSON(needs)>' scripts/mac-asks.sh <work>   pass when an ask of mac-<work> passed
#   scripts/mac-asks.sh --self-test                        prove every answer, and how ci.yml asks
#
# GitHub's hosted macOS arm64 pool gives a job no runner four times in ten, and more on a bad day: the job ends
# cancelled after 15 to 25 minutes with "The job was not acquired by Runner of type hosted even after
# multiple attempts". One such job failed its whole merge group, and the queue dropped the pull request
# with every other job green. So ci.yml asks again inside the run: `mac-<work>-1` is the job, and
# `mac-<work>-2` to `-5` are the same steps, each asked for only when no runner took the one before it.
# The job under the name the ruleset requires (`test (macos-latest)`, `samples`) runs on Linux and reads
# them here.
#
#   success      a Mac ran it and it passed. The answer is yes.
#   abandoned    no runner took it, and the next one is asked for.
#   skipped      it was never made.
#   any other    a Mac took it and it did not pass, and nothing asks again. A red test is never tried twice,
#                and neither is a job out of time, or one whose Mac was lost halfway: a test may have been red
#                before, and nothing is left that says so.
#
# `abandoned` is measured (runs 51393529349 and 51450564312), and not one of the four words GitHub's
# documentation gives: its API calls the same job `cancelled`, as it does one out of time. If GitHub ever says
# another, no ask is made after the first and the check fails, which is what it did before any of this. It
# never passes for it.
#
# GitHub calls a run failed when any of its asks went without, whatever came after and `continue-on-error` or not
# (run 51450564312). A merge group goes by the checks the ruleset requires, and none of them is an ask.
#
# A run the sweep cancelled (scripts/cancel-discarded-merge-groups.sh) asks for nothing more: each later
# ask is `!cancelled()`, and so is the reader, which then ends cancelled and never as skipped, since a
# skipped check counts as passed.
#
# When no runner took any ask it fails with GitHub's own words, "was not acquired by Runner", which is what
# scripts/rerun-starved-jobs.sh looks for: on a push or a run by hand it then runs the asks again. Both go by
# one rule: only a job no runner took is asked for again.
set -euo pipefail

asks=5

# answer <work>: reads $EQ_ASKS, says what the asks of <work> ended in, and exits with it.
answer() {
  local work=$1 rows n result starved=0
  rows=$(jq -r --arg work "$work" '
    to_entries
    | map(select(.key | test("^mac-" + $work + "-[0-9]+$")) | {n: (.key | split("-") | last | tonumber), v: .value})
    | sort_by(.n)[] | "\(.n)\t\(.v.result)"' <<< "${EQ_ASKS:?EQ_ASKS holds the needs of the job that reads them}")
  if [ -z "$rows" ]; then
    echo "::error::No ask of mac-$work is among the jobs this one needs, so nothing says a Mac ran it."
    return 1
  fi
  while IFS=$'\t' read -r n result; do
    case "$result" in
      success)
        echo "A Mac ran it and it passed, at ask $n. Asks before it that no runner took: $starved."
        return 0 ;;
      abandoned)
        echo "Ask $n: no runner took it."
        starved=$((starved + 1)) ;;
      skipped)
        echo "::error::Ask $n was never made, and no ask before it passed, so nothing says a Mac ran it."
        return 1 ;;
      *)
        echo "::error::Ask $n ended in '$result', and nothing asks for it again. Its log is in the job of this name that ends in \"ask $n\", and stops halfway if its Mac was lost."
        return 1 ;;
    esac
  done <<< "$rows"
  echo "::error::GitHub gave it no Mac: each of its $starved asks was not acquired by Runner of type hosted. No test failed, and none ran."
  return 1
}

# ---- how ci.yml asks -------------------------------------------------------------------------------
# GitHub has no loop over jobs, so each ask is a job of its own and nothing but this keeps them the same.

# token <work>: what the token of an ask may do, as ci.yml must write it: read, and no more than its steps ask for.
# The tests check out the wiki as the merge group leaves it, which reads the group's pull requests.
token() {
  echo "    permissions:"
  echo "      contents: read"
  [ "$1" != tests ] || echo "      pull-requests: read"
}

# later_ask <work> <check name> <ask> <minutes>: the job of an ask after the first, as ci.yml must write it.
later_ask() {
  local work=$1 check=$2 n=$3 minutes=$4 before=mac-$1-$(($3 - 1))
  cat <<YAML
  mac-$work-$n:
    name: $check, ask $n
    needs: [$before]
    if: \${{ !cancelled() && needs.$before.result == 'abandoned' }}
    runs-on: macos-latest
$(token "$work")
    timeout-minutes: $minutes
    steps: *mac-$work
YAML
}

# reader <work> <job> <check name>: the job of a required name, as ci.yml must write it. `!cancelled()` and no
# other status function: without one, an ask no runner took would skip it, and a skipped check counts as passed.
# Its token reads the runs, which is where the proof of a tag's commit is.
reader() {
  local work=$1 job=$2 check=$3 n asks_of=""
  for ((n = 1; n <= asks; n++)); do asks_of="$asks_of, mac-$work-$n"; done
  echo "  $job:"
  [ "$job" = "$check" ] || echo "    name: $check"
  cat <<YAML
    needs: [changes, test-runtime$asks_of]
    if: \${{ !cancelled() && github.event_name != 'pull_request' && needs.changes.outputs.code != 'false' && needs.test-runtime.result == 'success' }}
    runs-on: ubuntu-latest
    permissions:
      actions: read
      contents: read
    timeout-minutes: 240
    steps:
      - uses: actions/checkout@v4
      - name: The commit's own run proves it
        if: startsWith(github.ref, 'refs/tags/v')
        env:
          GH_TOKEN: \${{ github.token }}
        run: ./scripts/commit-proof.sh '$check'
      - name: What the asks for a Mac ended in
        if: \${{ !startsWith(github.ref, 'refs/tags/v') }}
        env:
          EQ_ASKS: \${{ toJSON(needs) }}
        run: ./scripts/mac-asks.sh $work
YAML
}

# job <file> <id>: the lines of a job, its own first, without comments.
job() {
  awk -v id="$2" '
    /^  [A-Za-z0-9_-]+:/ { on = ($0 == "  " id ":") }
    on && !/^[[:space:]]*#/ && NF { print }' "$1"
}

# behind <file> <job>...: every job whose chain of needs holds one of these, a line each, however its needs are written.
behind() {
  local file=$1
  shift
  awk -v roots="$*" '
    /^  [A-Za-z0-9_-]+:/ { id = $1; sub(/:$/, "", id); ids[++count] = id; on = 0; next }
    /^[[:space:]]*#/ { next }
    /^    ["A-Za-z]/ { on = /^    "?needs"?:/ }
    on { line = $0; sub(/#.*/, "", line); gsub(/[^A-Za-z0-9_-]+/, " ", line); needs[id] = needs[id] " " line }
    END {
      split(roots, root, " ")
      for (r in root) held[root[r]] = 1
      do {
        grew = 0
        for (i = 1; i <= count; i++) {
          if (ids[i] in held) continue
          size = split(needs[ids[i]], need, " ")
          for (k = 1; k <= size; k++) if (need[k] in held) { held[ids[i]] = 1; found[ids[i]] = 1; grew = 1 }
        }
      } while (grew)
      for (i = 1; i <= count; i++) if (ids[i] in found) print ids[i]
    }' "$file"
}

# waits_for <job>: what a job that comes after an ask waits for, and when it runs, as ci.yml must write them.
#
# GitHub's default rule reads the whole chain of a job, so an ask that was not made, and on a tag none is, skips every
# job behind it that names no result: a release was gated and published by no one, in a green run (51407532997). So each
# of these names the result of every job it needs. A condition can be loosened in more ways than a check can tell apart,
# with a `||`, a need taken out or one more reason to be skipped, so it is held whole: a change to one is made here too.
waits_for() {
  case "$1" in
    # The packages are made by a job of their own, on Windows, that no rule requires. This one is required, and runs
    # whatever became of it: skipped, it would count as passed.
    build-packages) cat <<'YAML'
    needs: [changes, build-platform-runtimes, pack]
    if: ${{ !cancelled() && github.event_name != 'pull_request' && needs.changes.outputs.code != 'false' && needs.build-platform-runtimes.result == 'success' }}
YAML
    ;;
    main-ran-whole) cat <<'YAML'
    needs: [changes, build-packages, test, test-macos, samples, aot-windows, browser]
    if: |
      !cancelled()
      && github.event_name == 'push' && github.ref == 'refs/heads/main'
      && needs.changes.result == 'success'
      && needs.build-packages.result == 'success'
      && needs.test.result == 'success'
      && needs.test-macos.result == 'success'
      && needs.samples.result == 'success'
      && needs.aot-windows.result == 'success'
      && needs.browser.result == 'success'
YAML
    ;;
    # What names its needs reads no further than them, so the gate names `changes`, which the default rule read for it.
    gate-templates) cat <<'YAML'
    needs: [changes, build-packages, test, test-macos, samples]
    if: |
      !cancelled()
      && startsWith(github.ref, 'refs/tags/v')
      && needs.changes.result == 'success'
      && needs.build-packages.result == 'success'
      && needs.test.result == 'success'
      && needs.test-macos.result == 'success'
      && needs.samples.result == 'success'
YAML
    ;;
    # By hand there is no gate, and on a tag a gate that was skipped is one that did not hold.
    publish-github) cat <<'YAML'
    needs: [build-packages, gate-templates, test, test-macos, samples, known-defects]
    if: |
      !cancelled()
      && (startsWith(github.ref, 'refs/tags/v') || github.event_name == 'workflow_dispatch')
      && needs.build-packages.result == 'success'
      && needs.test.result == 'success'
      && needs.test-macos.result == 'success'
      && needs.samples.result == 'success'
      && needs.known-defects.result == 'success'
      && (needs.gate-templates.result == 'success' || !startsWith(github.ref, 'refs/tags/v'))
YAML
    ;;
    publish-nuget) cat <<'YAML'
    needs: [gate-templates, known-defects]
    if: ${{ !cancelled() && startsWith(github.ref, 'refs/tags/v') && needs.known-defects.result == 'success' && needs.gate-templates.result == 'success' }}
YAML
    ;;
    release-github) cat <<'YAML'
    needs: publish-nuget
    if: ${{ !cancelled() && startsWith(github.ref, 'refs/tags/v') && needs.publish-nuget.result == 'success' }}
YAML
    ;;
    *) return 1 ;;
  esac
}

# forgiven <file>: every job, or step of one, whose failure does not count, a line each.
forgiven() {
  awk '
    /^  [A-Za-z0-9_-]+:/ { id = $1; sub(/:$/, "", id); step = ""; next }
    /^[[:space:]]*#/ { next }
    /^      - / { step = $0; sub(/^      - (name: )?/, "", step) }
    /^ +(- )?"?continue-on-error"?:/ { print id ": " (step == "" ? "the whole job" : step) }' "$1"
}

# wiring <ci.yml>: what is wrong with how it asks for a Mac, a line each.
wiring() {
  local file=$1 work check reader minutes n body id want
  while IFS='|' read -r work reader check minutes; do
    body=$(job "$file" "mac-$work-1")
    for line in "    name: $check, ask 1" "    runs-on: macos-latest" "    timeout-minutes: $minutes" "    steps: &mac-$work"; do
      grep -qxF -- "$line" <<< "$body" || echo "mac-$work-1 does not hold the line:$line"
    done
    grep -qxF -- "    if: \${{ !cancelled() && github.event_name != 'pull_request' && !startsWith(github.ref, 'refs/tags/v') && needs.changes.outputs.code != 'false' && needs.test-runtime.result == 'success' }}" <<< "$body" ||
      echo "mac-$work-1 takes a Mac on a pull request, on a tag or in a cancelled run"
    [ "$(awk '/^    [^ ]/ { on = /^    permissions:/ } on' <<< "$body")" = "$(token "$work")" ] ||
      echo "the token of mac-$work-1 may do another thing than its steps ask for"
    for ((n = 2; n <= asks; n++)); do
      [ "$(job "$file" "mac-$work-$n")" = "$(later_ask "$work" "$check" "$n" "$minutes")" ] || echo "mac-$work-$n is not ask $n of mac-$work-1"
    done
    # Whole, its steps' conditions among it: a required check that ran no step is as green as one that passed.
    body=$(diff <(reader "$work" "$reader" "$check") <(job "$file" "$reader")) ||
      echo "$reader is not the job that reads the asks of mac-$work: $(grep '^[<>]' <<< "$body" | tr '\n' ' ')"
  done <<'WORKS'
tests|test-macos|test (macos-latest)|360
samples|samples|samples|60
WORKS
  # Every job behind an ask, or behind the packages, waits for what it is written here to wait for.
  while read -r id; do
    case "$id" in mac-tests-*|mac-samples-*|test-macos|samples) continue ;; esac
    if ! want=$(waits_for "$id"); then
      echo "$id comes after an ask, and what it waits for is not written in scripts/mac-asks.sh"
      continue
    fi
    body=$(diff <(echo "$want") <(job "$file" "$id" | awk '/^    ["A-Za-z]/ { on = /^    "?(needs|if)"?:/ } on')) ||
      echo "$id does not wait for what it has to: $(grep '^[<>]' <<< "$body" | tr '\n' ' ')"
  done <<< "$(behind "$file" mac-tests-1 mac-samples-1 pack)"
  # GitHub calls a job that may fail a success when it fails, and a success is what every job here takes for a pass.
  while read -r body; do
    case "$body" in
      "discarded-merge-groups: Cancel the runs of the merge groups the queue discarded") ;;
      "test: Check out the wiki (for the docs guards)"|"mac-tests-1: Check out the wiki (for the docs guards)") ;;
      ?*) echo "a failure would read as passed: $body" ;;
    esac
  done <<< "$(forgiven "$file")"
  body=$(job "$file" build-packages)
  grep -qxF -- "            success) ;;" <<< "$body" && [ "$(grep -c -- '^            .*echo "::error::.*; exit 1 ;;$' <<< "$body")" = 2 ] ||
    echo "build-packages does not fail when the packages were not made"
  grep -qF -- 'abandoned) echo "::error::' <<< "$(grep -F -- "was not acquired by Runner" <<< "$body")" ||
    echo "build-packages does not say that no runner took the packages, so nothing asks for them again"
  # `Publish a release` takes a run's packages by their name, and does not ask whether their checks passed.
  [ "$(awk '/^  [A-Za-z0-9_-]+:/ { id = $1 } /^ +(- )?uses:/ { up = /upload-artifact@/ } up && /^ +name: nupkgs$/ { print id }' "$file")" = "build-packages:" ] &&
    [ "$(tail -n 6 <<< "$body")" = "$(last_step)" ] ||
    echo "packages a release would publish are uploaded before build-packages checked them"
  # Any other job on a Mac would fail a merge group the first time no runner took it. The template gate is the one
  # other, on a tag, whose run is run again when a job was starved. The macOS runtimes are packed on Linux, and only
  # the name the ruleset requires is a Mac's.
  awk '/^  [A-Za-z0-9_-]+:/ { id = $1; sub(/:$/, "", id) } /^ *#/ { next }
    /macos-(latest|[0-9])/ && id !~ /^(mac-(tests|samples)-[1-5]|test-macos|gate-templates|build-platform-runtimes)$/ && !said[id]++ {
      print "a Mac is asked for once only by " id }' "$file"
  grep -qxF -- "    runs-on: \${{ needs.changes.outputs.code != 'false' && matrix.os == 'windows-latest' && 'windows-latest' || 'ubuntu-latest' }}" <<< "$(job "$file" build-platform-runtimes)" ||
    echo "a Mac is asked for once only by build-platform-runtimes"
  # Where this runs on a pull request has to stop its merge, and the ruleset requires that job.
  grep -qF -- "run: ./scripts/mac-asks.sh --self-test" <<< "$(job "$file" wiki-checkout)" ||
    echo "the self-test of the asks is not in a job the ruleset requires"
}

# last_step: how build-packages ends, once every check has passed.
last_step() {
  cat <<'YAML'
      - name: Upload All NuGet Packages
        uses: actions/upload-artifact@v4
        with:
          name: nupkgs
          retention-days: ${{ startsWith(github.ref, 'refs/tags/') && 90 || 3 }}
          path: nupkgs/*.nupkg
YAML
}

self_test() {
  local work cases=0 failures=0 root file found
  root=$(cd "$(dirname "$self")/.." && pwd)
  file="$root/.github/workflows/ci.yml"
  work=$(mktemp -d)
  trap 'rm -rf "$work"' RETURN

  # check <case> <expected exit> <a line it says> <the results of the asks of `samples`, in order>
  check() {
    local name=$1 want=$2 says=$3 got=0 json='{"changes":{"result":"success","outputs":{"code":"true"}},"test-runtime":{"result":"success","outputs":{}}' n=0 ask
    shift 3
    for ask in "$@"; do n=$((n + 1)); json="$json,\"mac-samples-$n\":{\"result\":\"$ask\",\"outputs\":{}}"; done
    cases=$((cases + 1))
    EQ_ASKS="$json}" bash "$self" samples > "$work/out" 2>&1 || got=$?
    if [ "$got" = "$want" ] && grep -qF -- "$says" "$work/out"; then echo "ok   $name"; else
      echo "FAIL $name: exit $got (want $want), wants: $says" >&2; sed 's/^/  | /' "$work/out" >&2; failures=$((failures + 1)); fi
  }
  check "the first ask passed" 0 "at ask 1. Asks before it that no runner took: 0" success skipped skipped skipped skipped
  check "no runner took the first, and the second passed" 0 "at ask 2. Asks before it that no runner took: 1" abandoned success skipped skipped skipped
  check "only the last ask got a runner" 0 "at ask 5. Asks before it that no runner took: 4" abandoned abandoned abandoned abandoned success
  check "a red test at the first ask, or a Mac lost halfway" 1 "::error::Ask 1 ended in 'failure', and nothing asks for it again" failure skipped skipped skipped skipped
  check "a red test at a later ask" 1 "::error::Ask 3 ended in 'failure'" abandoned abandoned failure skipped skipped
  check "a Mac that ran out of time" 1 "::error::Ask 1 ended in 'cancelled'" cancelled skipped skipped skipped skipped
  check "a red ask with a later one that passed" 1 "::error::Ask 1 ended in 'failure'" failure success skipped skipped skipped
  check "GitHub has another word for a job no runner took" 1 "::error::Ask 1 ended in 'unclaimed'" unclaimed skipped skipped skipped skipped
  # What has a run asked for again by itself is that no runner took the job, so nothing else may say it.
  cases=$((cases + 1))
  if grep -qF "was not acquired by Runner" "$work/out"; then
    echo "FAIL an ask that did not pass is told in the words that have a run asked for again" >&2; failures=$((failures + 1))
  else echo "ok   an ask that did not pass is not told in the words that have a run asked for again"; fi
  check "no ask got a runner, in the words the rerun looks for" 1 "each of its 5 asks was not acquired by Runner" abandoned abandoned abandoned abandoned abandoned
  check "nothing was asked" 1 "::error::Ask 1 was never made" skipped skipped skipped skipped skipped
  check "a later ask that should have been made was not" 1 "::error::Ask 2 was never made" abandoned skipped skipped skipped skipped
  check "the asks are not among its needs" 1 "::error::No ask of mac-samples is among"

  cases=$((cases + 1))
  found=$(wiring "$file")
  if [ -z "$found" ]; then echo "ok   ci.yml asks again, up to $asks times, only when no runner took the job"; else
    echo "FAIL ci.yml: how it asks for a Mac" >&2; sed 's/^/  | /' <<< "$found" >&2; failures=$((failures + 1)); fi

  # control <what it breaks> <the line that must be said> <sed expression>: a broken ci.yml has to fail,
  # and an expression that changes nothing is a control that no longer controls.
  control() {
    cases=$((cases + 1))
    sed -e "$3" "$file" > "$work/ci.yml"
    if cmp -s "$file" "$work/ci.yml"; then
      echo "FAIL the control '$1' changed nothing: its edit no longer matches ci.yml" >&2; failures=$((failures + 1)); return
    fi
    found=$(wiring "$work/ci.yml")
    if grep -qF -- "$2" <<< "$found"; then echo "ok   a ci.yml that $1 fails"; else
      echo "FAIL a ci.yml that $1 passes" >&2; sed 's/^/  | /' <<< "$found" >&2; failures=$((failures + 1)); fi
  }
  control "asks again in a run that was cancelled" "mac-samples-3 is not ask 3" "s/if: \${{ !cancelled() && needs.mac-samples-2/if: \${{ always() \&\& needs.mac-samples-2/"
  control "tries a red test, or one whose Mac was lost, again" "mac-tests-2 is not ask 2" "s/needs.mac-tests-1.result == 'abandoned'/needs.mac-tests-1.result != 'success'/"
  control "tries a job out of time again" "mac-tests-4 is not ask 4" "s/needs.mac-tests-3.result == 'abandoned'/(needs.mac-tests-3.result == 'abandoned' || needs.mac-tests-3.result == 'cancelled')/"
  control "takes a red first ask for one that passed" "a failure would read as passed: mac-samples-1: the whole job" "/^  mac-samples-1:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: true/"
  control "takes a red later ask for one that passed" "mac-tests-5 is not ask 5" "/^  mac-tests-5:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: true/"
  control "takes a red test for one that passed" "a failure would read as passed: test: the whole job" "/^  test:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: true/"
  control "takes a red gate for one that held" "a failure would read as passed: gate-templates: the whole job" "/^  gate-templates:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: \${{ matrix.os == 'macos-latest' }}/"
  control "takes a red step of the Mac's tests for one that passed" "a failure would read as passed: mac-tests-1: " "/^  mac-tests-1:/,/^  mac-tests-2:/s/^        run: .*macos-tests.sh --run/        continue-on-error: true\\
&/"
  control "forgives a check of the packages" "a failure would read as passed: build-packages: Every assembly" "/^      - name: Every assembly a package ships/a\\
        continue-on-error: true
"
  control "runs other steps the second time" "mac-samples-2 is not ask 2" "/^  mac-samples-2:/,/^  mac-samples-3:/s/steps: \*mac-samples/steps: *mac-tests/"
  control "takes a Mac for a pull request" "mac-tests-1 takes a Mac on a pull request" "/^  mac-tests-1:/,/^    runs-on:/s/github.event_name != 'pull_request' && //"
  control "gives the Mac's tests the default token, which may write" "the token of mac-tests-1 may do another thing" "/^  mac-tests-1:/,/^    timeout-minutes:/{
    /^    permissions:/d
    /^      contents: read/d
    /^      pull-requests: read/d
  }"
  control "gives an ask a token that may write" "the token of mac-samples-1 may do another thing" "/^  mac-samples-1:/,/^    timeout-minutes:/s/contents: read/contents: write/"
  control "gives a later ask another token than the first" "mac-tests-3 is not ask 3" "/^  mac-tests-3:/,/^    timeout-minutes:/{
    /^      pull-requests: read/d
  }"
  control "reads a tag's proof with a token that cannot read the runs" "test-macos is not the job that reads" "/^  test-macos:/,/^    timeout-minutes:/{
    /^      actions: read/d
  }"
  control "asks once for one more Mac" "a Mac is asked for once only by pack" "/^  pack:/,/^    runs-on:/s/runs-on: .*/runs-on: macos-latest/"
  control "asks once for a Mac through a matrix" "a Mac is asked for once only by test" "/^  test:/,/^    steps:/s/windows-latest\]/windows-latest, macos-latest]/"
  control "packs the macOS runtimes on a Mac" "a Mac is asked for once only by build-platform-runtimes" "/^  build-platform-runtimes:/,/^    strategy:/s/^    runs-on: .*/    runs-on: \${{ matrix.os }}/"
  control "reads four asks of five" "samples is not the job that reads" "s/, mac-samples-5\]/]/"
  control "skips the reader when an ask was starved" "samples is not the job that reads" "/^  samples:/,/^    runs-on:/s/!cancelled() && //"
  control "leaves the run green for a red test" "samples is not the job that reads" "/^  samples:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: true/"
  control "reads the asks on a tag alone, and passes having read nothing" "test-macos is not the job that reads" "/^  test-macos:/,/mac-asks.sh tests/s/if: \${{ !startsWith/if: \${{ startsWith/"
  control "gates a release by the default rule" "gate-templates does not wait for what it has to" "/^  gate-templates:/,/^    strategy:/{
    /^      /d
    s/^    if: .*/    if: startsWith(github.ref, 'refs\/tags\/v')/
  }"
  control "gates a release past a change nothing classified" "gate-templates does not wait for what it has to" "/^  gate-templates:/,/^    if:/s/needs: \[changes, /needs: [/"
  control "publishes by the default rule" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/!cancelled() && //"
  control "publishes past a gate that failed" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/ && needs.gate-templates.result == 'success'//"
  control "publishes past a gate a tag skipped" "publish-github does not wait for what it has to" "/^  publish-github:/,/^    runs-on:/s/|| !startsWith(github.ref, 'refs\/tags\/v'))/|| needs.gate-templates.result == 'skipped')/"
  control "publishes to nuget.org past a known defect" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/ && needs.known-defects.result == 'success'//"
  control "publishes to GitHub Packages past a known defect" "publish-github does not wait for what it has to" "/^  publish-github:/,/^    runs-on:/{
    /needs.known-defects.result/d
  }"
  control "publishes for one more reason" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/ && needs.gate-templates.result == 'success' }}/ \&\& needs.gate-templates.result == 'success' \&\& (github.ref_type == 'tag') || (github.event_name == 'workflow_dispatch') }}/"
  control "publishes when the gate did not hold" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/&& needs.gate-templates.result == 'success' }}/\&\& !(needs.gate-templates.result == 'success' \&\& true) }}/"
  control "publishes past the tests of the other systems" "publish-github does not wait for what it has to" "/^  publish-github:/,/^    runs-on:/{
    s/gate-templates, test, /gate-templates, /
    /needs.test.result/d
  }"
  control "publishes what no gate saw" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/gate-templates/build-packages/g"
  control "writes the gate it needs in quotes, by the default rule" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/{
    s/^    needs: .*/    needs: 'gate-templates'/
    s/^    if: .*/    if: startsWith(github.ref, 'refs\/tags\/v')/
  }"
  control "needs the gate on a line of its own" "publish-nuget does not wait for what it has to" "/^  publish-nuget:/,/^    runs-on:/s/^    needs: \[gate-templates, known-defects\]/    needs:\\
      - known-defects\\
      - gate-templates/"
  control "calls main whole with a red test" "main-ran-whole does not wait for what it has to" "/^  main-ran-whole:/,/^    runs-on:/{
    /needs.samples.result/d
  }"
  control "has a job after an ask that nobody wrote down" "aot-windows comes after an ask, and what it waits for is not written" "/^  aot-windows:/,/^    if:/s/^    needs: .*/    needs: [changes,\\
      samples]/"
  control "skips build-packages when nothing was packed" "build-packages does not wait for what it has to" "/^  build-packages:/,/^    runs-on:/s/!cancelled() && //"
  control "skips build-packages when the packages did not build" "build-packages does not wait for what it has to" "/^  build-packages:/,/^    runs-on:/s/ }}/ \&\& needs.pack.result == 'success' }}/"
  control "passes with no packages made" "build-packages does not fail" "/^  build-packages:/,/^  test:/s/; exit 1 ;;/ ;;/"
  control "leaves packages no runner made for a person to ask for" "build-packages does not say that no runner took" "/^  build-packages:/,/^  test:/s/ was not acquired by Runner of type hosted/ was never built/"
  control "uploads the packages before it checks them" "are uploaded before build-packages checked them" "/^  build-packages:/,/^  test:/{
    /^      - name: The packed design engine/,/^        run:/d
    /^          path: nupkgs\/\*.nupkg/a\\
      - name: The packed design engine draws a frame\\
        run: ./scripts/check-design-engine-package.sh nupkgs
  }"
  control "uploads the packages whatever their checks said" "are uploaded before build-packages checked them" "/^      - name: Upload All NuGet Packages/a\\
        if: always()
"
  control "publishes what nothing checked" "are uploaded before build-packages checked them" "/^  pack:/,/^  build-packages:/s/name: packed/name: nupkgs/"
  control "proves this where no rule requires it" "is not in a job the ruleset requires" "/^  wiki-checkout:/,/^  discarded-merge-groups:/s/mac-asks.sh --self-test/mac-asks.sh --help/"

  if [ "$failures" -gt 0 ]; then
    echo "::error::The self-test of how CI asks for a Mac failed $failures of $cases cases." >&2
    return 1
  fi
  echo "The self-test of how CI asks for a Mac passed all $cases cases."
}

self=$(cd "$(dirname "$0")" && pwd)/$(basename "$0")
case "${1:-}" in
  --self-test) self_test ;;
  tests|samples) answer "$1" ;;
  *) echo "usage: EQ_ASKS='<toJSON(needs)>' $0 tests|samples | --self-test" >&2; exit 2 ;;
esac
