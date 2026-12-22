# The tests of #2744 against its wrong versions: the ones in C# behind EQ_DEFECT, the ones in MSBuild written into the file.
. "$GITHUB_WORKSPACE/proof/common.sh"
export UseSharedCompilation=false MSBUILDDISABLENODEREUSE=1
WEB='FullyQualifiedName~AppFactorySurfaceGenerator|FullyQualifiedName~ReferencedProjectFactories|FullyQualifiedName~TheAppsOwnSurface'
DESIGN='FullyQualifiedName~WhatTheGenerators'; ENGINE='FullyQualifiedName~WhatThePhotonGenerator|FullyQualifiedName~NativeTemplateShell'
python3 "$GITHUB_WORKSPACE/proof/2744-defects.py" . || exit 1
built Web Design Native.Engine
W() { one $1 Web "$WEB"; said $1 Web; }; G() { one $1 Design "$DESIGN"; said $1 Design; }; E() { one $1 Native.Engine "$ENGINE"; said $1 Native.Engine; }
W none; G none; E none
for v in switch-unread no-namespace name-as-is; do W $v; done
for v in interceptors-kept unsafe-refused warnings-stop; do G $v; done
P=src/eQuantic.UI.Sdk/Sdk/Sdk.props; N=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.props; T=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets
sub() { python3 - "$@" <<'PY'
import re,sys
p,a,b=sys.argv[1:4]; s=open(p,encoding='utf-8').read(); n=re.sub(a,b,s,count=1,flags=re.S); assert n!=s,(p,a); open(p,'w',encoding='utf-8').write(n)
PY
}
sub $P "<ItemGroup Condition=\"'\\$\\(_EqSourceTree\\)' != 'true'\">(\\s*<PackageReference Include=\"eQuantic.UI.Generators\")" "<ItemGroup Condition=\"'\$(EqGenerateFactorySurface)' != 'false' And '\$(_EqSourceTree)' != 'true'\">\\1"; W package-left-out; git checkout -q -- $P
sub $N '<CompilerVisibleProperty Include="EqGenerateFactorySurface" />' ''; W switch-unseen; git checkout -q -- $N
sub $T '<Target Name="_EqFactoryReferences".*?</Target>' ''; W no-references; git checkout -q -- $T
sub $T '<Target Name="_EqPruneStaleGeneratedFiles".*?</Target>' ''; W stale-kept; git checkout -q -- $T
# Without the shared files the native assembly is what main ships.
sub src/eQuantic.UI.Native.Generators/eQuantic.UI.Native.Generators.csproj '<Compile Include="../Shared/AppFactorySurfaceGenerator.cs".*?FormModelGenerator.cs" />' ''
timeout 900 dotnet build tests/eQuantic.UI.Native.Engine.Tests -v q -p:RunAnalyzers=false > "$O/build-main.txt" 2>&1; echo "without the shared files, the build: exit $?"; grep -hoE '[A-Za-z]*\.cs\([0-9,]*\): error .*' "$O/build-main.txt" | sort -u | head -4; E main
