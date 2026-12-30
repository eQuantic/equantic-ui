#!/bin/bash
# run.sh web | compiler | conformance | server | runtime | pins | before | samples: a whole suite over the change, what its pins become, or the change's own tests over the base's src/.
set +e
[ -d ../equantic-ui.wiki ] || git clone -q https://github.com/eQuantic/equantic-ui.wiki.git ../equantic-ui.wiki
OUT="$RUNNER_TEMP/out"; mkdir -p "$OUT"; S="$OUT/summary.txt"
dt() { # <label> <project> [filter]
  dotnet test "$2" ${3:+--filter "$3"} --logger "console;verbosity=normal" > "$OUT/$1.log" 2>&1; local c=$?
  echo "$1: exit $c, $(grep -E "^ *(Total tests|Passed|Failed|Skipped):" "$OUT/$1.log" | tr -s ' ' | tr '\n' ' ')$(grep -m3 -oE "error [A-Z]+[0-9]+.*" "$OUT/$1.log" | cut -c1-200)" | tee -a "$S"
  grep -E "^  Failed " "$OUT/$1.log" | cut -c1-240 | tee -a "$S"
  grep -A14 -E "^  Failed " "$OUT/$1.log" | grep -vE "^  Failed " | head -60; return $c; }
case "$1" in
  pins) EQ_UPDATE_TRANSPILED=1 dotnet test tests/eQuantic.UI.Web.Tests --filter "FullyQualifiedName~SharedComponentTranspilationTests" > "$OUT/pins-web.log" 2>&1; echo "pins-web: exit $?" | tee -a "$S"
    EQ_UPDATE_STYLE_COVERAGE=1 dotnet test tests/eQuantic.UI.Web.Tests --no-build --filter "FullyQualifiedName~StyleCoverageFixture" > "$OUT/pins-style.log" 2>&1
    EQ_UPDATE_PAYLOAD_FIXTURE=1 dotnet test tests/eQuantic.UI.Server.Tests --filter "FullyQualifiedName~ServerPayloadFixture" > "$OUT/pins-payload.log" 2>&1
    EQ_UPDATE_RECORD_TEXT_TS=1 EQ_UPDATE_TWIN_MEMBERS_TS=1 dotnet test tests/eQuantic.UI.Web.Tests --no-build --filter "FullyQualifiedName~RecordTextTs|FullyQualifiedName~TwinMembers" > "$OUT/pins-generated.log" 2>&1
    git add -AN tests src; git diff --binary -- tests src > "$OUT/pins.diff"; git diff --stat -- tests src | tail -60 | tee -a "$S"
    dotnet build src/eQuantic.UI.Runtime -t:TestRuntime > "$OUT/runtime.log" 2>&1; c=$?; echo "runtime over the new pins: exit $c" | tee -a "$S"; sed 's/\x1b\[[0-9;]*m//g' "$OUT/runtime.log" | grep -E "error TS|FAIL|Tests " | sort -u | head -30 | tee -a "$S"; exit 0 ;;
  web) dt suite-web tests/eQuantic.UI.Web.Tests; c=$?
    EQ_UPDATE_REPEATED_CODE_BASELINE=1 dotnet test tests/eQuantic.UI.Web.Tests --no-build --filter "FullyQualifiedName~NoRepeatedCode" > "$OUT/repeated.log" 2>&1; git diff -- tests src > "$OUT/pins.diff"; wc -l < "$OUT/pins.diff" | tee -a "$S"; exit $c ;;
  compiler) dt suite-compiler tests/eQuantic.UI.Compiler.Tests; c=$?
    EQ_UPDATE_TRANSPILED=1 EQ_UPDATE_UNANCHORED_BASELINE=1 EQ_UPDATE_CONVERSION_GAPS=1 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --filter "FullyQualifiedName~Transpiled|FullyQualifiedName~Coverage" > "$OUT/pins.log" 2>&1
    git add -AN tests src; git diff -- tests src > "$OUT/pins.diff"; echo "pins moved: $(wc -l < "$OUT/pins.diff") lines"; git diff --stat -- tests src | tee -a "$S"; exit $c ;;
  conformance) dt suite-conformance tests/eQuantic.UI.Conformance.Tests; exit $? ;;
  server) export EQ_BUDGET_CHANGE=$CHANGE EQ_RUNTIME_BASE=${BASE:-$(git merge-base HEAD origin/main)}
    EQ_UPDATE_RUNTIME_BUDGET=1 EQ_RUNTIME_BOUGHT="measured" dotnet test tests/eQuantic.UI.Server.Tests --filter "FullyQualifiedName~ServedRuntimeBudget" > "$OUT/budget.log" 2>&1
    J=tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/$CHANGE.json; [ -f $J ] && cp $J "$OUT/" && grep deltaBytes $J | tee -a "$S" || echo "the served runtime does not move" | tee -a "$S"
    dt suite-server tests/eQuantic.UI.Server.Tests; exit $? ;;
  before) export RunAnalyzers=false; git rm -rq src; git checkout -q "$BASE" -- src
    [ -z "$FC" ] || dt before-compiler tests/eQuantic.UI.Compiler.Tests "$FC"
    [ -z "$FK" ] || dt before-conformance tests/eQuantic.UI.Conformance.Tests "$FK"
    [ -z "$FW" ] || dt before-web tests/eQuantic.UI.Web.Tests "$FW"
    exit 0 ;;
  testing) dt suite-testing tests/eQuantic.UI.Testing.Tests; exit $? ;;
  samples) c=0; for p in DefaultUIDashboard SharedLibrary.Web; do dotnet build $(find samples -name "$p.csproj") > "$OUT/sample-$p.log" 2>&1; r=$?; echo "sample $p: exit $r $(grep -m3 -oE "error [A-Z]+[0-9]+.*" "$OUT/sample-$p.log" | cut -c1-200)" | tee -a "$S"; [ $r = 0 ] || c=1; done; exit $c ;;
  runtime) dotnet build src/eQuantic.UI.Runtime -t:TestRuntime > "$OUT/runtime.log" 2>&1; c=$?; echo "runtime: exit $c, $(sed 's/\x1b\[[0-9;]*m//g' "$OUT/runtime.log" | grep -E "Test Files|     Tests" | tr -s ' ' | tr '\n' ' ')" | tee -a "$S"; exit $c ;;
esac
