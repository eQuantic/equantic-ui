# A Photon app on a device head, built from the source tree and from packages, and the visual editor's preview of it.
. "$GITHUB_WORKSPACE/proof/common.sh"
D=$1; V=0.3.0-proof.1; W=$GITHUB_WORKSPACE; F=0
check() { local what=$1; shift; if "$@"; then echo "ok   $what"; else echo "FAIL $what"; F=1; fi; }
surface() { find "$1" -path '*generated*' -name AppUI.g.cs | head -1; }
if [ $D = android ]; then
  TFM=net10.0-android; SHELLPKG=eQuantic.UI.Native.Shell.Android; SAMPLE=samples/WalletMobile
  dotnet workload install android --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"
  sed -i "s|<TargetFrameworks>.*</TargetFrameworks>|<TargetFrameworks>$TFM</TargetFrameworks>|" $SAMPLE/WalletMobile.csproj
else
  TFM=net10.0; SHELLPKG=eQuantic.UI.Native.Shell.Windows; SAMPLE=samples/PhotonDesktop
fi

echo "== from the source tree: $SAMPLE"
dotnet build $SAMPLE -f $TFM -v m > "$O/sample.txt" 2>&1; code=$?
check "$SAMPLE builds (exit $code)" [ $code = 0 ]; grep -E ' error ' "$O/sample.txt" | sort -u | cut -c1-400 | head -10
S=$(surface $SAMPLE/obj); check "its surface is on disk: $S" test -n "$S"; [ -n "$S" ] && { cp "$S" "$O/sample-AppUI.g.cs"; grep -E 'public static|global using|^namespace' "$S" | cut -c1-200; }
find $SAMPLE/obj -path '*generated*' -name '*.cs' | sed 's/.*generated.//' | sort
grep -E ' warning ' "$O/sample.txt" | grep -oE 'warning [A-Z]+[0-9]+' | sort | uniq -c
if [ $D = windows ]; then
  dotnet run scripts/check-aot-image.cs -- "$(find $SAMPLE/bin -name PhotonDesktop.exe | head -1)" --frames 60; check "the sample opens, draws 60 frames and exits" [ $? = 0 ]
fi

echo "== packages"
mkdir -p "$W/feed" "$W/apps"
for p in Primitives Code Sheet Masking Components Charts Spreadsheets Native.Engine Native.Engine.Reference Native.Engine.Vulkan Native.Framework Native.Components Native.Hosting Native.Generators Sdk.Native Templates; do
  dotnet pack src/eQuantic.UI.$p -c Release -p:Version=$V -o "$W/feed" > "$O/pack-$p.txt" 2>&1 || { echo "FAIL pack $p"; grep -E ' error ' "$O/pack-$p.txt" | sort -u | cut -c1-300 | head -5; exit 1; }
done
dotnet pack src/$SHELLPKG -c Release -p:Version=$V -o "$W/feed" > "$O/pack-shell.txt" 2>&1 || { echo "FAIL pack the shell"; grep -E ' error ' "$O/pack-shell.txt" | sort -u | head; exit 1; }
ls "$W/feed" | wc -l
cat > "$W/apps/nuget.config" <<XML
<configuration>
  <packageSources><clear /><add key="packed" value="$W/feed" /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
  <packageSourceMapping>
    <packageSource key="packed"><package pattern="eQuantic.UI.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
dotnet build "$W/proof/preview" -v q > "$O/preview-build.txt" 2>&1 || { echo "FAIL the preview's host"; grep -E ' error ' "$O/preview-build.txt" | sort -u | head -5; F=1; }
H=$(find "$W/proof/preview/bin" -name preview.dll | head -1)
cd "$W/apps"
# The machine's newest .NET is 11, whose workloads are not installed: the apps build with the repository's.
printf '{ "sdk": { "version": "%s", "rollForward": "latestFeature" } }\n' "$(cd "$W/repo"; dotnet --version)" > global.json; dotnet --version
dotnet new install "$W/feed/eQuantic.UI.Templates.$V.nupkg" | tail -3
mkdir -p Brand; cat > Brand/Brand.csproj <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
  <ItemGroup><PackageReference Include="eQuantic.UI.Components" Version="$V" /></ItemGroup>
</Project>
XML
cat > Brand/Seal.cs <<'CS'
using eQuantic.UI.Primitives;
namespace Brand.Marks;
public sealed class Seal(float size = 24) : StatelessComponent
{
    public float Size { get; } = size;
    public override VisualNode Build(ComponentContext context) => new Text("seal " + Size);
}
CS
for shape in blank tabs drawer list-detail; do
  name=Gate$(echo $shape | tr -d -); echo "== from packages: --shell $shape"
  dotnet new equantic-native -n $name --shell $shape > "$O/new-$shape.txt" 2>&1 || { echo "FAIL dotnet new"; tail -5 "$O/new-$shape.txt"; F=1; continue; }
  [ $D = android ] && sed -i "s|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>$TFM</TargetFramework>|" $name/$name.csproj
  if [ $shape = tabs ]; then
    sed -i 's|^</Project>|  <ItemGroup><ProjectReference Include="../Brand/Brand.csproj" /></ItemGroup>\n</Project>|' $name/$name.csproj
    cat > $name/Screens/ContactScreen.cs <<CS
using System.ComponentModel.DataAnnotations;
using eQuantic.UI.Primitives;

namespace $name.Screens;

[FormModel]
public sealed class Contact
{
    [Required] public string Name { get; set; } = "";
}

public sealed class ContactScreen : StatelessComponent
{
    private readonly FormController _form = ContactForm.Create();

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [Seal(32), SettingRow(_form.Fields[0].Name, true, () => { })]);
}
CS
  fi
  dotnet build $name > "$O/$name.txt" 2>&1; code=$?; check "$name builds (exit $code)" [ $code = 0 ]; grep -E ' error ' "$O/$name.txt" | sort -u | cut -c1-400 | head -8
  S=$(surface $name/obj); [ -n "$S" ] && { cp "$S" "$O/$name-AppUI.g.cs"; grep -E 'public static|^namespace' "$S" | cut -c1-180; }
  page=$name/AppShell.cs; for f in $name/Screens/ContactScreen.cs $name/Screens/ProfileScreen.cs; do [ -f $f ] && { page=$f; break; }; done; refs=$(find $name/obj -name equantic.refs.txt | head -1)
  dotnet "$H" "$PWD/$name" "$PWD/$refs" "$PWD/$(dirname "$refs")/generated" "$PWD/$page" "$O/$name.png"; check "the editor draws $page" [ $? = 0 ]
done

echo "== a component taken out leaves no factory behind"
cat > Gateblank/Extra.cs <<'CS'
using eQuantic.UI.Primitives;
namespace Gateblank;
public sealed class Extra : StatelessComponent { public override VisualNode Build(ComponentContext context) => new Text("x"); }
CS
dotnet build Gateblank > /dev/null 2>&1; S=$(surface Gateblank/obj); check "with it, the surface has Extra" grep -q 'Extra Extra(' "$S"
rm Gateblank/Extra.cs; sleep 3; dotnet build Gateblank > "$O/pruned.txt" 2>&1; S=$(surface Gateblank/obj)
if [ -n "$S" ]; then check "without it, the surface has none" bash -c "! grep -q 'Extra Extra(' '$S'"; else check "without it, no surface is left" true; fi
grep "removed" "$O/pruned.txt"

echo "== switched off"
dotnet build Gatetabs -t:Rebuild -p:EqGenerateFactorySurface=false > "$O/off.txt" 2>&1; echo "a screen that calls a factory: exit $? (it must fail, naming the factory)"; grep -oE 'error CS[0-9]+: .*' "$O/off.txt" | sort -u | cut -c1-200 | head -4

echo "== the editor as main has it, over the same app"
cd "$W/repo"; git checkout -q origin/main -- src/eQuantic.UI.Design/DesignSession.cs
dotnet build "$W/proof/preview" -v q > "$O/preview-main.txt" 2>&1; cd "$W/apps"
refs=$(find Gatelistdetail/obj -name equantic.refs.txt | head -1); page=Gatelistdetail/AppShell.cs
dotnet "$H" "$PWD/Gatelistdetail" "$PWD/$refs" "$PWD/$(dirname "$refs")/generated" "$PWD/$page" "$O/main.png"; echo "exit $?"
echo "== and over the files main's own build leaves, which are the app's alone"
dotnet "$H" "$PWD/Gatelistdetail" "$PWD/$refs" "$PWD/no-folder" "$PWD/$page" "$O/main-alone.png"; echo "exit $?"
exit $F
