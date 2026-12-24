# An app's id: the tests that read the SDK's files, with the phones' workloads absent, as on a runner, and the resolver off.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Web Compiler Native.Engine
F='FullyQualifiedName~AnAppStatesItsIdOnce|FullyQualifiedName~DeveloperSurface|FullyQualifiedName~EveryProgram|FullyQualifiedName~AnSdkPacks'
one now Web "$F"; said now Web 30
MSBuildEnableWorkloadResolver=false one no-resolver Web 'FullyQualifiedName~AnAppStatesItsIdOnce'; said no-resolver Web 30
one now Compiler 'FullyQualifiedName~Diagnostics'; said now Compiler 30
one now Native.Engine 'FullyQualifiedName~NativeSdkEvaluation|FullyQualifiedName~Bundle'; said now Native.Engine 30
# Without the word that knows an Android app after .NET made it a library.
sed -i "s/ OR '\$(AndroidApplication)' == 'true'//" src/eQuantic.UI.Sdk.Native/Sdk/EqAppId.targets; git diff --stat
one no-android-word Web 'FullyQualifiedName~AnAppStatesItsIdOnce'; said no-android-word Web 30
