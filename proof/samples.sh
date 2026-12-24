# The web samples written by the commit before the change and by it, in one folder, and compared file by file.
O=$GITHUB_WORKSPACE/out; head=$(git rev-parse HEAD); base=$(git merge-base HEAD origin/main); echo "before $base, after $head"
write() { # <name>
  git clean -qfdx; for s in DefaultUIDashboard SharedLibrary/SharedLibrary.Web; do
    dotnet build "samples/$s" -c Release -v q -p:RunAnalyzers=false > "$O/$1-$(basename $s).txt" 2>&1 || { echo "BUILD FAILED $1 $s"; grep -E "error" "$O/$1-$(basename $s).txt" | sort -u | head; exit 1; }
    mkdir -p "../$1/$(basename $s)"; cp -R "samples/$s/wwwroot/_equantic" "../$1/$(basename $s)/"; cp -R "samples/$s/obj/eQuantic" "../$1/$(basename $s)/obj" 2>/dev/null || true
    r=$(find "samples/$s/obj" -name equantic.eqc.rsp | head -1); sed 's/^/    /' "$r" | head -3
    eqc=$(find src/eQuantic.Build/bin -name eqc.dll | head -1); rm -rf "samples/$s/obj/eQuantic/ts"; { time dotnet "$eqc" "@$r" > "$O/$1-$(basename $s)-eqc.txt" 2>&1; } 2>&1 | paste -sd' ' -
    echo "$1 $s: $(grep -c . "$O/$1-$(basename $s)-eqc.txt") lines said, modules $(ls samples/$s/obj/eQuantic/ts/*.ts | wc -l)"
  done; }
git checkout -q "$base"; write before; git checkout -q "$head"; write after
for s in DefaultUIDashboard SharedLibrary.Web; do
  echo "== $s: $(find ../after/$s/_equantic -type f | wc -l) files served, $(ls ../after/$s/_equantic/strings | tr '\n' ' ')"
  diff -rq "../before/$s" "../after/$s" && echo "the same, file by file"
done
echo "== the packages"; for p in Components Charts Spreadsheets Sheet.Formulas; do dotnet pack "src/eQuantic.UI.$p" -c Release -o ../nupkgs -v q > "$O/pack-$p.txt" 2>&1 || { echo "PACK FAILED $p"; tail -5 "$O/pack-$p.txt"; }
  f=$(ls ../nupkgs/eQuantic.UI.$p.*.nupkg | head -1); echo "$p: $(unzip -Z1 "$f" | grep '^tools/' | sed 's#/[^/]*$##' | sort | uniq -c | tr '\n' ' ') $(stat -c %s "$f") bytes"; unzip -Z1 "$f" | grep '^tools/strings' | tr '\n' ' '; echo; done
