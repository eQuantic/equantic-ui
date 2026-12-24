# The served runtime's delta of a change, recorded by the suite's own test against the commit the change is measured from.
. "$GITHUB_WORKSPACE/proof/common.sh"
O=$GITHUB_WORKSPACE/out
built Server
EQ_UPDATE_RUNTIME_BUDGET=1 EQ_BUDGET_CHANGE="$1" EQ_RUNTIME_BOUGHT="$2" timeout 1500 dotnet test tests/eQuantic.UI.Server.Tests --no-build --nologo --filter "FullyQualifiedName~ServedRuntimeBudget" > "$O/budget.txt" 2>&1; tail -20 "$O/budget.txt"
git add -A tests; git diff --cached; git diff --cached --binary > "$O/budget.patch"
timeout 1500 dotnet test tests/eQuantic.UI.Server.Tests --no-build --nologo --filter "FullyQualifiedName~ServedRuntimeBudget" 2>&1 | tail -3
