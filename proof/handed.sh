# What a page hands stays the page's, and what was loaded is each instance's own (#2942, #2943), over main with #3020 and #2981: the budgets, the runtime's suite and the dashboard's /server-data.
. "$GITHUB_WORKSPACE/proof/common.sh"; . "$GITHUB_WORKSPACE/proof/browser.sh"
built Server Testing
EQ_UPDATE_RUNTIME_BUDGET=1 EQ_BUDGET_CHANGE=fix/a-loaded-component-keeps-the-object-it-was-handed EQ_RUNTIME_BOUGHT="a component that loads keeps the very object its page handed it, and takes a list of its own of what the server loaded (#2942, #2943)" timeout 900 dotnet test tests/eQuantic.UI.Server.Tests --no-build --filter "FullyQualifiedName~ServedRuntimeBudgetTests" > "$O/budget.txt" 2>&1; tail -2 "$O/budget.txt"
EQ_UPDATE_DOCUMENT_BUDGET=1 timeout 900 dotnet test tests/eQuantic.UI.Server.Tests --no-build --filter "FullyQualifiedName~DocumentBudgetTests" > "$O/documents.txt" 2>&1; tail -2 "$O/documents.txt"
git add -A tests; git diff --cached --stat; git diff --cached --binary > "$O/regenerated.patch"; cat "$O/regenerated.patch"
one hydration Server 'FullyQualifiedName~Hydrat|FullyQualifiedName~ServerData|FullyQualifiedName~Prefetch'; said hydration Server
one all Testing 'FullyQualifiedName~Tests'; said all Testing
timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
D=samples/DefaultUIDashboard
page() { timeout 1500 dotnet build $D -v q -p:RunAnalyzers=false > "$O/build-$1.txt" 2>&1 || { echo "BUILD FAILED: $1"; grep -hoE '(error|EQ[0-9]+).*' "$O/build-$1.txt" | sort -u | head -12; return; }
  (cd tests/e2e && timeout 900 npx playwright test server-data.spec.ts --project chromium --retries 0 > "$O/e2e-$1.txt" 2>&1); echo "== $1: exit $?"; grep -E '^ +(✓|✘|[0-9]+ (passed|failed))|Expected|Received|^ +[-+] ' "$O/e2e-$1.txt" | cut -c1-170 | sort -u | head -40; }
page fixed
exit 0
