# An app's id: the template's app for Android from packages.
. "$GITHUB_WORKSPACE/proof/common.sh"
F=src/eQuantic.UI.Sdk.Native/Sdk/EqAppId.targets; W=$GITHUB_WORKSPACE; V=0.3.0-proof.1
dotnet workload install android --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"
mkdir -p "$W/feed"
for p in Primitives Code Sheet Masking Components Charts Spreadsheets Native.Engine Native.Engine.Reference Native.Engine.Vulkan Native.Framework Native.Components Native.Hosting Native.Generators Sdk.Native Templates Native.Shell.Android; do
  dotnet pack src/eQuantic.UI.$p -c Release -p:Version=$V -o "$W/feed" > "$O/pack-$p.txt" 2>&1 || { echo "FAIL pack $p"; grep -E ' error ' "$O/pack-$p.txt" | sort -u | cut -c1-300 | head -5; exit 1; }
done
for v in fix no-id; do
  [ $v = fix ] || { grep -q '<Import Project="EqAppId.targets" />' src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets || exit 1; sed -i 's|<Import Project="EqAppId.targets" />||' src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets; dotnet pack src/eQuantic.UI.Sdk.Native -c Release -p:Version=$V -o "$W/feed" > "$O/pack-$v.txt" 2>&1 || exit 1; }
  echo "== $v"; start=$SECONDS; scripts/check-android-app.sh "$W/feed" 2>&1 | cut -c1-400; echo "exit ${PIPESTATUS[0]} in $((SECONDS-start)) s"
done
