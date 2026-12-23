#!/usr/bin/env bash
# The branch's `pack` job on Windows, over the commit two Macs packed, compared with what one of them made.
set -uo pipefail
export O=$GITHUB_WORKSPACE/out
git fetch -q --depth=1 origin ci/a-starved-mac-is-asked-for-again
git checkout -q FETCH_HEAD -- src/eQuantic.UI.Templates/eQuantic.UI.Templates.csproj src/eQuantic.Build/eQuantic.Build.csproj src/eQuantic.UI.Native.Build/eQuantic.UI.Native.Build.csproj .github/workflows/ci.yml
git diff --cached --stat
mkdir -p mac .local-packages; gh run download 51251489159 -R eQuantic/equantic-ui -n nupkgs -D mac; cp mac/eQuantic.UI.Runtime.*.nupkg .local-packages/
python -m pip install -q pyyaml; python "$GITHUB_WORKSPACE/proof/steps.py" .github/workflows/ci.yml pack > "$O/pack-job.sh" || exit 1
bash "$O/pack-job.sh" || exit 1
tail -1 "$O"/step-*.txt | cut -c1-300
W=$(pwd); cp "$GITHUB_WORKSPACE/proof/compare.cs" "$GITHUB_WORKSPACE/../compare.cs"; cd "$GITHUB_WORKSPACE/.."
dotnet run compare.cs -- "$W/mac" "$W/nupkgs" "the Mac" "Windows" 2>&1 | cut -c1-500
