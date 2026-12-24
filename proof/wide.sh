# The whole conformance suite at the branch's head: every member executed by .NET and by the emitted twin.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Conformance
timeout 3300 dotnet test tests/eQuantic.UI.Conformance.Tests --no-build > "$O/Conformance-now.txt" 2>&1; echo "exit $?"; said now Conformance 40
