# What a test keeps of what the server loaded (#2726): the whole suites that share the rounds and the rule, and the wrong versions left.
. "$GITHUB_WORKSPACE/proof/common.sh"
git clone -q --depth 1 -b fix/a-test-draws-what-the-server-loaded https://github.com/eQuantic/equantic-ui.wiki.git ../equantic-ui.wiki; git -C ../equantic-ui.wiki log -1 --format='wiki %h'
for p in Primitives Web Testing Generators; do timeout 900 dotnet build "src/eQuantic.UI.$p" -v q > "$O/surface-$p.txt" 2>&1; echo "== surface $p: exit $?"; grep -hoE 'error [A-Z]+[0-9]+: .*' "$O/surface-$p.txt" | sort -u | cut -c1-220 | head -8; done
built Testing Server Web Compiler
for p in Testing Server Compiler Web; do timeout 3000 dotnet test tests/eQuantic.UI.$p.Tests --no-build --blame-hang-timeout 15m --blame-hang-dump-type none > "$O/$p-now.txt" 2>&1; said now $p 30; done
python3 "$GITHUB_WORKSPACE/proof/wrong-tester.py"; git status --short | head -5
exit 0
