. "$GITHUB_WORKSPACE/proof/common.sh"
P=benchmarks/harness/BenchBoard.Harness.Tests
T() { EQ_DEFECT=$1 timeout 900 dotnet test $P -c Release --no-build ${2:+--filter "$2"} --blame-hang-timeout 5m --blame-hang-dump-type none > "$O/bench-$1.txt" 2>&1; echo "== $1: $(grep -hoE '(Passed|Failed)! .*Total: *[0-9]+' "$O/bench-$1.txt" | tr -s ' ')"; grep -hoE '^  Failed .*' "$O/bench-$1.txt" | sort -u | cut -c1-200 | head -8; }
B() { timeout 900 dotnet build $P -c Release -v q > "$O/build.txt" 2>&1 || { echo "BUILD FAILED"; grep -hoE '[A-Za-z]*\.cs(proj)?\([0-9,]*\): error .*|error .*' "$O/build.txt" | sort -u | head -20; exit 1; }; echo built; }
B
# The job as CI runs it, with nothing installed ahead of it.
time timeout 1200 dotnet test $P --configuration Release --blame-hang-timeout 15m --blame-hang-dump-type none > "$O/ci.txt" 2>&1; echo "exit $?"; grep -hE '(Passed|Failed)! ' "$O/ci.txt"; grep -A12 -E '^  Failed ' "$O/ci.txt" | cut -c1-300 | head -60
python3 "$GITHUB_WORKSPACE/proof/2732-defects.py" . || exit 1
B
for v in none main limit-alone http-alone headers-end all-awaited since-the-last unsaid route-unseen any-answer a-render-answers as-difference step-unsaid circuit-thrown waiting-unsaid; do T $v 'FullyQualifiedName~AStepIsRead|FullyQualifiedName~PageCalls|FullyQualifiedName~ParityComparison'; done
