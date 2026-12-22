. "$GITHUB_WORKSPACE/proof/common.sh"
python3 "$GITHUB_WORKSPACE/proof/2729-defects.py" . || exit 1
built Compiler
one none Compiler 'FullyQualifiedName~Tests' ; cp "$O/Compiler-none.txt" "$O/whole.txt"; said none Compiler 40
F='FullyQualifiedName~ABuildBindsItsFilesOnce|FullyQualifiedName~ASaveCompilesWhatItTouched'
V="main any-text any-spelling kept-trees the-apps-alone added-beside as-handed graph-unnoted mutating-unnoted walked-apart in-sight by-one-type dropped"
n=0; for v in $V; do one $v Compiler "$F" & n=$((n+1)); [ $((n%3)) = 0 ] && wait; done; wait
for v in $V; do said $v Compiler; done
