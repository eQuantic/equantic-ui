# The tests of the library's strings, right and with each wrong version of the change.
. "$GITHUB_WORKSPACE/proof/common.sh"
python3 "$GITHUB_WORKSPACE/proof/defects.py" . || exit 1
built Compiler
F='FullyQualifiedName~TheLibrarysStringsReachEveryApp|FullyQualifiedName~AppBuildArguments|FullyQualifiedName~ABuildBindsItsFilesOnce'
V="none not-handed quiet-empty apps-text-alone neutral-alone apps-cultures-alone unfolded unnamed dot-is-a-culture every-file library-scanned"
n=0; for v in $V; do one $v Compiler "$F" & n=$((n+1)); [ $((n%3)) = 0 ] && wait; done; wait
for v in $V; do said $v Compiler; done
