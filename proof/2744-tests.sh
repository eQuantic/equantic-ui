. "$GITHUB_WORKSPACE/proof/common.sh"
F=0
for p in "$@"; do
  built $p
  filter="FullyQualifiedName~eQuantic"; [ $p = Compiler ] && filter="FullyQualifiedName~Coverage"
  timeout 3000 dotnet test "tests/eQuantic.UI.$p.Tests" --no-build --filter "$filter" > "$O/$p-whole.txt" 2>&1; code=$?
  echo "$p: exit $code"; said whole $p 40; [ $code = 0 ] || { F=1; grep -A12 -E '^  Failed ' "$O/$p-whole.txt" | cut -c1-600 | head -150; }
done
exit $F
