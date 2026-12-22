# The three real apps with a server that holds the form's answer 1.5 s, under the harness of main and under this one.
sudo apt-get install --yes cloc > /dev/null 2>&1
python3 - <<'PY'
def edit(p,a,b):
    s=open(p,encoding='utf-8-sig').read(); assert s.count(a)==1,(p,a); open(p,'w',encoding='utf-8').write(s.replace(a,b))
A='benchmarks/apps/'
edit(A+'equantic-ui/Pages/FormPage.cs','public Task<Receipt> Submit(FormEntry entry) => Task.FromResult(Receipt.Of(entry));','public async Task<Receipt> Submit(FormEntry entry) { await Task.Delay(1500); return Receipt.Of(entry); }')
edit(A+'blazor-server/Components/Pages/Form.razor','private Task<Receipt> Submit(FormEntry entry) => Task.FromResult(Receipt.Of(entry));','private async Task<Receipt> Submit(FormEntry entry) { await Task.Delay(1500); return Receipt.Of(entry); }')
edit(A+'blazor-webassembly/BenchBoard.BlazorWebAssembly/Program.cs','(BenchBoard.Data.FormEntry entry) => BenchBoard.Data.Receipt.Of(entry)','async (BenchBoard.Data.FormEntry entry) => { await Task.Delay(1500); return BenchBoard.Data.Receipt.Of(entry); }')
PY
A=benchmarks/.artifacts; mkdir -p $A
pub() { timeout 1500 dotnet publish "$2" -c Release -o "$A/$1" -p:UseSharedCompilation=false > "../out/pub-$1.txt" 2>&1 || { echo "PUBLISH FAILED $1"; grep -hE 'error' "../out/pub-$1.txt" | sort -u | head; exit 1; }; echo "published $1"; }
pub equantic-ui benchmarks/apps/equantic-ui/BenchBoard.csproj
pub blazor-server benchmarks/apps/blazor-server/BenchBoard.BlazorServer.csproj
pub blazor-webassembly benchmarks/apps/blazor-webassembly/BenchBoard.BlazorWebAssembly/BenchBoard.BlazorWebAssembly.csproj
pub proxy benchmarks/infra/BenchBoard.Proxy
pub harness benchmarks/harness/BenchBoard.Harness
"$A"/harness/.playwright/node/*/node "$A/harness/.playwright/package/cli.js" install --with-deps chromium > ../out/browser.txt 2>&1
run() { timeout 900 dotnet "$A/$1/BenchBoard.Harness.dll" run --quick --rounds 1 --repo "$PWD" --artifacts "$PWD/$A" --out "$PWD/../out/$1" --commit x > "../out/run-$1.txt" 2>&1; echo "== $1: exit $?"; grep -E 'PARITY|FAILED|REQUEST|Parity holds|do not behave|could not' "../out/run-$1.txt" | cut -c1-330; }
run harness
git fetch -q origin main; git worktree add -q ../main-tree origin/main
timeout 900 dotnet publish ../main-tree/benchmarks/harness/BenchBoard.Harness -c Release -o "$A/harness-main" -p:UseSharedCompilation=false > ../out/pub-harness-main.txt 2>&1 || echo "PUBLISH FAILED main"
run harness-main
