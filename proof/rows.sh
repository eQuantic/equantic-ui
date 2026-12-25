# A child with a key keeps what its key keeps (#2565 and seven more), after main brought the numbered navigation: its C#, compiled and run whole.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Native.Engine Conformance
for p in Web Native.Engine; do timeout 2400 dotnet test tests/eQuantic.UI.$p.Tests --no-build --blame-hang-timeout 15m --blame-hang-dump-type none > "$O/$p-now.txt" 2>&1; said now $p 30; done
timeout 1500 dotnet test tests/eQuantic.UI.Conformance.Tests --no-build --filter "FullyQualifiedName~Grid|FullyQualifiedName~Key|FullyQualifiedName~Row" > "$O/Conformance-now.txt" 2>&1; said now Conformance 20
git status --short | head -5
exit 0
