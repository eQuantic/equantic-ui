# #3005 over main with #2780, #3002, #2981, #3031 and #2893: the SDK's twins and the baselines written again, and what they weigh.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler Server Conformance
EQ_UPDATE_TRANSPILED=1 timeout 1500 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter "FullyQualifiedName~Transpil|FullyQualifiedName~PrimitivesRuntimeExport" > "$O/twins.txt" 2>&1; tail -2 "$O/twins.txt"
EQ_UPDATE_DIAGNOSTICS_BASELINE=1 EQ_UPDATE_IR_BASELINE=1 EQ_UPDATE_INTRODUCED_FUNCTIONS=1 timeout 900 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo --filter "FullyQualifiedName~Coverage|FullyQualifiedName~IntroducedFunctions" > "$O/baselines.txt" 2>&1; tail -3 "$O/baselines.txt"
git add -A src tests; git diff --cached --stat | tail -30; built Server
EQ_RUNTIME_BASE=0819e90e06a102cd87caad336210c1fb00735f03 EQ_UPDATE_RUNTIME_BUDGET=1 EQ_BUDGET_CHANGE=fix/a-value-declared-with-nothing-starts-at-its-zero EQ_RUNTIME_BOUGHT="$(cat "$GITHUB_WORKSPACE/proof/bought.txt")" timeout 900 dotnet test tests/eQuantic.UI.Server.Tests --no-build --nologo --filter "FullyQualifiedName~ServedRuntimeBudgetTests" > "$O/budget.txt" 2>&1; tail -2 "$O/budget.txt"
git add -A src tests; git diff --cached --stat | tail -30; git diff --cached --binary > "$O/regenerated.patch"
timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
timeout 2400 dotnet test tests/eQuantic.UI.Conformance.Tests --nologo -p:RunAnalyzers=false > "$O/Conformance-all.txt" 2>&1; said all Conformance 30
timeout 1200 dotnet test tests/eQuantic.UI.Compiler.Tests --nologo -p:RunAnalyzers=false > "$O/Compiler-all.txt" 2>&1; said all Compiler 30
exit 0
