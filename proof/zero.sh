# A value declared with nothing, by-ref arguments and held values (#2652, #2653): the twins of the new shapes written, then every suite they touch.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler Conformance Server
EQ_UPDATE_TRANSPILED=1 timeout 1500 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter "FullyQualifiedName~Transpil" > "$O/twins.txt" 2>&1; tail -2 "$O/twins.txt"
EQ_UPDATE_DIAGNOSTICS_BASELINE=1 EQ_UPDATE_IR_BASELINE=1 EQ_UPDATE_INTRODUCED_FUNCTIONS=1 timeout 900 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo --filter "FullyQualifiedName~Coverage|FullyQualifiedName~IntroducedFunctions" > "$O/baselines.txt" 2>&1; tail -3 "$O/baselines.txt"
git add -A src tests; git diff --cached --stat | tail -30; git diff --cached --binary > "$O/regenerated.patch"
timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
timeout 2400 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build > "$O/Compiler-now.txt" 2>&1; said now Compiler 40
timeout 2400 dotnet test tests/eQuantic.UI.Web.Tests --no-build > "$O/Web-now.txt" 2>&1; said now Web 40
one now Server 'FullyQualifiedName~Budget'; said now Server 10; grep -m6 -iE "bytes|delta" "$O/Server-now.txt"
timeout 3300 dotnet test tests/eQuantic.UI.Conformance.Tests --no-build > "$O/Conformance-now.txt" 2>&1; echo "exit $?"; said now Conformance 40
exit 0
