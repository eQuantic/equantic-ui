# What a library's base loads (#2958): the sample's own check, then the whole suites that share the rule.
. "$GITHUB_WORKSPACE/proof/common.sh"
git clone -q --depth 1 -b fix/what-a-librarys-base-loads-reaches-the-browser https://github.com/eQuantic/equantic-ui.wiki.git ../equantic-ui.wiki; git -C ../equantic-ui.wiki log -1 --format='wiki %h'
for p in Generators Web Compiler Server Testing; do timeout 900 dotnet build "src/eQuantic.UI.$p" -v q > "$O/surface-$p.txt" 2>&1; echo "== surface $p: exit $?"; grep -hoE '[A-Za-z]*\.cs\([0-9,]*\): (error|warning) [A-Z]+[0-9]+: .*' "$O/surface-$p.txt" | sort -u | cut -c1-260 | head -8; done
timeout 900 dotnet build samples/SharedLibrary/SharedLibrary.Web -v q > "$O/sample.txt" 2>&1; echo "== sample: exit $?"; grep -hoE '(error|warning) [A-Z]+[0-9]+: .*' "$O/sample.txt" | sort -u | cut -c1-260 | head -12
./scripts/check-shared-library-sample.sh; cp samples/SharedLibrary/SharedLibrary.Web/wwwroot/_equantic/hydration.json "$O/" ; cat "$O/hydration.json"
built Testing Server Web Compiler Conformance
for p in Testing Server Compiler Conformance Web; do timeout 3000 dotnet test tests/eQuantic.UI.$p.Tests --no-build --blame-hang-timeout 15m --blame-hang-dump-type none > "$O/$p-now.txt" 2>&1; said now $p 40; done
git status --short | head -12
exit 0
