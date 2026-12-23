# scripts/check-android-app.sh over this checkout's packages, one variant of the native SDK at a time.
. "$GITHUB_WORKSPACE/proof/common.sh"
V=0.3.0-proof.1; W=$GITHUB_WORKSPACE; T=src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets
dotnet workload install android --version 10.0.404 > "$O/workload.txt" 2>&1; echo "workload: exit $?"
mkdir -p "$W/feed"
for p in Primitives Code Sheet Masking Components Charts Spreadsheets Native.Engine Native.Engine.Reference Native.Engine.Vulkan Native.Framework Native.Components Native.Hosting Native.Generators Sdk.Native Templates Native.Shell.Android; do
  dotnet pack src/eQuantic.UI.$p -c Release -p:Version=$V -o "$W/feed" > "$O/pack-$p.txt" 2>&1 || { echo "FAIL pack $p"; grep -E ' error ' "$O/pack-$p.txt" | sort -u | cut -c1-300 | head -5; exit 1; }
done
cp "$T" "$O/fixed.targets"
for variant in "$@"; do
  cp "$O/fixed.targets" "$T"; python3 -I "$W/proof/variant.py" "$T" "$variant" || exit 1
  echo "== $variant: $(git diff --stat -- src | tail -1)"
  rm -rf "$W/feed-$variant"; cp -r "$W/feed" "$W/feed-$variant"
  dotnet pack src/eQuantic.UI.Sdk.Native -c Release -p:Version=$V -o "$W/feed-$variant" > "$O/pack-$variant.txt" 2>&1 || { echo "FAIL pack"; tail -5 "$O/pack-$variant.txt"; exit 1; }
  start=$SECONDS; scripts/check-android-app.sh "$W/feed-$variant" 2>&1 | cut -c1-400; echo "exit ${PIPESTATUS[0]} in $((SECONDS-start)) s"
done
exit 0
