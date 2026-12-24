#!/bin/bash
# run.sh native | web: declares the API, builds, runs the suite, and keeps what the update switches wrote as a patch.
set +e
OUT="$RUNNER_TEMP/out"; mkdir -p "$OUT"; S="$OUT/summary.txt"
git checkout -q -B fix/a-note-shows-whole-past-its-editors-edge
errors() { grep -oE "[A-Za-z0-9_./-]+\([0-9,]+\): error [A-Z]+[0-9]+: .*" "$1" | sed -E 's/ \[\/.*//' | sort -u | head -60 | cut -c1-300 | tee -a "$S"; }
dt() { local t=$SECONDS; dotnet test "$2" --configuration Release ${3:+--filter "$3"} --blame-hang-timeout 15m --blame-hang-dump-type none --logger "console;verbosity=normal" > "$OUT/$1.log" 2>&1; local c=$?
  echo "$1: exit $c, $((SECONDS - t)) s, $(grep -E "^ *(Total tests|Passed|Failed|Skipped):" "$OUT/$1.log" | tr -s ' ' | tr '\n' ' ')" | tee -a "$S"; errors "$OUT/$1.log"
  grep -E "^  Failed " "$OUT/$1.log" | cut -c1-240 | tee -a "$S"; return $c; }
keep() { git add -A -- . ':!proof'; git diff --cached --binary > "$OUT/records.patch"; git diff --cached --stat | tail -40 | tee -a "$S"; }
./scripts/public-api.sh update > "$OUT/api.log" 2>&1; echo "public-api: exit $?" | tee -a "$S"; errors "$OUT/api.log"; tail -15 "$OUT/api.log" | cut -c1-250 | tee -a "$S"
case "$1" in
  native) dt native tests/eQuantic.UI.Native.Engine.Tests; c=$? ;;
  web) EQ_UPDATE_TRANSPILED=1 dt pins tests/eQuantic.UI.Web.Tests "FullyQualifiedName~Transpil"
    dt web tests/eQuantic.UI.Web.Tests; c=$?
    dotnet build src/eQuantic.UI.Runtime -t:TestRuntime > "$OUT/runtime.log" 2>&1; echo "runtime: exit $?" | tee -a "$S"
    sed -i 's/\x1b\[[0-9;]*m//g' "$OUT/runtime.log"; grep -E "error TS|FAIL |Test Files|     Tests" "$OUT/runtime.log" | sort -u | head -40 | cut -c1-240 | tee -a "$S" ;;
esac
keep; exit $c
