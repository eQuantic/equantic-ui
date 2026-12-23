# #2744 at its head: Android from packages, then the generator's tests with each wrong version, the preview's and the template's.
. "$GITHUB_WORKSPACE/proof/common.sh"; P=$GITHUB_WORKSPACE/proof
bash "$P/android-variants.sh" fix among-the-bindings no-surface; git checkout -q -- src
built Web Design Native.Engine
timeout 900 dotnet build samples/PhotonDesktop -v q -p:RunAnalyzers=false > "$O/studio.txt" 2>&1; echo "== the Studio builds: exit $?"; grep -hoE 'error .*' "$O/studio.txt" | sort -u | head -5
F='FullyQualifiedName~AppFactorySurfaceGeneratorTests|FullyQualifiedName~DeclarativeFactoryTests|FullyQualifiedName~UiFactoryConformance|FullyQualifiedName~TheAppsOwnSurfaceOnBothSdks|FullyQualifiedName~ReferencedProjectFactories|FullyQualifiedName~ServerValueProjection|FullyQualifiedName~TemplateSource|FullyQualifiedName~DeveloperSurface|FullyQualifiedName~DocsIndex|FullyQualifiedName~LedgerTests'
one fix Web "$F"; said fix Web
one fix Design FullyQualifiedName~WhatTheGeneratorsWroteReachesThePreview; said fix Design
one fix Native.Engine 'FullyQualifiedName~NativeTemplateShellTests|FullyQualifiedName~WhatThePhotonGeneratorWrites|FullyQualifiedName~NativeSdkEvaluationTests'; said fix Native.Engine
T=tests/eQuantic.UI.Web.Tests/bin/Debug/net10.0
for v in any-required own-only properties-only mark-ignored no-sign; do
  python3 -I "$P/surface.py" "$v" || exit 1
  dotnet build src/eQuantic.UI.Generators --no-dependencies -v q -p:RunAnalyzers=false > "$O/gen-$v.txt" 2>&1 || { echo "BUILD FAILED $v"; grep -E ' error ' "$O/gen-$v.txt" | sort -u | head -3; }
  cp src/eQuantic.UI.Generators/bin/Debug/netstandard2.0/eQuantic.UI.Generators.dll "$T/"
  one "$v" Web FullyQualifiedName~AppFactorySurfaceGeneratorTests; said "$v" Web 4; git checkout -q -- src
done
exit 0
