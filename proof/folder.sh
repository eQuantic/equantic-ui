# #2762 at its head: the Android check from packages, then the folder's tests with the fix and with each wrong comparison.
. "$GITHUB_WORKSPACE/proof/common.sh"; P=$GITHUB_WORKSPACE/proof; T=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets
bash "$P/android-variants.sh" fix; git checkout -q -- src
built Native.Engine Compiler Design
F='FullyQualifiedName~NativeSdkEvaluationTests|FullyQualifiedName~VectorCatalogSdkTests|FullyQualifiedName~FontCatalogSdkTests'
one fix Native.Engine "$F"; said fix Native.Engine; one fix Compiler FullyQualifiedName~GeneratedSourceVisibilityTests; said fix Compiler
one fix Design FullyQualifiedName~AnAndroidAppsGeneratedSources; said fix Design
for v in equal prefix; do python3 -I "$P/folder.py" "$T" "$v"; one "$v" Native.Engine FullyQualifiedName~NativeSdkEvaluationTests; said "$v" Native.Engine; git checkout -q -- src; done
exit 0
