. "$GITHUB_WORKSPACE/proof/common.sh"
bash "$GITHUB_WORKSPACE/proof/pins.sh"; git checkout -q -- .
sed -n 1,12p "$GITHUB_WORKSPACE/proof/2682-defects.py"
python3 "$GITHUB_WORKSPACE/proof/2682-defects.py" "$PWD" || exit 1
built Conformance Compiler
C='FullyQualifiedName~CallFormConformanceTests|FullyQualifiedName~SwitchConformanceTests|FullyQualifiedName~ValueCopyConformanceTests|FullyQualifiedName~DeconstructionConformanceTests'
U='FullyQualifiedName~InlinedConstantTests|FullyQualifiedName~CallFormTests|FullyQualifiedName~LocalTypeAnnotationTests|FullyQualifiedName~StatementSourceMapTests'
V="none ref-placeless switch-function ctor-placed"
for v in $V; do one $v Conformance "$C"; one $v Compiler "$U"; said $v Conformance; said $v Compiler; done
