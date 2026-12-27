# A branch over main: the SDK's twins and the baselines written again, the runtime's tsc and specs over them, then the suites that read them.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler Conformance
EQ_UPDATE_TRANSPILED=1 timeout 1500 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter "FullyQualifiedName~Transpil|FullyQualifiedName~PrimitivesRuntimeExport" > "$O/twins.txt" 2>&1; tail -2 "$O/twins.txt"
EQ_UPDATE_DIAGNOSTICS_BASELINE=1 EQ_UPDATE_IR_BASELINE=1 EQ_UPDATE_INTRODUCED_FUNCTIONS=1 timeout 900 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo --filter "FullyQualifiedName~Coverage|FullyQualifiedName~IntroducedFunctions" > "$O/baselines.txt" 2>&1; tail -3 "$O/baselines.txt"
git add -A src tests; echo "== written again"; git diff --cached --stat | tail -30; git diff --cached --binary > "$O/regenerated.patch"
timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
timeout 2400 dotnet test tests/eQuantic.UI.Conformance.Tests --nologo -p:RunAnalyzers=false > "$O/Conformance-all.txt" 2>&1; said all Conformance 40
timeout 1200 dotnet test tests/eQuantic.UI.Compiler.Tests --nologo -p:RunAnalyzers=false > "$O/Compiler-all.txt" 2>&1; said all Compiler 40
EQ_RUNTIME_BASE=$(git merge-base HEAD origin/main) timeout 1500 dotnet test tests/eQuantic.UI.Server.Tests --nologo -p:RunAnalyzers=false --filter "FullyQualifiedName~ServedRuntimeBudget" > "$O/Server-budget.txt" 2>&1; said budget Server; grep -iE "bytes|delta" "$O/Server-budget.txt" | head -5
exit 0
