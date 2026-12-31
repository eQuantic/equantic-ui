#!/usr/bin/env bash
# The app `dotnet new equantic-native` writes, moved to the iPhone with one word changed, builds under an id (#2798).
#
# It states none, and .NET for iOS stops a build whose bundle has no identifier with an error that sends its developer to an
# Info.plist. The samples could not say so, because the one built for the iPhone states its id.
#
# So the template's app is written against this source tree, as the samples are, its TargetFramework becomes net10.0-ios,
# and the identifier is read from the bundle the build left. It needs a Mac with the ios workload.
#
# The same build says the app has its icon (#3393). It is the first one of the app, so nothing of the icon is there when it
# starts, and obj/equantic is, as a family from Google Fonts leaves it. Apple's tool leaves an icon out with no word.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

cd "$root"
dotnet new install src/eQuantic.UI.Templates/templates/equantic-native --debug:custom-hive "$work/hive" > /dev/null
dotnet new equantic-native -n Gate -o "$work/Gate" --debug:custom-hive "$work/hive" > /dev/null
cd "$work/Gate"
# The template names an SDK of a release. This tree's own is imported by its path, and the .NET SDK is this tree's too.
cp "$root/global.json" global.json
sdk="$root/src/eQuantic.UI.Sdk.Native/Sdk"
sed -e "s|<Project Sdk=\"eQuantic.UI.Sdk.Native\">|<Project><Import Project=\"$sdk/Sdk.props\" />|" \
    -e 's|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>net10.0-ios</TargetFramework>|' \
    -e "s|^</Project>|<Import Project=\"$sdk/Sdk.targets\" /></Project>|" Gate.csproj > moved && mv moved Gate.csproj
if [ "$(grep -c "Import Project=\"$sdk\|>net10.0-ios<" Gate.csproj)" -ne 3 ] || grep -q 'EqBundleId\|ApplicationId' Gate.csproj; then
  echo "::error::the native template's project is not the one expected, so this proves nothing"; cat Gate.csproj; exit 1
fi

mkdir -p Assets obj/equantic/fonts
[ -d obj/eQuantic ] || { echo "::error::this disk tells obj/equantic from obj/eQuantic, so this proves nothing of the icon's folder"; exit 1; }
cp "$root/samples/WalletMobile/Assets/AppIcon.png" Assets/AppIcon.png

if ! dotnet build > "$work/build.log" 2>&1; then
  echo "::error::the native template's app does not build for the iPhone"
  grep -hoE '(error|warning) [A-Z]*[0-9]*: .*' "$work/build.log" | sort -u | cut -c1-300 | head -8
  exit 1
fi
app="$(find bin -name '*.app' -print | head -1)"
[ -n "$app" ] || { echo "::error::the build for the iPhone passed and left no .app under bin"; exit 1; }
id="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$app/Info.plist")"
[ "$id" = com.equantic.gate ] || { echo "::error::the app states no id and its bundle says '$id', where com.equantic.gate was expected"; exit 1; }
[ -f "$app/Assets.car" ] || { echo "::error::the app states an icon and its bundle has no Assets.car"; exit 1; }
icon="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIcons:CFBundlePrimaryIcon:CFBundleIconName' "$app/Info.plist" 2>/dev/null || true)"
[ "$icon" = AppIcon ] || { echo "::error::the app states an icon and its bundle names '$icon', where AppIcon was expected"; exit 1; }
# A Debug build says nothing of an id nobody chose. One that may reach a store does.
if grep -q EQ4015 "$work/build.log"; then echo "::error::a Debug build warned of the default id"; exit 1; fi
dotnet msbuild -t:_EqSayDefaultBundleId -p:Configuration=Release > "$work/release.log" 2>&1 || { cat "$work/release.log"; exit 1; }
grep -q "warning EQ4015.*'$id'" "$work/release.log" || { echo "::error::a Release build under the default id did not say so"; exit 1; }
echo "The native template's app builds for the iPhone as $id, with its icon, and a Release build says the SDK chose the id."
