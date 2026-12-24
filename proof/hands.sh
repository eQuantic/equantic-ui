# A hand of the host kept in a field (#2771): its tests with the change, or, handed "main", with main's generator and compiler.
. "$GITHUB_WORKSPACE/proof/common.sh"
if [ "$1" = main ]; then
  base=$(git merge-base HEAD origin/main)
  for d in src/eQuantic.UI.Generators src/Shared src/eQuantic.UI.Compiler; do
    git diff --name-only --diff-filter=A "$base" HEAD -- $d | xargs -r rm -f; git checkout -q "$base" -- $d
  done; echo "the generator and the compiler of $base"
fi
built Conformance Testing
one now Conformance 'FullyQualifiedName~Hydration'; said now Conformance 20
one now Testing 'FullyQualifiedName~HydrationAssert'; said now Testing 20
[ "$1" = main ] && exit 0
built Web Compiler
one now Web 'FullyQualifiedName~HostHand|FullyQualifiedName~Hydration|FullyQualifiedName~ServerValue|FullyQualifiedName~Generator|FullyQualifiedName~ContractSurface'; said now Web 30
timeout 2400 dotnet test tests/eQuantic.UI.Compiler.Tests --no-build > "$O/Compiler-now.txt" 2>&1; said now Compiler 30
