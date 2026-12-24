# A value declared with nothing (#2652) after proof 41: the imports a writer records, the twins as committed, and the runtime's own tsc over them.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler
one now Web 'FullyQualifiedName~ImportsOnTheWalk|FullyQualifiedName~Transpil|FullyQualifiedName~SharedComponent|FullyQualifiedName~Emitted'; said now Web 30
one now Compiler 'FullyQualifiedName~Static|FullyQualifiedName~TypeInitializer|FullyQualifiedName~Coverage|FullyQualifiedName~Referenced|FullyQualifiedName~Pin'; said now Compiler 30
timeout 1500 dotnet build src/eQuantic.UI.Runtime -t:TestRuntime -nologo -v m > "$O/runtime.txt" 2>&1; echo "runtime exit $?"; grep -E "error|Tests |Test Files|FAIL" "$O/runtime.txt" | sort -u | head -40
git status --short | head
exit 0
