. "$GITHUB_WORKSPACE/proof/common.sh"; T=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets
dotnet msbuild "$GITHUB_WORKSPACE/proof/norm/t.proj" -nologo -v:m -t:Each
built Native.Engine Compiler Web Design
F='FullyQualifiedName~NativeSdkEvaluationTests|FullyQualifiedName~VectorCatalogSdkTests|FullyQualifiedName~FontCatalogSdkTests|FullyQualifiedName~AppIconVectorsSdkTests'
G='FullyQualifiedName~ResourceAccessorsTests|FullyQualifiedName~VectorCatalogOnBothSdksTests|FullyQualifiedName~StaleGeneratedFiles|FullyQualifiedName~EveryProgramTheSdksStart|FullyQualifiedName~DeveloperSurface|FullyQualifiedName~RetiredNames'
one fix Native.Engine "$F"; said fix Native.Engine; one fix Web "$G"; said fix Web; one fix Compiler FullyQualifiedName~GeneratedSourceVisibilityTests; said fix Compiler
H='FullyQualifiedName~AnAndroidAppsGeneratedSources|FullyQualifiedName~EveryPathASessionTakes|FullyQualifiedName~DesignSurfaceTests|FullyQualifiedName~AServersEngine'
one fix Design "$H"; said fix Design
for v in no-filewrites no-version text-compare; do python3 -I "$GITHUB_WORKSPACE/proof/variant.py" "$T" $v; one $v Native.Engine "$F"; said $v Native.Engine; git checkout -q -- src; done
for v in one-folder only-own unasked; do python3 -I "$GITHUB_WORKSPACE/proof/variant.py" "$T" $v; built Design; one $v Design "$H"; said $v Design; git checkout -q -- src; done
exit 0
