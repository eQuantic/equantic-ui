# The rule of values with nothing and of references: as it is, with each wrong version, and with main's compiler. rule.sh [main]
. "$GITHUB_WORKSPACE/proof/common.sh"
C='FullyQualifiedName~ReferenceParameterConformance|FullyQualifiedName~ValueCopyConformance|FullyQualifiedName~DeconstructionConformance|FullyQualifiedName~DefaultValueConformance|FullyQualifiedName~NullableConformance|FullyQualifiedName~StructZeroConformance'
T='FullyQualifiedName~OutParameterTests|FullyQualifiedName~ATwinPassesTheStrictTsc|FullyQualifiedName~LocalTypeAnnotation|FullyQualifiedName~CSharpVersionCoverage'
if [ "$1" = main ]; then
  base=$(git merge-base HEAD origin/main); git checkout -q "$base" -- src/eQuantic.UI.Compiler; git clean -qfd src/eQuantic.UI.Compiler
  git diff --name-only --diff-filter=A "$base" HEAD -- src/eQuantic.UI.Compiler | xargs -r rm -f; echo "the compiler of $base"
  V=none
else
  python3 "$GITHUB_WORKSPACE/proof/defects-r3.py" . || exit 1
  V="none $(grep -rhoE 'EQ_DEFECT"\) is (not )?"[a-z-]+"' src/eQuantic.UI.Compiler | sed 's/.*"\([a-z-]*\)"$/\1/' | sort -u | tr '\n' ' ')"
fi
built Conformance Compiler
n=0; for v in $V; do { one $v Conformance "$C"; one $v Compiler "$T"; } & n=$((n+1)); [ $((n%3)) = 0 ] && wait; done; wait
for v in $V; do said $v Conformance $([ "$1" = main ] && echo 200 || echo 5); said $v Compiler 5; done
