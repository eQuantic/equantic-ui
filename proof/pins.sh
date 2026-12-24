# The tree as the change leaves it: the baselines and the twins written again, handed back as a patch, then the compiler's tests that read them and the runtime's own.
. "$GITHUB_WORKSPACE/proof/common.sh"
O=$GITHUB_WORKSPACE/out
built Web Compiler
EQ_UPDATE_DIAGNOSTICS_BASELINE=1 EQ_UPDATE_IR_BASELINE=1 EQ_UPDATE_INTRODUCED_FUNCTIONS=1 timeout 900 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo --filter "FullyQualifiedName~Coverage|FullyQualifiedName~IntroducedFunctions" > "$O/baselines.txt" 2>&1; tail -3 "$O/baselines.txt"
EQ_UPDATE_TRANSPILED=1 timeout 1500 dotnet test tests/eQuantic.UI.Web.Tests --no-build --nologo --filter "FullyQualifiedName~Transpil" > "$O/twins.txt" 2>&1; tail -2 "$O/twins.txt"
git add -A src tests; git diff --cached --stat | tail -30; git diff --cached --binary > "$O/regenerated.patch"
timeout 2400 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build --nologo > "$O/compiler.txt" 2>&1; tail -2 "$O/compiler.txt"; grep -E "^ +Failed " "$O/compiler.txt" | sort -u
timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
