# A Photon app with a .resx, as the template makes it, built for Android from this checkout's packages: once, again, and
# after a property of the build changed. What the build removes is read from its detailed log.
. "$GITHUB_WORKSPACE/proof/common.sh"
V=0.3.0-proof.1; W=$GITHUB_WORKSPACE; TFM=net10.0-android
dotnet workload install android --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"
mkdir -p "$W/feed" "$W/apps"
for p in Primitives Code Sheet Masking Components Charts Spreadsheets Native.Engine Native.Engine.Reference Native.Engine.Vulkan Native.Framework Native.Components Native.Hosting Native.Generators Sdk.Native Templates Native.Shell.Android; do
  dotnet pack src/eQuantic.UI.$p -c Release -p:Version=$V -o "$W/feed" > "$O/pack-$p.txt" 2>&1 || { echo "FAIL pack $p"; grep -E ' error ' "$O/pack-$p.txt" | sort -u | cut -c1-300 | head -5; exit 1; }
done
cat > "$W/apps/nuget.config" <<XML
<configuration>
  <packageSources><clear /><add key="packed" value="$W/feed" /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
  <packageSourceMapping>
    <packageSource key="packed"><package pattern="eQuantic.UI.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
printf '{ "sdk": { "version": "%s", "rollForward": "latestFeature" } }\n' "$(dotnet --version)" > "$W/apps/global.json"
cd "$W/apps"; dotnet new install "$W/feed/eQuantic.UI.Templates.$V.nupkg" > /dev/null; dotnet new equantic-native -n Gate --shell blank > "$O/new.txt" 2>&1 || tail -5 "$O/new.txt"
sed -i "s|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>$TFM</TargetFramework>|" Gate/Gate.csproj; grep -n TargetFramework Gate/Gate.csproj
say() { grep -hoE '(error [A-Z]+[0-9]+: .*)' "$O/$1.txt" | sort -u | cut -c1-260 | head -4; grep -nE 'Target "(CoreResGen|EqResourceAccessors|EqResourceAccessorsCompiled|_CleanIntermediateIfNeeded|_CleanMonoAndroidIntermediateDir|CoreCompile|_CreatePropertiesCache|_EqPruneStaleGeneratedFiles)"|[Rr]emoving directory|[Dd]eleting (file|directory)|Creating directory .*Resources|Strings\.Designer' "$O/$1.txt" | cut -c1-220 | head -${2:-60}; }
for n in first second; do dotnet build Gate -v:detailed > "$O/$n.txt" 2>&1; echo "== $n build: exit $?"; say $n; find Gate/obj -name '*.Designer.cs' | sed 's|.*/obj/|obj/|'; done
dotnet build Gate -v:detailed -p:AndroidLinkMode=None -p:ApplicationVersion=7 > "$O/changed.txt" 2>&1; echo "== after a property changed: exit $?"; say changed
exit 0
