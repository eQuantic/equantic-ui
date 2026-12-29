. "$GITHUB_WORKSPACE/proof/common.sh"
built Web
F='FullyQualifiedName~SharedComponentTranspilationTests|FullyQualifiedName~PrimitivesRuntimeExportTests'
one none Web "$F"; said none Web 30
EQ_UPDATE_TRANSPILED=1 dotnet test tests/eQuantic.UI.Web.Tests --no-build --filter "$F" > "$O/pins-update.txt" 2>&1; grep -hE '(Passed|Failed)!' "$O/pins-update.txt"
git add -A -N .; git diff --stat; git diff > "$O/pins.patch"
