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
# `mac-<work>-2` to `-5` are the same steps, each asked for only when no Mac answered the one before it.
# The job under the name the ruleset requires (`test (macos-latest)`, `samples`) runs on Linux and reads
# them here.
#
# Each ask says two things of itself, in outputs: `taken`, from its first step, and `passed`, from its last.
#
#   `passed`                 a Mac ran it and it passed. The answer is yes.
#   `taken` and no `passed`  a Mac took it. A red test or a job out of time is an answer, and nothing asks
#                            again: a red test is never tried twice.
#   neither                  no Mac answered, and the next one is asked for. No runner took it, or the one
#                            that did was lost before it could say anything.
#
# They decide, and never `needs.<ask>.result`, since GitHub does not write down what that says of a job no
# runner took: its documentation gives four words, and what the next job read was a fifth, `abandoned`
# (run 51393529349), where the API says `cancelled`. That word only chooses between two messages: a job whose
# runner was lost reads as any that failed (run 51400398504). An ask may fail without failing the run
# (`continue-on-error`), so main is not red for a Mac that came at the second ask, and the job that reads
# them is what fails.
#
# A run the sweep cancelled (scripts/cancel-discarded-merge-groups.sh) asks for nothing more: each later
# ask is `!cancelled()`, and so is the reader, which then ends cancelled and never as skipped, since a
# skipped check counts as passed.
#
# When no runner took any ask it fails with GitHub's own words, "was not acquired by Runner", which is what
# scripts/rerun-starved-jobs.sh looks for: on a push or a run by hand it then runs the asks again. When a Mac
# was lost halfway it does not say them: a change that takes its runner down with it would have fifteen more.
set -euo pipefail

asks=5

# answer <work>: reads $EQ_ASKS, says what the asks of <work> ended in, and exits with it.
answer() {
  local work=$1 rows n result taken passed starved=0 lost=0
  rows=$(jq -r --arg work "$work" '
    to_entries
    | map(select(.key | test("^mac-" + $work + "-[0-9]+$")) | {n: (.key | split("-") | last | tonumber), v: .value})
    | sort_by(.n)[] | "\(.n)\t\(.v.result)\t\(.v.outputs.taken // "-")\t\(.v.outputs.passed // "-")"' <<< "${EQ_ASKS:?EQ_ASKS holds the needs of the job that reads them}")
  if [ -z "$rows" ]; then
    echo "::error::No ask of mac-$work is among the jobs this one needs, so nothing says a Mac ran it."
    return 1
  fi
  while IFS=$'\t' read -r n result taken passed; do
    if [ "$passed" = true ]; then
      echo "A Mac ran it and it passed, at ask $n. Asks before it that no Mac answered: $((starved + lost))."
      return 0
    fi
    if [ "$taken" = true ]; then
      echo "::error::A Mac took ask $n and it did not pass. Its log is in the job of this name that ends in \"ask $n\"."
      return 1
    fi
    if [ "$result" = skipped ]; then
      echo "::error::Ask $n was never made, and no ask before it passed, so nothing says a Mac ran it."
      return 1
    fi
    # Measured: a job no runner took reads `abandoned`, and one whose runner was lost reads as any that failed,
    # `success` here since an ask may fail. Neither said it was taken.
    if [ "$result" = abandoned ]; then
      echo "Ask $n: no runner took it."
      starved=$((starved + 1))
    else
      echo "Ask $n: a Mac took it and was lost before it could answer ($result)."
      lost=$((lost + 1))
    fi
  done <<< "$rows"
  # Never in GitHub's words for a job no runner took: those are what has a run asked for again by itself, and
  # what a change does to its runner is for a person to read.
  if [ "$lost" -gt 0 ]; then
    echo "::error::No Mac answered it: $lost of its asks lost their Mac halfway, and no runner took the other $starved. The log of a lost one ends where its Mac did, in the job of this name that ends in the ask's number."
    return 1
  fi
  echo "::error::GitHub gave it no Mac: each of its $starved asks was not acquired by Runner of type hosted. No test failed, and none ran to its end."
  return 1
}

# ---- how ci.yml asks -------------------------------------------------------------------------------
# GitHub has no loop over jobs, so each ask is a job of its own and nothing but this keeps them the same.

# later_ask <work> <check name> <ask> <minutes>: the job of an ask after the first, as ci.yml must write it.
later_ask() {
  local work=$1 check=$2 n=$3 minutes=$4 before=mac-$1-$(($3 - 1))
  cat <<YAML
  mac-$work-$n:
    name: $check, ask $n
    needs: [$before]
    if: \${{ !cancelled() && needs.$before.result != 'skipped' && needs.$before.outputs.taken != 'true' }}
    runs-on: macos-latest
    timeout-minutes: $minutes
    continue-on-error: true
    outputs: *answer
    steps: *mac-$work
YAML
}

# job <file> <id>: the lines of a job, its own first, without comments.
job() {
  awk -v id="$2" '
    /^  [A-Za-z0-9_-]+:/ { on = ($0 == "  " id ":") }
    on && !/^[[:space:]]*#/ && NF { print }' "$1"
}

# behind <file> <job>...: every job whose chain holds one of these, and what is wrong with its condition, a line each.
# One pass of awk: a process for each line of a workflow this long takes minutes on a busy machine.
behind() {
  local file=$1
  shift
  awk -v roots="$*" -v q="'" '
    /^  [A-Za-z0-9_-]+:/ { id = $1; sub(/:$/, "", id); ids[++count] = id; on = 0; next }
    /^    needs:/ { line = $0; sub(/^    needs: */, "", line); gsub(/[],[]/, " ", line); needs[id] = line }
    /^    if:/ { on = 1; condition[id] = $0; next }
    /^    [A-Za-z]/ { on = 0 }
    on && !/^ *#/ { condition[id] = condition[id] $0 }
    END {
      split(roots, root, " ")
      for (r in root) held[root[r]] = 1
      do {
        grew = 0
        for (i = 1; i <= count; i++) {
          id = ids[i]
          if (id in held) continue
          size = split(needs[id], need, " ")
          for (k = 1; k <= size; k++) if (need[k] in held) { held[id] = 1; found[id] = 1; grew = 1 }
        }
      } while (grew)
      for (i = 1; i <= count; i++) {
        id = ids[i]
        if (!(id in found)) continue
        if (!index(condition[id], "!cancelled()") && !index(condition[id], "always()")) print id " is skipped with the asks that were not made"
        size = split(needs[id], need, " ")
        for (k = 1; k <= size; k++)
          if (!index(condition[id], "needs." need[k] ".result == " q "success" q)) print id " does not say that " need[k] " passed"
      }
    }' "$file"
}

# wiring <ci.yml>: what is wrong with how it asks for a Mac, a line each.
wiring() {
  local file=$1 work check reader minutes n text body names others
  text=$(cat "$file")
  while IFS='|' read -r work reader check minutes; do
    body=$(job "$file" "mac-$work-1")
    for line in "    name: $check, ask 1" "    runs-on: macos-latest" "    timeout-minutes: $minutes" "    continue-on-error: true" "    steps: &mac-$work" \
      '      - { name: A Mac took this ask, id: taken, run: '\''echo "taken=true" >> "$GITHUB_OUTPUT"'\'' }'; do
      grep -qxF -- "$line" <<< "$body" || echo "mac-$work-1 does not hold the line:$line"
    done
    [ "$(grep -A1 -xF -- "    steps: &mac-$work" <<< "$body" | tail -1)" = '      - { name: A Mac took this ask, id: taken, run: '\''echo "taken=true" >> "$GITHUB_OUTPUT"'\'' }' ] ||
      echo "mac-$work-1 does not say it was taken before anything else"
    [ "$(tail -1 <<< "$body")" = '      - { name: And passed it, id: passed, run: '\''echo "passed=true" >> "$GITHUB_OUTPUT"'\'' }' ] ||
      echo "mac-$work-1 does not say it passed after everything else"
    grep -qF -- "    if: \${{ !cancelled() && github.event_name != 'pull_request' && !startsWith(github.ref, 'refs/tags/v') && " <<< "$body" ||
      echo "mac-$work-1 takes a Mac on a pull request, on a tag or in a cancelled run"
    names="changes, test-runtime, mac-$work-1"
    for ((n = 2; n <= asks; n++)); do
      [ "$(job "$file" "mac-$work-$n")" = "$(later_ask "$work" "$check" "$n" "$minutes")" ] || echo "mac-$work-$n is not ask $n of mac-$work-1"
      names="$names, mac-$work-$n"
    done
    body=$(job "$file" "$reader")
    grep -qxF -- "    needs: [$names]" <<< "$body" || echo "$reader does not need every ask"
    # `!cancelled()` and no other status function: without one, a cancelled ask would skip the reader, and
    # a skipped check counts as passed.
    grep -qF -- "    if: \${{ !cancelled() && github.event_name != 'pull_request' && " <<< "$body" || echo "$reader can be skipped by an ask no runner took"
    grep -qxF -- "    runs-on: ubuntu-latest" <<< "$body" || echo "$reader does not read on Linux"
    # An ask may fail without failing the run, so what fails it for a red test is this job.
    ! grep -qF -- "continue-on-error" <<< "$body" || echo "$reader can fail and leave the run green"
    grep -qxF -- "          EQ_ASKS: \${{ toJSON(needs) }}" <<< "$body" || echo "$reader does not hand over its needs"
    grep -qxF -- "        run: ./scripts/mac-asks.sh $work" <<< "$body" || echo "$reader does not read the asks of mac-$work"
  done <<'WORKS'
tests|test-macos|test (macos-latest)|360
samples|samples|samples|60
WORKS
  grep -A2 -xF -- "    outputs: &answer" <<< "$text" | tail -2 | cmp -s - <(printf '%s\n' '      taken: ${{ steps.taken.outputs.taken }}' '      passed: ${{ steps.passed.outputs.passed }}') ||
    echo "the asks do not hand over what they say of themselves"
  # The packages are made by a job of their own, on Windows, that no rule requires, and read as the asks are.
  body=$(job "$file" build-packages)
  grep -qF -- "    if: \${{ !cancelled() && " <<< "$body" || echo "build-packages can be skipped by packages that were not made"
  grep -qF -- '[ "$EQ_PACK" = success ] || {' <<< "$body" || echo "build-packages does not fail when the packages were not made"
  if [ "$(grep -cxF -- "          name: nupkgs" <<< "$body")" != 1 ] || grep -qxF -- "          name: nupkgs" <<< "$(job "$file" pack)"; then
    echo "packages a release would publish are uploaded before build-packages checked them"
  fi
  # GitHub's default rule reads the whole chain of a job, so an ask that was not made, and on a tag none is,
  # skips every job behind it that names no result: a release was gated and published by no one, in a green run.
  behind "$file" test-macos samples
  # Any other job on a Mac would fail a merge group the first time no runner took it. The template gate is
  # the one other, on a tag, whose run is run again when a job was starved.
  others=$(awk '/^  [A-Za-z0-9_-]+:/ { id = $1 } /^    runs-on:.*macos/ && id !~ /^mac-(tests|samples)-[1-5]:$/ { print id }' "$file")
  [ -z "$others" ] || echo "a Mac is asked for once only by $others"
}

self_test() {
  local work cases=0 failures=0 root file found
  root=$(cd "$(dirname "$self")/.." && pwd)
  file="$root/.github/workflows/ci.yml"
  work=$(mktemp -d)
  trap 'rm -rf "$work"' RETURN

  # check <case> <expected exit> <a line it says> <the asks of `samples`, in order: the word GitHub gives as
  # their result, which only `skipped` decides by, then +taken or +taken+passed>
  check() {
    local name=$1 want=$2 says=$3 got=0 json='{"changes":{"result":"success","outputs":{"code":"true"}},"test-runtime":{"result":"success","outputs":{}}' n=0 ask
    shift 3
    for ask in "$@"; do
      n=$((n + 1))
      case "$ask" in
        *+passed) json="$json,\"mac-samples-$n\":{\"result\":\"${ask%%+*}\",\"outputs\":{\"taken\":\"true\",\"passed\":\"true\"}}" ;;
        *+taken) json="$json,\"mac-samples-$n\":{\"result\":\"${ask%%+*}\",\"outputs\":{\"taken\":\"true\"}}" ;;
        *) json="$json,\"mac-samples-$n\":{\"result\":\"$ask\",\"outputs\":{}}" ;;
      esac
    done
    cases=$((cases + 1))
    EQ_ASKS="$json}" bash "$self" samples > "$work/out" 2>&1 || got=$?
    if [ "$got" = "$want" ] && grep -qF -- "$says" "$work/out"; then echo "ok   $name"; else
      echo "FAIL $name: exit $got (want $want), wants: $says" >&2; sed 's/^/  | /' "$work/out" >&2; failures=$((failures + 1)); fi
  }
  check "the first ask passed" 0 "at ask 1. Asks before it that no Mac answered: 0" success+taken+passed skipped skipped skipped skipped
  check "no runner took the first, and the second passed" 0 "at ask 2. Asks before it that no Mac answered: 1" abandoned success+taken+passed skipped skipped skipped
  check "only the last ask got a runner" 0 "at ask 5. Asks before it that no Mac answered: 4" abandoned abandoned abandoned abandoned success+taken+passed
  check "GitHub calls a job no runner took by the word its API uses" 0 "at ask 2" cancelled success+taken+passed skipped skipped skipped
  check "a red test at the first ask, which GitHub calls a success since it may fail" 1 "::error::A Mac took ask 1 and it did not pass" success+taken skipped skipped skipped skipped
  check "a red test at a later ask" 1 "::error::A Mac took ask 3 and it did not pass" abandoned abandoned success+taken skipped skipped
  check "a Mac that ran out of time" 1 "::error::A Mac took ask 1 and it did not pass" cancelled+taken skipped skipped skipped skipped
  check "a Mac lost halfway that had said it was taken" 1 "::error::A Mac took ask 1 and it did not pass" failure+taken skipped skipped skipped skipped
  check "a Mac lost halfway that said nothing, and the second passed" 0 "at ask 2. Asks before it that no Mac answered: 1" success success+taken+passed skipped skipped skipped
  check "a Mac lost halfway that said nothing, and no other was asked for" 1 "::error::Ask 2 was never made" success skipped skipped skipped skipped
  check "every Mac was lost halfway" 1 "::error::No Mac answered it: 5 of its asks lost their Mac halfway, and no runner took the other 0." success success success success success
  check "one Mac was lost halfway, and no runner took the others" 1 "::error::No Mac answered it: 1 of its asks lost their Mac halfway, and no runner took the other 4." abandoned success abandoned abandoned abandoned
  # What has a run asked for again by itself is that no runner took the job, so a lost Mac never says it.
  cases=$((cases + 1))
  if grep -qF "was not acquired by Runner" "$work/out"; then
    echo "FAIL a lost Mac is told in the words that have a run asked for again" >&2; failures=$((failures + 1))
  else echo "ok   a lost Mac is not told in the words that have a run asked for again"; fi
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
  control "tries a red test again" "mac-tests-2 is not ask 2" "s/needs.mac-tests-1.outputs.taken != 'true'/needs.mac-tests-1.outputs.passed != 'true'/"
  control "goes by the word GitHub gives a job no runner took" "mac-tests-3 is not ask 3" "s/needs.mac-tests-2.result != 'skipped'/needs.mac-tests-2.result == 'cancelled'/"
  control "is red for an ask no Mac answered" "mac-tests-5 is not ask 5" "/^  mac-tests-5:/,/^    steps:/s/continue-on-error: true/continue-on-error: false/"
  control "passes an ask with a step after the last" "mac-samples-1 does not say it passed after everything" "s/^  mac-samples-2:/      - run: 'false'\\
  mac-samples-2:/"
  control "tries a job out of time again" "mac-tests-4 is not ask 4" "s/ && needs.mac-tests-3.outputs.taken != 'true'//"
  control "runs other steps the second time" "mac-samples-2 is not ask 2" "/^  mac-samples-2:/,/^  mac-samples-3:/s/steps: \*mac-samples/steps: *mac-tests/"
  control "reads four asks of five" "samples does not need every ask" "s/, mac-samples-5\]/]/"
  control "skips the reader when an ask was starved" "samples can be skipped" "/^  samples:/,/^    runs-on:/s/!cancelled() && //"
  control "leaves the run green for a red test" "samples can fail and leave the run green" "/^  samples:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: true/"
  control "gates a release by the default rule" "gate-templates is skipped with the asks that were not made" "/^  gate-templates:/,/^    strategy:/{
    /^      /d
    s/^    if: .*/    if: startsWith(github.ref, 'refs\/tags\/v')/
  }"
  control "publishes by the default rule" "publish-nuget is skipped with the asks that were not made" "/^  publish-nuget:/,/^    runs-on:/s/!cancelled() && //"
  control "publishes past a gate that failed" "publish-nuget does not say that gate-templates passed" "/^  publish-nuget:/,/^    runs-on:/s/ && needs.gate-templates.result == 'success'//"
  control "calls main whole with a red test" "main-ran-whole does not say that samples passed" "/^  main-ran-whole:/,/^    runs-on:/{
    /needs.samples.result/d
  }"
  control "takes a Mac for a pull request" "mac-tests-1 takes a Mac on a pull request" "/^  mac-tests-1:/,/^    runs-on:/s/github.event_name != 'pull_request' && //"
  control "says it was taken after the checkout" "mac-samples-1 does not say it was taken before" "s/^    steps: &mac-samples\$/    steps: \&mac-samples\\
      - uses: actions\/checkout@v4/"
  control "asks once for one more Mac" "a Mac is asked for once only by pack:" "/^  pack:/,/^    runs-on:/s/runs-on: .*/runs-on: macos-latest/"
  control "skips build-packages when nothing was packed" "build-packages can be skipped" "/^  build-packages:/,/^    runs-on:/s/!cancelled() && //"
  control "passes with no packages made" "build-packages does not fail" "/^  build-packages:/,/^  test:/s/\[ \"\$EQ_PACK\" = success \]/true/"
  control "publishes what nothing checked" "are uploaded before build-packages checked them" "/^  pack:/,/^  build-packages:/s/name: packed/name: nupkgs/"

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
