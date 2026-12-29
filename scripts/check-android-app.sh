#!/usr/bin/env bash
# A Photon app with a .resx builds for Android from packages (#2762):
#
#   ./scripts/check-android-app.sh <directory of the packed nupkgs>
#
# What the SDK writes for an app (the class of a .resx, the catalog of its SVGs) went to obj/…/generated, which on Android
# is where the Java bindings go: with nothing to bind, .NET for Android deletes every .cs under it before the compile, and
# the app the template makes never built. The samples could not say so, because the one built for Android has no .resx.
#
# So the native template's app is moved to net10.0-android and given an SVG and an icon drawn from it, which has the
# catalog written before .NET for Android's cleaning, and it builds:
#   from clean, again with nothing changed, and after the project and a property changed;
#   then with a Java class of its own to bind, twice, with the compiler's generated files written to disk too, since those
#   go to the same folder by default;
#   then with what an SDK before this one left in that folder, which an app that takes a newer SDK still has;
#   then with the Java class gone, and its binding gone with it;
#   then cleaned, which leaves nothing the SDK wrote;
#   then published in Release, and the bundle a store takes is read: a Debug package hides what that one lacks.
# The app states no id, as the template writes it, so the first build gives it the default and says so, and the third is of
# the project with one stated (#2798).
# The app is the template's with tabs, whose profile composes a component of its own by its factory (#2744), so the file that
# declares the factory is one of those written.
# After each build the files are looked for on disk, where the visual editor reads them, not only in the exit code.
# It needs the android workload and a JDK.
set -euo pipefail

packages="$(cd "${1:?usage: $0 <directory of the packed nupkgs>}" && pwd)"
template="$(find "$packages" -name 'eQuantic.UI.Templates.[0-9]*.nupkg' | head -1)"
[ -n "$template" ] || { echo "::error::no eQuantic.UI.Templates package in $packages"; exit 1; }

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
root="$(cd "$(dirname "$0")/.." && pwd)"
# The SDK this repository builds with, whose workload was installed: a machine may hold a newer one with none.
sdk="$(cd "$root" && dotnet --version)"
# A cache of its own: a package of this version from elsewhere is never the one tested, and this one is left nowhere.
export NUGET_PACKAGES="$work/cache" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

dotnet new install "$template" --debug:custom-hive "$work/hive" > /dev/null
dotnet new equantic-native -n Gate -o "$work/Gate" --shell tabs --debug:custom-hive "$work/hive" > /dev/null
cat > "$work/Gate/nuget.config" <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="packed" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="packed"><package pattern="eQuantic.UI.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
cd "$work/Gate"
grep -rq '^ *SettingRow(' Screens || { echo "::error::no screen of the template's app calls a factory of its own component"; exit 1; }
[ -f Resources/Strings.resx ] || { echo "::error::the native template carries no Resources/Strings.resx, so this proves nothing about one"; exit 1; }

sed 's|<TargetFramework>net10.0</TargetFramework>|<TargetFramework>net10.0-android</TargetFramework>|' Gate.csproj > moved && mv moved Gate.csproj
grep -q 'net10.0-android' Gate.csproj || { echo "::error::the template's TargetFramework was not the one expected"; cat Gate.csproj; exit 1; }
sed "s|^{|{ \"sdk\": { \"version\": \"$sdk\" },|" global.json > pinned && mv pinned global.json

mkdir -p Assets/Brand
cat > Assets/Brand/mark.svg <<'SVG'
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 40"><path d="M0 0h120v40H0z" fill="#3355ff"/></svg>
SVG
cat > Assets/AppIcon.cs <<'CS'
using eQuantic.UI.Primitives;

namespace Gate;

public sealed class AppIcon : IAppIcon
{
    public VisualNode Build(ComponentContext context, AppIconUse use) => Drawing(Vectors.BrandMark, SizeValue.Fill, label: "Gate");
}
CS
cat > Mark.cs <<'CS'
namespace Gate;

/// <summary>Names the catalog's drawing, so a catalog that is not compiled is an error here.</summary>
internal static class Mark
{
    public static object Drawing => Vectors.BrandMark;
}
CS

obj=obj/Debug/net10.0-android
said() { echo "::error::$1"; grep -hoE '(error|warning) [A-Z]+[0-9]+: .*' "$work/$2.log" | sort -u | cut -c1-300 | head -8; exit 1; }
# build <name> <what it is> [arguments]: builds, then looks for what the SDK wrote.
build() {
  local name=$1 what=$2; shift 2
  # The package of the build before this one says nothing of this one. The build that changes nothing keeps it.
  if [ -d bin ] && [ "$name" != second ]; then find bin -name '*.apk' -delete; fi
  dotnet build "$@" > "$work/$name.log" 2>&1 || said "the app did not build for Android $what" "$name"
  # The same file named twice to the compiler: the bindings take every .cs of their folder.
  if grep -q CS2002 "$work/$name.log"; then said "a generated file was compiled twice, $what" "$name"; fi
  local file
  for file in '*Strings.Designer.cs' Vectors.g.cs AppUI.g.cs; do
    [ -n "$(find "$obj" -name "$file" -print | head -1)" ] || said "$file is not on disk after the build $what" "$name"
  done
  [ -n "$(find bin -name '*.apk' -print | head -1)" ] || said "no Android package after the build $what" "$name"
  echo "built $what"
}

# identified <name of the build> <id>: the id the package of that build has, which a store knows the app by.
identified() {
  local id; id="$(sed -n 's/.* package="\([^"]*\)".*/\1/p' "$obj/android/AndroidManifest.xml" | head -1)"
  [ "$id" = "$2" ] || said "the Android package is '$id', where $2 was expected" "$1"
  [ -n "$(find bin -name "$2*.apk" -print | head -1)" ] || said "no Android package named $2" "$1"
  echo "it is $2"
}

build first "from clean"
identified first com.equantic.gate
# A Debug build says nothing of an id nobody chose. One that may reach a store does.
if grep -q EQ4015 "$work/first.log"; then said "a Debug build warned of the default id" first; fi
dotnet msbuild -t:_EqSayDefaultBundleId -p:Configuration=Release > "$work/release.log" 2>&1 || said "the app was not read in Release" release
grep -q "warning EQ4015.*'com.equantic.gate'" "$work/release.log" || said "a Release build under the default id did not say so" release
touch "$work/after-first"
build second "again, with nothing changed"
for file in $(find "$obj" \( -name '*.Designer.cs' -o -name 'Vectors.g.cs' \) -newer "$work/after-first"); do
  said "a build with nothing changed wrote $file again" second
done
# Stated in the project, where an app states it: .NET for Android writes the manifest again when the project's file changed,
# and not for a property of the command line alone.
sed 's|</TargetFramework>|</TargetFramework><EqBundleId>com.acme.gate</EqBundleId>|' Gate.csproj > stated && mv stated Gate.csproj
grep -q com.acme.gate Gate.csproj || said "the template's project did not take an id" second
build changed "after the project stated its id" -p:ApplicationVersion=7
identified changed com.acme.gate

# A package the app's own manifest names is the app's, whatever the project states.
cat > AndroidManifest.xml <<'XML'
<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="com.acme.own"><application /></manifest>
XML
build own "with a manifest of its own that names the package"
identified own com.acme.own
rm AndroidManifest.xml

cat > Greeter.java <<'JAVA'
package tech.equantic.bound;

public class Greeter {
    public static String greet() { return "bound"; }
}
JAVA
cat > Greeting.cs <<'CS'
namespace Gate;

internal static class Greeting
{
    public static string? Say() => Tech.Equantic.Bound.Greeter.Greet();
}
CS
build bound "with a Java class bound"
build again "with a Java class bound, again"
binding() { find "$obj/generated" -name '*Greeter.cs' -print 2>/dev/null | head -1; }
[ -n "$(binding)" ] || said "the binding of Greeter.java is not where .NET for Android keeps it" again

# An SDK before #2762 wrote its files beside the bindings, and .NET for Android empties their folder only when something
# the bindings are made from changed, which taking a newer SDK need not do.
for file in eQuantic.UI.Resources/Gate.Resources.Strings.Designer.cs eQuantic.UI.Vectors/Vectors.g.cs; do
  mkdir -p "$obj/generated/$(dirname "$file")"
  cp "$(find "$obj" -name "$(basename "$file")" -not -path "$obj/generated/*" -print | head -1)" "$obj/generated/$file"
done
build upgraded "with what an older SDK left among the bindings"
[ -z "$(find "$obj/generated" -path '*eQuantic.UI.*' -name '*.cs' -print)" ] || said "what an older SDK left among the bindings is still there" upgraded
[ -n "$(binding)" ] || said "the binding of Greeter.java went with what an older SDK left" upgraded

rm Greeter.java Greeting.cs
build unbound "with the Java class gone"
[ -z "$(binding)" ] || said "the binding of a Java class that is gone is still compiled: $(binding)" unbound

dotnet clean > "$work/clean.log" 2>&1 || said "dotnet clean failed" clean
# What the compiler wrote stays, as it does in every .NET project, and the next compile writes it again.
left="$(find "$obj" \( -name '*.Designer.cs' -o -name Vectors.g.cs \) -print 2>/dev/null || true)"
[ -z "$left" ] || said "dotnet clean left what the SDK wrote: $left" clean
echo "cleaned, with nothing the SDK wrote left"

# What an app ships is its Release bundle, and only that one says whether it reaches the network: .NET for Android adds
# INTERNET to a debuggable package by itself, so an app that declared its connections worked until it shipped (#3342). The
# code compiled ahead of time changes neither the manifest nor the assets, and takes most of the time a publish does.
awk '{ print } /var builder = /{ print "        builder.Entitlements.RequireNetworkClient();" }' Program.cs > declared && mv declared Program.cs
grep -q RequireNetworkClient Program.cs || { echo "::error::the template's Program.cs has no builder to declare the network on"; exit 1; }
echo "read by nobody but the app" > Assets/notes.txt
dotnet publish -c Release -p:AndroidPackageFormats=aab -p:RuntimeIdentifier=android-arm64 -p:RunAOTCompilation=false > "$work/publish.log" 2>&1 \
  || said "the app did not publish for Android" publish
bundle="$(find bin/Release -name '*-Signed.aab' -print | head -1)"
[ -n "$bundle" ] || said "no Android bundle after the publish" publish
permissions="$(unzip -p "$bundle" base/manifest/AndroidManifest.xml | grep -aoE 'android\.permission\.[A-Z_]+' | sort | tr '\n' ' ' || true)"
[ "$permissions" = "android.permission.INTERNET " ] || said "the bundle asks for '$permissions', where the app declared its connections alone" publish
# The icon is Assets/AppIcon.cs, whose source is nobody's to read (#3343). The text beside it says the assets were packed.
assets="$(unzip -Z1 "$bundle" 'base/assets/*' | tr '\n' ' ' || true)"
[ "$assets" = "base/assets/notes.txt " ] || said "the bundle holds the assets '$assets', where notes.txt alone was expected" publish
echo "published, asking for the network and holding no source"
