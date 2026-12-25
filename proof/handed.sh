# What a page hands stays the page's, and what was loaded is each instance's own (#2942, #2943), on the dashboard's /server-data, with the fix and without it.
. "$GITHUB_WORKSPACE/proof/common.sh"; . "$GITHUB_WORKSPACE/proof/browser.sh"
D=samples/DefaultUIDashboard
page() { timeout 1500 dotnet build $D -v q -p:RunAnalyzers=false > "$O/build-$1.txt" 2>&1 || { echo "BUILD FAILED: $1"; grep -hoE '(error|EQ[0-9]+).*' "$O/build-$1.txt" | sort -u | head -12; return; }
  (cd tests/e2e && timeout 900 npx playwright test server-data.spec.ts --project chromium --retries 0 > "$O/e2e-$1.txt" 2>&1); echo "== $1: exit $?"; grep -E '^ +(✓|✘|[0-9]+ (passed|failed))|Expected|Received|^ +[-+] ' "$O/e2e-$1.txt" | cut -c1-170 | sort -u | head -40; }
page fixed
sed -i 's/ ?? loadedWith(component, handed, isSameOrItself)//' src/eQuantic.UI.Runtime/src/shared/lowering/server-data.ts; git diff --stat | tail -1
page told-by-text-alone
git checkout -q -- src/eQuantic.UI.Runtime/src
git fetch -q origin main; git checkout -q "$(git merge-base HEAD origin/main)" -- src/eQuantic.UI.Runtime/src; git status --short | head
page as-it-was
exit 0
