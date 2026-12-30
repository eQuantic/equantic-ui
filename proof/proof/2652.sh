. "$GITHUB_WORKSPACE/proof/common.sh"
bash "$GITHUB_WORKSPACE/proof/pins.sh"; git checkout -q -- .
python3 "$GITHUB_WORKSPACE/proof/2652-defects.py" "$PWD" | tee "$O/defects.txt"; [ -s "$O/defects.txt" ] && exit 1
built Conformance Compiler
C='FullyQualifiedName~DefaultValueConformanceTests|FullyQualifiedName~NullableConformanceTests|FullyQualifiedName~DeconstructionConformanceTests|FullyQualifiedName~ValueCopyConformanceTests|FullyQualifiedName~ProbeConformanceTests'
U='FullyQualifiedName~LocalTypeAnnotationTests'
V="none main zero-for-all structs-alone out-in-place out-undefined value-captured copied-before copied-once tuple-untyped pure-only pure-nowhere ref-in-place before-the-call super-field generic-undefined answer-rebinds ctor-handed-back destructured gives-its-own in-place-only kept-own receiver-handed-back targets-flow this-destructured wrapped-missed"
n=0; for v in $V; do one $v Conformance "$C" & n=$((n+1)); [ $((n%3)) = 0 ] && wait; done; wait
n=0; for v in $V; do one $v Compiler "$U" & n=$((n+1)); [ $((n%3)) = 0 ] && wait; done; wait
for v in $V; do said $v Conformance 8; said $v Compiler 4; done
