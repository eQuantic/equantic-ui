# A hand of the host kept in a field (#2771): its tests, then each wrong version of the rule and of eqc's bound.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Conformance Testing Web Compiler
one now Conformance 'FullyQualifiedName~Hydration'; said now Conformance 20
one now Testing 'FullyQualifiedName~HydrationAssert'; said now Testing 20
one now Web 'FullyQualifiedName~HostHand|FullyQualifiedName~Hydration|FullyQualifiedName~ServerValue|FullyQualifiedName~Generator|FullyQualifiedName~ContractSurface'; said now Web 30
timeout 2400 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build > "$O/Compiler-now.txt" 2>&1; said now Compiler 30
python3 "$GITHUB_WORKSPACE/proof/wrong-hands.py" 2>&1 | tee "$O/wrong.txt"
sed -i 's/&& Enter(named, visiting))/\&\& visiting.Add(named))/' src/eQuantic.UI.Compiler/CodeGen/HydrationSpec.cs; git diff --stat
timeout 1500 dotnet build tests/eQuantic.UI.Compiler.Tests -v q -p:RunAnalyzers=false > "$O/build-nobound.txt" 2>&1; echo "build without the bound $?"
one nobound Compiler 'FullyQualifiedName~ARecordThatHoldsItself'; said nobound Compiler; grep -m2 -iE "overflow|aborted|crash" "$O/Compiler-nobound.txt"
exit 0
