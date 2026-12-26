O=$GITHUB_WORKSPACE/out
built() { # <project…>: builds each, and stops the proof when one does not
  for p in "$@"; do timeout 1500 dotnet build "tests/eQuantic.UI.$p.Tests" -v q -p:RunAnalyzers=false > "$O/build-$p.txt" 2>&1 || { echo "BUILD FAILED: $p"; grep -hoE '[A-Za-z]*\.cs\([0-9,]*\): error .*' "$O/build-$p.txt" | sort -u | head -20; tail -n 5 "$O/build-$p.txt"; exit 1; }; done; echo "built $*"; }
one() { EQ_DEFECT=$1 timeout 1500 dotnet test "tests/eQuantic.UI.$2.Tests" --no-build --filter "$3" > "$O/$2-$1.txt" 2>&1; }
said() { local f=$O/$2-$1.txt; echo "== $1 $2: $(grep -hoE '(Passed|Failed)! .*Total: *[0-9]+' "$f" | tr -s ' ')"; grep -hoE '^  Failed .*' "$f" | sort -u | cut -c1-230 | head -${3:-12}; }
