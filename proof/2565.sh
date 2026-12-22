. "$GITHUB_WORKSPACE/proof/common.sh"
dotnet build src/eQuantic.UI.Runtime -t:TestRuntime > "$O/runtime.txt" 2>&1; echo "runtime suite: exit $?"
sed 's/\x1b\[[0-9;]*m//g' "$O/runtime.txt" | grep -E '×|FAIL|Tests |Test Files|error TS' | sort -u | head -30
built Server Web
export EQ_BUDGET_CHANGE=fix-a-keyed-child-keeps-what-its-key-keeps
B='FullyQualifiedName~.ServedRuntimeBudgetTests.'
one none Server "$B"; said none Server
EQ_UPDATE_RUNTIME_BUDGET=1 EQ_RUNTIME_BOUGHT="A keyed child keeps its element across a reorder where a grid, a stack or a custom layout wraps it, each of the siblings that repeat a key is matched to one, a key that comes back as another element is replaced once, and a grid's cells keep their ids when a row or a cell draws again by itself or a cell holds a grid" dotnet test tests/eQuantic.UI.Server.Tests --no-build --filter "$B" 2>&1 | grep -E '(Passed|Failed)!'
cat tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/fix-a-keyed-child-keeps-what-its-key-keeps.json
git diff --stat; git diff > "$O/records.patch"
P='FullyQualifiedName~ComponentParityFixtureTests|FullyQualifiedName~SharedComponentTranspilationTests|FullyQualifiedName~PrimitivesRuntimeExportTests'
one none Web "$P"; said none Web 30
