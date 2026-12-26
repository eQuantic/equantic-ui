# What a library's base loads reaches the browser (#2958), over main as it will be with #2981 and #3020: the suites its merge touches.
. "$GITHUB_WORKSPACE/proof/common.sh"
timeout 1800 dotnet build src/eQuantic.UI.Server -v q > "$O/analyzers.txt" 2>&1; echo "the server and all it stands on, with the analyzers: exit $?"; grep -hoE '[A-Za-z]*\.cs\([0-9,]*\): (error|warning) (RS|EQ|CS)[0-9]+.*' "$O/analyzers.txt" | sort -u | cut -c1-260 | head -20
built Web Compiler Server Testing Conformance
one all Compiler 'FullyQualifiedName~Tests'; said all Compiler 30
one all Testing 'FullyQualifiedName~Tests'; said all Testing 30
one all Server 'FullyQualifiedName~Tests'; said all Server 30
one all Web 'FullyQualifiedName~Tests'; said all Web 30
timeout 2400 dotnet test tests/eQuantic.UI.Conformance.Tests --no-build > "$O/Conformance-all.txt" 2>&1; said all Conformance 30
git status --short | head
exit 0
