# The benchmark's apps ask for nothing they lack (#2759): the harness's tests, the check written wrong, and a smoke run with the dead link and without it.
O=$GITHUB_WORKSPACE/out; H=benchmarks/harness/BenchBoard.Harness; T=benchmarks/harness/BenchBoard.Harness.Tests
tests() { timeout 900 dotnet test $T --configuration Release -nologo --blame-hang-timeout 10m --blame-hang-dump-type none > "$O/tests-$1.txt" 2>&1; echo "== $1: exit $? $(grep -E 'Passed!|Failed!' "$O/tests-$1.txt" | tail -1)"; grep -E "^\s+Failed |error CS" "$O/tests-$1.txt" | sort -u | head -8; }
tests now
wrong() { cp "$2" /tmp/kept; python3 - "$2" "$3" "$4" <<'PY'
import sys
p,a,b=sys.argv[1:4]; t=open(p,encoding='utf-8-sig').read(); assert t.count(a)==1,(a,t.count(a)); open(p,'w').write(t.replace(a,b))
PY
tests "wrong-$1"; cp /tmp/kept "$2"; }
wrong passes-all-the-same $H/Results/ParityResult.cs ' && Refusals.Count == 0' ''
wrong not-collected $H/Parity/ParityCheck.cs 'refusals.AddRange(Refusals(framework, logs[framework.Id]));' ''
wrong told-at-each-step $H/Parity/ParityCheck.cs '.DistinctBy(request => (request.Request, request.Status))' ''
wrong given-up-too $H/Parity/ParityCheck.cs '.Where(request => request.Status is not null)' ''
git status --short | head -3
sudo apt-get update > /dev/null; sudo apt-get install --yes cloc > /dev/null
smoke() { BENCH_PLAYWRIGHT_DEPS=1 timeout 2400 ./benchmarks/run.sh --quick > "$O/smoke-$1.txt" 2>&1; echo "== smoke $1: exit $?"; grep -E "REFUSED|PARITY|FAILED|REQUEST|Parity holds|benchmark bug|could not be read|What each browser" "$O/smoke-$1.txt" | head -20; tail -3 "$O/smoke-$1.txt"; mkdir -p "$O/$1"; find benchmarks/.smoke -name parity.json -exec cp {} "$O/$1/" \; ; rm -rf benchmarks/.smoke; }
git show origin/main:benchmarks/apps/blazor-webassembly/BenchBoard.BlazorWebAssembly/Components/App.razor > benchmarks/apps/blazor-webassembly/BenchBoard.BlazorWebAssembly/Components/App.razor
smoke with-the-dead-link; git checkout -q -- benchmarks; smoke fixed
exit 0
