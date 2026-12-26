# What C# answers crosses whole (#2959, #2962, #2963, #2969): the SDK's own twins written again, then the suites the change touches.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler Conformance Server
EQ_UPDATE_TRANSPILED=1 timeout 1500 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter "FullyQualifiedName~Transpil" > "$O/twins.txt" 2>&1; tail -2 "$O/twins.txt"
EQ_UPDATE_DIAGNOSTICS_BASELINE=1 EQ_UPDATE_IR_BASELINE=1 EQ_UPDATE_INTRODUCED_FUNCTIONS=1 timeout 900 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo --filter "FullyQualifiedName~Coverage|FullyQualifiedName~IntroducedFunctions" > "$O/baselines.txt" 2>&1; tail -3 "$O/baselines.txt"
git add -A src tests; git diff --cached --stat | tail -30; git diff --cached --binary > "$O/regenerated.patch"
if git diff --cached --name-only | grep -q '^src/'; then
  built Server
  EQ_UPDATE_RUNTIME_BUDGET=1 EQ_BUDGET_CHANGE=fix/what-c-sharp-answers-crosses-whole EQ_RUNTIME_BOUGHT="what a struct writes by its accessors and by its variable's name, as C# has it, in the library's own twins (#2962, #2963)" timeout 900 dotnet test tests/eQuantic.UI.Server.Tests --no-build --filter "FullyQualifiedName~ServedRuntimeBudgetTests" > "$O/budget.txt" 2>&1; tail -2 "$O/budget.txt"
  git add -A src tests; git diff --cached --binary > "$O/regenerated.patch"
  timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
fi
one all Compiler 'FullyQualifiedName~eQuantic'; said all Compiler 25
one all Conformance 'FullyQualifiedName~eQuantic'; said all Conformance 25
exit 0
