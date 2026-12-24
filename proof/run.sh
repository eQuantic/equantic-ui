#!/bin/bash
# run.sh native | web | wrong <shard> <shards>: declares the API, builds, runs the suite, and keeps what the update
# switches wrote as a patch.
set +e
OUT="$RUNNER_TEMP/out"; mkdir -p "$OUT"; S="$OUT/summary.txt"
git checkout -q -B fix/a-note-shows-whole-past-its-editors-edge
errors() { grep -oE "[A-Za-z0-9_./-]+\([0-9,]+\): error [A-Z]+[0-9]+: .*" "$1" | sed -E 's/ \[\/.*//' | sort -u | head -60 | cut -c1-300 | tee -a "$S"; }
dt() { local t=$SECONDS; dotnet test "$2" --configuration Release ${3:+--filter "$3"} --blame-hang-timeout 15m --blame-hang-dump-type none --logger "console;verbosity=normal" > "$OUT/$1.log" 2>&1; local c=$?
  echo "$1: exit $c, $((SECONDS - t)) s, $(grep -E "^ *(Total tests|Passed|Failed|Skipped):" "$OUT/$1.log" | tr -s ' ' | tr '\n' ' ')" | tee -a "$S"; errors "$OUT/$1.log"
  grep -E "^  Failed " "$OUT/$1.log" | cut -c1-240 | tee -a "$S"; return $c; }
keep() { cp -r /tmp/photon-golden-failures "$OUT/goldens" 2>/dev/null; git add -A -- . ':!proof'; git diff --cached --binary > "$OUT/records.patch"; git diff --cached --stat | tail -40 | tee -a "$S"; }
if [ "$1" = wrong ]; then python3 proof/wrong.py "$2" "$3"; exit $?; fi
./scripts/public-api.sh update > "$OUT/api.log" 2>&1; echo "public-api: exit $?" | tee -a "$S"; errors "$OUT/api.log"; tail -4 "$OUT/api.log" | cut -c1-250 | tee -a "$S"
NATIVE=tests/eQuantic.UI.Native.Engine.Tests
case "$1" in
  # The pictures first, as they stand and then recorded, so the suite after them compares with what the patch brings.
  native) dt focused $NATIVE "FullyQualifiedName~OffersPastTheEdge|FullyQualifiedName~CodeOffersOutOfSight"
    PICTURES="FullyQualifiedName~TheListAtTheCaret_Renders|FullyQualifiedName~TheProblemsAndTheCard_Render|FullyQualifiedName~ThePanelOverACall_Renders|FullyQualifiedName~AListPastTheEdge_Renders"
    EQ_UPDATE_GOLDENS=1 dt pictures $NATIVE "$PICTURES"
    dt native $NATIVE; c=$? ;;
  pins) EQ_UPDATE_TRANSPILED=1 dt pins tests/eQuantic.UI.Web.Tests "FullyQualifiedName~Transpil"; c=$? ;;
  web) dt web tests/eQuantic.UI.Web.Tests; c=$?
    dotnet build src/eQuantic.UI.Runtime -t:TestRuntime > "$OUT/runtime.log" 2>&1; echo "runtime: exit $?" | tee -a "$S"
    sed -i 's/\x1b\[[0-9;]*m//g' "$OUT/runtime.log"; grep -E "error TS|FAIL |Test Files|     Tests" "$OUT/runtime.log" | sort -u | head -40 | cut -c1-240 | tee -a "$S" ;;
  browser) dotnet build samples/DefaultUIDashboard > "$OUT/sample.log" 2>&1; echo "sample: exit $?" | tee -a "$S"; errors "$OUT/sample.log"
    cd tests/e2e; npm ci > "$OUT/npm.log" 2>&1; npx playwright install --with-deps chromium firefox >> "$OUT/npm.log" 2>&1; echo "browsers: exit $?" | tee -a "$S"
    npx playwright test --retries=0 --reporter=list notes-past-the-edge panels-over-the-page > "$OUT/browser.log" 2>&1; c=$?
    sed -i 's/\x1b\[[0-9;]*[A-Za-z]//g' "$OUT/browser.log"; echo "browser: exit $c" | tee -a "$S"; grep -E "^ +(✘|x) |^ +[0-9]+ (passed|failed|flaky|skipped)" "$OUT/browser.log" | cut -c1-220 | tee -a "$S"
    cp -r test-results "$OUT/results" 2>/dev/null; cd ../.. ;;
esac
keep; exit $c
