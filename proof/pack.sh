#!/usr/bin/env bash
# build-packages' own steps on Windows, against two package sets Macs made of the same commit.
set -uo pipefail
O=$GITHUB_WORKSPACE/out; began=$SECONDS
step() { echo "== $1 ($((SECONDS - began)) s)"; }
mkdir -p mac mac-again artifacts/packages nupkgs
{ gh run download 51251489159 -R eQuantic/equantic-ui -n nupkgs -D mac & gh run download 51244556082 -R eQuantic/equantic-ui -n nupkgs -D mac-again & wait; }
echo "the Macs made $(ls mac | wc -l) and $(ls mac-again | wc -l) packages"
step "downloaded"
dotnet workload install ios android --version "$EQ_WORKLOAD_SET" > "$O/workload.txt" 2>&1 || { echo "WORKLOADS FAILED"; tail -3 "$O/workload.txt"; }
step "workloads"
VERSION=$(grep -o '<Version>[^<]*</Version>' Directory.Build.props | sed 's/<Version>//;s/<\/Version>//')
cp mac/eQuantic.UI.Runtime.*.nupkg artifacts/packages/; cp mac/eQuantic.UI.Runtime.*.nupkg nupkgs/
SEPARATE="eQuantic.UI.Sdk eQuantic.UI.Sdk.Native eQuantic.UI.Templates"; PACKED=0
for csproj in src/*/*.csproj; do
  name=$(basename "$(dirname "$csproj")")
  case " $SEPARATE " in *" $name "*) continue;; esac
  case "$name" in eQuantic.UI.Runtime.*) continue;; esac
  packable=$(dotnet msbuild "$csproj" -getProperty:IsPackable -nologo 2>/dev/null | tr -d '[:space:]' | tr '[:upper:]' '[:lower:]')
  [ "$packable" = false ] && continue
  if { dotnet build "$csproj" -c Release -p:Version=$VERSION && dotnet pack "$csproj" -c Release --no-build -p:Version=$VERSION; } > "$O/pack-$name.txt" 2>&1; then PACKED=$((PACKED + 1))
  else echo "NOT PACKED: $name"; grep -hoE '(error|warning) [A-Z]+[0-9]+: .*' "$O/pack-$name.txt" | sort -u | cut -c1-260 | head -4; fi
done
for p in eQuantic.UI.Sdk eQuantic.UI.Sdk.Native eQuantic.UI.Templates; do dotnet pack src/$p/$p.csproj -c Release -p:Version=$VERSION > "$O/pack-$p.txt" 2>&1 || { echo "NOT PACKED: $p"; grep -hoE 'error [A-Z]+[0-9]+: .*' "$O/pack-$p.txt" | sort -u | cut -c1-260 | head -4; }; done
step "packed $PACKED"
find src -name "*.nupkg" -path "*/bin/Release/*" -exec cp {} nupkgs/ \;
package=$(ls src/eQuantic.UI.Server/bin/Release/eQuantic.UI.Server.[0-9]*.nupkg)
unzip -p "$package" tools/runtime/runtime.js | cmp - src/eQuantic.UI.Server/wwwroot/runtime/runtime.js && echo "ok   the Server package ships the runtime it serves"
grep -hE "warning [A-Z]+[0-9]+" "$O"/pack-*.txt | sed 's/.*\(warning [A-Z]*[0-9]*\).*/\1/' | sort | uniq -c
cp "$GITHUB_WORKSPACE/proof/compare.cs" "$GITHUB_WORKSPACE/../compare.cs"
W=$(pwd); cd "$GITHUB_WORKSPACE/.."
dotnet run compare.cs -- "$W/mac" "$W/mac-again" "one Mac" "another Mac" 2>&1 | cut -c1-900
dotnet run compare.cs -- "$W/mac" "$W/nupkgs" "the Mac" "Windows" 2>&1 | cut -c1-900
step "compared"
