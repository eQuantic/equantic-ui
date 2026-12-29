#!/bin/bash
# One branch over main on a Linux runner: the generated files written again (records.patch), the runtime's specs, the suites env.sh names.
# It never fails: the last line of the summary is the gate the caller reads.
set +e; . proof/env.sh; F=FullyQualifiedName; mkdir -p out; o=$PWD/out; echo out/ >> .git/info/exclude; red=0
export EQ_WIKI_DIR=$(cd ../equantic-ui.wiki && pwd)
say() { echo "$@" | tee -a "$o/summary.txt"; }
step() { local n=$1; shift; "$@" > "$o/$n.log" 2>&1; local x=$?; say "$n exit $x"; [ $x = 0 ] || red=1; return $x; }
errors() { grep -aE "error [A-Z]+[0-9]+" "$o/$1.log" | sed "s/ \[.*//; s|$PWD/||g" | sort -u | cut -c1-260 | head -40 | tee -a "$o/summary.txt"; }
finish() { git add -A -- . ':!proof' ':!.github'; git diff --cached --binary -- . ':!proof' ':!.github' > "$o/records.patch"; git diff --cached --name-only | tee "$o/records.txt" | grep -v Budgets/documents | head -60 | tee -a "$o/summary.txt"; say "records: $(wc -l < "$o/records.txt")"; [ $red = 0 ] && say "GATE green" || say "GATE red"; exit 0; }
all() { local p bad=0; for p in $PROJECTS; do step "$1-$(basename $p)" dotnet build $p -v q || { errors "$1-$(basename $p)"; bad=1; }; done; return $bad; }
# With PROBE, what the script's own build printed is kept: it said "0 declared" on this runner over a surface that had moved.
if [ -n "$PROBE" ]; then
  mkdir -p "$o/shim"; real=$(command -v dotnet)
  printf '#!/bin/bash\n"%s" "$@" 2>&1 | tee -a "%s/api-build.log"\nexit ${PIPESTATUS[0]}\n' "$real" "$o" > "$o/shim/dotnet"; chmod +x "$o/shim/dotnet"
  PATH="$o/shim:$PATH" step api ./scripts/public-api.sh update; rm -rf "$o/shim"
  say "the script's build: $(wc -l < "$o/api-build.log") lines"; grep -aoE "(error|warning) [A-Z]+[0-9]+" "$o/api-build.log" | sort | uniq -c | head -12 | tee -a "$o/summary.txt"
else step api ./scripts/public-api.sh update; fi
all build || finish
twins() { EQ_UPDATE_STYLE_COVERAGE=1 EQ_UPDATE_THEME_JSON=1 EQ_UPDATE_TRANSPILED=1 EQ_UPDATE_PARITY_FIXTURE=1 EQ_UPDATE_DESIGN_TS=1 EQ_UPDATE_PART_STYLE_FIXTURE=1 EQ_UPDATE_TWIN_MEMBERS_TS=1 EQ_UPDATE_BORDER_FIXTURE=1 dotnet test tests/eQuantic.UI.Web.Tests --no-build --filter "$F~ThemeBridgeTests|$F~SharedComponentTranspilation|$F~DesignSystemTs|$F~TwinMembersTs|$F~BorderLoweringTests|$F~Fixture"; }
step twins twins
step runtime dotnet build src/eQuantic.UI.Runtime -t:TestRuntime
sed 's/\x1b\[[0-9;]*m//g' "$o/runtime.log" | grep -aE "^ *FAIL |Tests |error TS|timed out" | sort -u | cut -c1-200 | head -24 | tee -a "$o/summary.txt"
all again || finish
budgets() { EQ_RUNTIME_BASE=$BASE EQ_UPDATE_RUNTIME_BUDGET=1 EQ_RUNTIME_BOUGHT="$(cat proof/bought.txt)" EQ_UPDATE_DOCUMENT_BUDGET=1 dotnet test tests/eQuantic.UI.Server.Tests --no-build --filter "$F~DocumentBudget|$F~ServedRuntimeBudget"; }
step budgets budgets
t() { dotnet test tests/eQuantic.UI.$1.Tests --no-build --filter "$2" > "$o/$1.log" 2>&1 || red=1; say "== $1"; grep -aE "^ +Failed eQ|^(Passed|Failed)!|No test matches" "$o/$1.log" | sed 's/ \[[0-9<].*//; s/ - eQuantic.*//' | sort -u | cut -c1-240 | head -40 | tee -a "$o/summary.txt"; grep -q "^Passed!" "$o/$1.log" || red=1; }
[ -n "$GOLDENS" ] && { goldens() { EQ_UPDATE_GOLDENS=1 EQ_UPDATE_VARIANT_MATRIX=1 dotnet test tests/eQuantic.UI.Native.Engine.Tests --no-build --filter "$GOLDENS"; }; step goldens goldens; }
suites; cp -r /tmp/photon-golden-failures "$o/" 2>/dev/null; finish
