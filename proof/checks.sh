#!/usr/bin/env bash
# build-packages' four checks on Linux, over the packages Windows made.
set -uo pipefail
O=$GITHUB_WORKSPACE/out; began=$SECONDS
echo "Windows made $(ls nupkgs | wc -l) packages"
check() { local what=$1; shift; if "$@" > "$O/check-$what.txt" 2>&1; then echo "ok   $what: $(tail -1 "$O/check-$what.txt" | cut -c1-200)"; else echo "FAIL $what"; tail -12 "$O/check-$what.txt" | cut -c1-240; fi; echo "== $what ($((SECONDS - began)) s)"; }
check read-only-cache ./scripts/check-read-only-package-cache.sh nupkgs
check readme dotnet run scripts/check-package-readme.cs -- nupkgs
check surface dotnet run scripts/check-package-surface.cs -- nupkgs
check design-engine ./scripts/check-design-engine-package.sh nupkgs
