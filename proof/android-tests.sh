# The evaluation tests and the ones that hold both SDKs to one another, with the fix and with main's native SDK.
. "$GITHUB_WORKSPACE/proof/common.sh"; T=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets
built Native.Engine Compiler Web
F='FullyQualifiedName~NativeSdkEvaluationTests|FullyQualifiedName~VectorCatalogSdkTests|FullyQualifiedName~FontCatalogSdkTests'
G='FullyQualifiedName~ResourceAccessorsTests|FullyQualifiedName~VectorCatalogOnBothSdksTests|FullyQualifiedName~StaleGeneratedFiles|FullyQualifiedName~EveryProgramTheSdksStart|FullyQualifiedName~DeveloperSurface|FullyQualifiedName~RetiredNames'
one fix Native.Engine "$F"; said fix Native.Engine; one fix Web "$G"; said fix Web; one fix Compiler FullyQualifiedName~GeneratedSourceVisibilityTests; said fix Compiler
cp $T "$O/fixed.targets"
for variant in main accessors-only compiler-left; do cp "$O/fixed.targets" $T; python3 -I "$GITHUB_WORKSPACE/proof/variant.py" $T $variant || exit 1; one $variant Native.Engine FullyQualifiedName~NativeSdkEvaluationTests; said $variant Native.Engine; done
