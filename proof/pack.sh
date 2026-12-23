#!/usr/bin/env bash
# build-packages' own steps, on this system, against the package set the Mac made of the same commit.
set -uo pipefail
O=$GITHUB_WORKSPACE/out; began=$SECONDS
step() { echo "== $1 ($((SECONDS - began)) s)"; }
for w in android ios; do dotnet workload install $w --version "$EQ_WORKLOAD_SET" > "$O/workload-$w.txt" 2>&1; echo "workload $w: exit $?: $(grep -v '^$' "$O/workload-$w.txt" | tail -1 | cut -c1-200)"; done
step "workloads"
VERSION=$(grep -o '<Version>[^<]*</Version>' Directory.Build.props | sed 's/<Version>//;s/<\/Version>//')
mkdir -p mac artifacts/packages nupkgs
gh run download 51307549713 -R eQuantic/equantic-ui -n nupkgs -D mac && echo "the Mac made $(ls mac | wc -l) packages"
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
echo "packed $PACKED"
for p in eQuantic.UI.Sdk eQuantic.UI.Sdk.Native eQuantic.UI.Templates; do dotnet pack src/$p/$p.csproj -c Release -p:Version=$VERSION > "$O/pack-$p.txt" 2>&1 || { echo "NOT PACKED: $p"; grep -hoE 'error [A-Z]+[0-9]+: .*' "$O/pack-$p.txt" | sort -u | cut -c1-260 | head -4; }; done
step "packed"
find src -name "*.nupkg" -path "*/bin/Release/*" -exec cp {} nupkgs/ \;
echo "this system made $(ls nupkgs | wc -l) packages"
python3 -I "$GITHUB_WORKSPACE/proof/compare.py" mac nupkgs
step "compared"
check() { local what=$1; shift; if "$@" > "$O/check-$what.txt" 2>&1; then echo "ok   $what"; else echo "FAIL $what"; tail -6 "$O/check-$what.txt" | cut -c1-240; fi; step "$what"; }
check read-only-cache ./scripts/check-read-only-package-cache.sh nupkgs
check readme dotnet run scripts/check-package-readme.cs -- nupkgs
check surface dotnet run scripts/check-package-surface.cs -- nupkgs
check design-engine ./scripts/check-design-engine-package.sh nupkgs
