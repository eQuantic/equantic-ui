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
#   `passed`, an output its last step writes    a Mac ran it and it passed. The answer is yes.
#   the result `abandoned`                      no runner took it, and the next one is asked for.
#   the result `skipped`                        it was never made.
#   anything else                               a Mac took it and it did not pass, and nothing asks again. A
#                                               red test is never tried twice, and neither is a job out of
#                                               time, or one whose Mac was lost halfway: a test may have been
#                                               red before, and nothing is left that says so.
#
# An ask may fail without failing the run (`continue-on-error`), so main is not red for a Mac that came at the
# second ask, and the job that reads them is what fails. It is also why a red ask's result reads `success`, and
# why a pass is an output of its own.
#
# `abandoned` is measured (run 51393529349), and not one of the four words GitHub's documentation gives: its API
# calls the same job `cancelled`, as it does one out of time. If GitHub ever says another, no ask is
# made after the first and the check fails, which is what it did before any of this. It never passes for it.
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
  local work=$1 rows n result passed starved=0
  rows=$(jq -r --arg work "$work" '
    to_entries
    | map(select(.key | test("^mac-" + $work + "-[0-9]+$")) | {n: (.key | split("-") | last | tonumber), v: .value})
    | sort_by(.n)[] | "\(.n)\t\(.v.result)\t\(.v.outputs.passed // "-")"' <<< "${EQ_ASKS:?EQ_ASKS holds the needs of the job that reads them}")
  if [ -z "$rows" ]; then
    echo "::error::No ask of mac-$work is among the jobs this one needs, so nothing says a Mac ran it."
    return 1
  fi
  while IFS=$'\t' read -r n result passed; do
    if [ "$passed" = true ]; then
      echo "A Mac ran it and it passed, at ask $n. Asks before it that no runner took: $starved."
      return 0
    fi
    case "$result" in
      abandoned)
        echo "Ask $n: no runner took it."
        starved=$((starved + 1)) ;;
      skipped)
        echo "::error::Ask $n was never made, and no ask before it passed, so nothing says a Mac ran it."
        return 1 ;;
      *)
        echo "::error::Ask $n did not pass, and nothing asks for it again. Its log is in the job of this name that ends in \"ask $n\", and stops halfway if its Mac was lost. Its result reads '$result', which is 'success' for a red test too, since an ask may fail."
        return 1 ;;
    esac
  done <<< "$rows"
  echo "::error::GitHub gave it no Mac: each of its $starved asks was not acquired by Runner of type hosted. No test failed, and none ran."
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
    if: \${{ !cancelled() && needs.$before.result == 'abandoned' }}
    runs-on: macos-latest
    timeout-minutes: $minutes
    continue-on-error: true
    outputs: { passed: "\${{ steps.passed.outputs.passed }}" }
    steps: *mac-$work
YAML
}

# reader <work> <job> <check name>: the job of a required name, as ci.yml must write it. `!cancelled()` and no
# other status function: without one, an ask no runner took would skip it, and a skipped check counts as passed.
# And no `continue-on-error`: an ask may fail without failing the run, so what fails it for a red test is this.
reader() {
  local work=$1 job=$2 check=$3 n asks_of=""
  for ((n = 1; n <= asks; n++)); do asks_of="$asks_of, mac-$work-$n"; done
  echo "  $job:"
  [ "$job" = "$check" ] || echo "    name: $check"
  cat <<YAML
    needs: [changes, test-runtime$asks_of]
    if: \${{ !cancelled() && github.event_name != 'pull_request' && needs.changes.outputs.code != 'false' && needs.test-runtime.result == 'success' }}
    runs-on: ubuntu-latest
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

# behind <file> <job>...: every job whose chain holds one of these, and what is wrong with its condition, a line each.
# A condition is read as what `&&` joins: a result has to be asked for whole, since beside a `||` it decides nothing.
# One pass of awk: a process for each line of a workflow this long takes minutes on a busy machine.
behind() {
  local file=$1
  shift
  awk -v roots="$*" -v q="'" '
    function trim(text) { gsub(/^[ \t]+|[ \t]+$/, "", text); return text }
    /^  [A-Za-z0-9_-]+:/ { id = $1; sub(/:$/, "", id); ids[++count] = id; on = 0; next }
    /^    needs:/ {
      line = $0; sub(/^    needs: */, "", line); gsub(/[],[]/, " ", line); needs[id] = line
      if (trim(line) == "") print id " lists what it needs in a way nothing here reads: write it on the line of its needs"
    }
    /^    if:/ { on = 1; line = $0; sub(/^    if: */, "", line); sub(/^\|$/, "", line); condition[id] = line; next }
    /^    [A-Za-z]/ { on = 0 }
    on && !/^ *#/ { condition[id] = condition[id] " " $0 }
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
        line = condition[id]; gsub(/\$\{\{|\}\}/, "", line)
        split("", said); runs = 0
        size = split(line, part, "&&")
        for (k = 1; k <= size; k++) {
          part[k] = trim(part[k]); said[part[k]] = 1
          if (part[k] == "!cancelled()" || part[k] == "always()") runs = 1
          if (index(part[k], "||") && part[k] !~ /^\(.*\)$/) print id " joins its condition with a || outside parentheses"
        }
        if (!runs) print id " is skipped with the asks that were not made"
        size = split(needs[id], need, " ")
        for (k = 1; k <= size; k++) {
          passed = "needs." need[k] ".result == " q "success" q
          # The gate runs on a tag alone, so anywhere else it is skipped and holds nothing back.
          gated = "(" passed " || !startsWith(github.ref, " q "refs/tags/v" q "))"
          if (!(passed in said) && !(need[k] == "gate-templates" && (gated in said))) print id " does not say that " need[k] " passed"
        }
      }
    }' "$file"
}

# wiring <ci.yml>: what is wrong with how it asks for a Mac, a line each.
wiring() {
  local file=$1 work check reader minutes n body others
  while IFS='|' read -r work reader check minutes; do
    body=$(job "$file" "mac-$work-1")
    for line in "    name: $check, ask 1" "    runs-on: macos-latest" "    timeout-minutes: $minutes" "    continue-on-error: true" \
      "    outputs: { passed: \"\${{ steps.passed.outputs.passed }}\" }" "    steps: &mac-$work"; do
      grep -qxF -- "$line" <<< "$body" || echo "mac-$work-1 does not hold the line:$line"
    done
    [ "$(tail -1 <<< "$body")" = '      - { name: And passed it, id: passed, run: '\''echo "passed=true" >> "$GITHUB_OUTPUT"'\'' }' ] ||
      echo "mac-$work-1 does not say it passed after everything else"
    grep -qxF -- "    if: \${{ !cancelled() && github.event_name != 'pull_request' && !startsWith(github.ref, 'refs/tags/v') && needs.changes.outputs.code != 'false' && needs.test-runtime.result == 'success' }}" <<< "$body" ||
      echo "mac-$work-1 takes a Mac on a pull request, on a tag or in a cancelled run"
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
  # The packages are made by a job of their own, on Windows, that no rule requires, and read as the asks are.
  body=$(job "$file" build-packages)
  grep -qF -- "    if: \${{ !cancelled() && " <<< "$body" || echo "build-packages can be skipped by packages that were not made"
  grep -qxF -- "            success) ;;" <<< "$body" && [ "$(grep -c -- '^            .*echo "::error::.*; exit 1 ;;$' <<< "$body")" = 2 ] ||
    echo "build-packages does not fail when the packages were not made"
  grep -qF -- 'abandoned) echo "::error::' <<< "$(grep -F -- "was not acquired by Runner" <<< "$body")" ||
    echo "build-packages does not say that no runner took the packages, so nothing asks for them again"
  if [ "$(grep -cxF -- "          name: nupkgs" <<< "$body")" != 1 ] || grep -qxF -- "          name: nupkgs" <<< "$(job "$file" pack)"; then
    echo "packages a release would publish are uploaded before build-packages checked them"
  fi
  # GitHub's default rule reads the whole chain of a job, so an ask that was not made, and on a tag none is,
  # skips every job behind it that names no result: a release was gated and published by no one, in a green run.
  behind "$file" test-macos samples
  # What names its needs reads no further than them, so the gate names the one job the default rule read for it.
  grep -qxF -- "    needs: [changes, build-packages, test, test-macos, samples]" <<< "$(job "$file" gate-templates)" ||
    echo "gate-templates does not wait for everything a release goes out on"
  # Any other job on a Mac would fail a merge group the first time no runner took it. The template gate is
  # the one other, on a tag, whose run is run again when a job was starved.
  others=$(awk '/^  [A-Za-z0-9_-]+:/ { id = $1 } /^    runs-on:.*macos/ && id !~ /^mac-(tests|samples)-[1-5]:$/ { print id }' "$file")
  [ -z "$others" ] || echo "a Mac is asked for once only by $others"
  # Where this runs on a pull request has to stop its merge, and the ruleset requires that job.
  grep -qF -- "run: ./scripts/mac-asks.sh --self-test" <<< "$(job "$file" wiki-checkout)" ||
    echo "the self-test of the asks is not in a job the ruleset requires"
}

self_test() {
  local work cases=0 failures=0 root file found
  root=$(cd "$(dirname "$self")/.." && pwd)
  file="$root/.github/workflows/ci.yml"
  work=$(mktemp -d)
  trap 'rm -rf "$work"' RETURN

  # check <case> <expected exit> <a line it says> <the asks of `samples`, in order: their result, then +passed
  # when the last step was reached>
  check() {
    local name=$1 want=$2 says=$3 got=0 json='{"changes":{"result":"success","outputs":{"code":"true"}},"test-runtime":{"result":"success","outputs":{}}' n=0 ask outputs
    shift 3
    for ask in "$@"; do
      n=$((n + 1)); outputs="{}"
      case "$ask" in *+passed) outputs='{"passed":"true"}' ;; esac
      json="$json,\"mac-samples-$n\":{\"result\":\"${ask%%+*}\",\"outputs\":$outputs}"
    done
    cases=$((cases + 1))
    EQ_ASKS="$json}" bash "$self" samples > "$work/out" 2>&1 || got=$?
    if [ "$got" = "$want" ] && grep -qF -- "$says" "$work/out"; then echo "ok   $name"; else
      echo "FAIL $name: exit $got (want $want), wants: $says" >&2; sed 's/^/  | /' "$work/out" >&2; failures=$((failures + 1)); fi
  }
  check "the first ask passed" 0 "at ask 1. Asks before it that no runner took: 0" success+passed skipped skipped skipped skipped
  check "no runner took the first, and the second passed" 0 "at ask 2. Asks before it that no runner took: 1" abandoned success+passed skipped skipped skipped
  check "only the last ask got a runner" 0 "at ask 5. Asks before it that no runner took: 4" abandoned abandoned abandoned abandoned success+passed
  check "a red test at the first ask, or a Mac lost halfway, which GitHub calls a success since an ask may fail" 1 "::error::Ask 1 did not pass" success skipped skipped skipped skipped
  check "a red test at a later ask" 1 "::error::Ask 3 did not pass" abandoned abandoned success skipped skipped
  check "a Mac that ran out of time" 1 "::error::Ask 1 did not pass" cancelled skipped skipped skipped skipped
  check "a red ask with a later one that passed" 1 "::error::Ask 1 did not pass" success success+passed skipped skipped skipped
  check "GitHub has another word for a job no runner took" 1 "Its result reads 'unclaimed'" unclaimed skipped skipped skipped skipped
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
  control "tries a red test, or one whose Mac was lost, again" "mac-tests-2 is not ask 2" "s/needs.mac-tests-1.result == 'abandoned'/needs.mac-tests-1.outputs.passed != 'true'/"
  control "tries a job out of time again" "mac-tests-4 is not ask 4" "s/needs.mac-tests-3.result == 'abandoned'/(needs.mac-tests-3.result == 'abandoned' || needs.mac-tests-3.result == 'cancelled')/"
  control "is red for an ask no runner took" "mac-tests-5 is not ask 5" "/^  mac-tests-5:/,/^    steps:/s/continue-on-error: true/continue-on-error: false/"
  control "passes an ask with a step after the last" "mac-samples-1 does not say it passed after everything" "s/^  mac-samples-2:/      - run: 'false'\\
  mac-samples-2:/"
  control "runs other steps the second time" "mac-samples-2 is not ask 2" "/^  mac-samples-2:/,/^  mac-samples-3:/s/steps: \*mac-samples/steps: *mac-tests/"
  control "takes a Mac for a pull request" "mac-tests-1 takes a Mac on a pull request" "/^  mac-tests-1:/,/^    runs-on:/s/github.event_name != 'pull_request' && //"
  control "asks once for one more Mac" "a Mac is asked for once only by pack:" "/^  pack:/,/^    runs-on:/s/runs-on: .*/runs-on: macos-latest/"
  control "reads four asks of five" "samples is not the job that reads" "s/, mac-samples-5\]/]/"
  control "skips the reader when an ask was starved" "samples is not the job that reads" "/^  samples:/,/^    runs-on:/s/!cancelled() && //"
  control "leaves the run green for a red test" "samples is not the job that reads" "/^  samples:/,/^    runs-on:/s/^    runs-on: .*/&\\
    continue-on-error: true/"
  control "reads the asks on a tag alone, and passes having read nothing" "test-macos is not the job that reads" "/^  test-macos:/,/mac-asks.sh tests/s/if: \${{ !startsWith/if: \${{ startsWith/"
  control "gates a release by the default rule" "gate-templates is skipped with the asks that were not made" "/^  gate-templates:/,/^    strategy:/{
    /^      /d
    s/^    if: .*/    if: startsWith(github.ref, 'refs\/tags\/v')/
  }"
  control "gates a release past a change nothing classified" "gate-templates does not wait for everything" "/^  gate-templates:/,/^    if:/s/needs: \[changes, /needs: [/"
  control "publishes by the default rule" "publish-nuget is skipped with the asks that were not made" "/^  publish-nuget:/,/^    runs-on:/s/!cancelled() && //"
  control "publishes past a gate that failed" "publish-nuget does not say that gate-templates passed" "/^  publish-nuget:/,/^    runs-on:/s/ && needs.gate-templates.result == 'success'//"
  control "publishes past a gate a tag skipped" "publish-github does not say that gate-templates passed" "/^  publish-github:/,/^    runs-on:/s/|| !startsWith(github.ref, 'refs\/tags\/v'))/|| needs.gate-templates.result == 'skipped')/"
  control "publishes for one more reason" "publish-nuget joins its condition with a ||" "/^  publish-nuget:/,/^    runs-on:/s/ }}/ || github.actor == 'someone' }}/"
  control "needs the gate on a line of its own" "publish-nuget lists what it needs in a way nothing here reads" "/^  publish-nuget:/,/^    runs-on:/s/^    needs: gate-templates/    needs:\\
      - gate-templates/"
  control "calls main whole with a red test" "main-ran-whole does not say that samples passed" "/^  main-ran-whole:/,/^    runs-on:/{
    /needs.samples.result/d
  }"
  control "skips build-packages when nothing was packed" "build-packages can be skipped" "/^  build-packages:/,/^    runs-on:/s/!cancelled() && //"
  control "passes with no packages made" "build-packages does not fail" "/^  build-packages:/,/^  test:/s/; exit 1 ;;/ ;;/"
  control "leaves packages no runner made for a person to ask for" "build-packages does not say that no runner took" "/^  build-packages:/,/^  test:/s/ was not acquired by Runner of type hosted/ was never built/"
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
