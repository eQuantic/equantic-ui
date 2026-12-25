# The benchmark's apps ask for nothing they lack (#2759): the harness's tests, the check written wrong, and a smoke run with the dead link and without it.
O=$GITHUB_WORKSPACE/out; H=benchmarks/harness/BenchBoard.Harness; T=benchmarks/harness/BenchBoard.Harness.Tests
tests() { timeout 900 dotnet test $T --configuration Release -nologo --blame-hang-timeout 10m --blame-hang-dump-type none > "$O/tests-$1.txt" 2>&1; echo "== $1: exit $? $(grep -E 'Passed!|Failed!' "$O/tests-$1.txt" | tail -1)"; grep -E "^\s+Failed |error CS" "$O/tests-$1.txt" | sort -u | head -8; }
tests now
wrong() { cp "$2" /tmp/kept; python3 - "$2" "$3" "$4" <<'PY'
import sys
p,a,b=sys.argv[1:4]; t=open(p,encoding='utf-8-sig').read(); assert t.count(a)==1,(a,t.count(a)); open(p,'w').write(t.replace(a,b))
PY
tests "wrong-$1"; cp /tmp/kept "$2"; }
wrong the-last-framework-only $H/Parity/ParityCheck.cs 'refusals.AddRange(Refusals(framework, logs[framework.Id]));' 'refusals = [.. Refusals(framework, logs[framework.Id])];'
wrong a-page-that-started-only $H/Parity/ParityCheck.cs 'refusals.AddRange(Refusals(framework, logs[framework.Id]));' 'if (!stopped.Contains(framework.Id)) refusals.AddRange(Refusals(framework, logs[framework.Id]));'
wrong two-statuses-only $H/Parity/ParityCheck.cs '.Where(request => request.IsRefused)' '.Where(request => request.Status is 404 or 413 or 403)'
wrong sockets-not-heard $H/Measurement/PageCalls.cs '        "Network.webSocketFrameError",
' ''
wrong passes-all-the-same $H/Results/ParityResult.cs ' && Refusals.Count == 0' ''
wrong not-collected $H/Parity/ParityCheck.cs 'refusals.AddRange(Refusals(framework, logs[framework.Id]));' ''
wrong told-at-each-step $H/Parity/ParityCheck.cs '.DistinctBy(request => (request.Request, request.Status))' ''
wrong given-up-too $H/Parity/ParityCheck.cs '.Where(request => request.IsRefused)' ''
C=$H/Measurement/PageCalls.cs
wrong a-handshake-is-not-waited-for $C '                .. _circuits.Values.Where(circuit => !circuit.IsOpen).Select(circuit => new PendingCall($"GET {circuit.Address}", circuit.Since)),
' ''
wrong a-socket-with-no-status-is-given-up $C '!error.StartsWith("WebSocket is closed before", StringComparison.Ordinal))' 'false)'
wrong one-the-page-closed-is-refused $C '!error.StartsWith("WebSocket is closed before", StringComparison.Ordinal))' 'true)'
wrong an-open-one-that-breaks-is-refused $C 'null, error, IsRefused: false);' 'null, error, IsRefused: true);'
wrong a-dropped-one-is-given-up $C 'IsRefused: reason != "net::ERR_ABORTED"' 'IsRefused: false'
wrong a-given-up-one-is-refused $C 'IsRefused: reason != "net::ERR_ABORTED"' 'IsRefused: true'
wrong a-refused-one-is-still-a-circuit $C '                _circuits.Remove(id);
                return Unopened' '                return Unopened'
git status --short | head -3
sudo apt-get update > /dev/null; sudo apt-get install --yes cloc > /dev/null
smoke() { BENCH_PLAYWRIGHT_DEPS=1 timeout 2400 ./benchmarks/run.sh --quick > "$O/smoke-$1.txt" 2>&1; echo "== smoke $1: exit $?"; grep -E "REFUSED|PARITY|FAILED|REQUEST|Parity holds|benchmark bug|could not be read|What each browser" "$O/smoke-$1.txt" | head -20; tail -3 "$O/smoke-$1.txt"; ls -la benchmarks/.smoke; }
smoke fixed
# A page whose own script is refused never starts: the run says which request, and not that a click timed out.
A=benchmarks/apps/blazor-webassembly/BenchBoard.BlazorWebAssembly/Components/App.razor; echo "the app's page: $A"; sed -i 's/blazor\.web/blazor.gone/' "$A"; git diff --stat
smoke broken-start
exit 0
