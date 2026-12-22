# The three apps, the proxy and the harness's browser, published once.
A=$PWD/benchmarks/.artifacts; O=$PWD/../out; mkdir -p "$A"
pub() { timeout 1500 dotnet publish "$2" -c Release -o "$A/$1" -p:UseSharedCompilation=false > "$O/pub-$1.txt" 2>&1 || { echo "PUBLISH FAILED $1"; grep -hE 'error' "$O/pub-$1.txt" | sort -u | head; exit 1; }; echo "published $1"; }
pub equantic-ui benchmarks/apps/equantic-ui/BenchBoard.csproj
pub blazor-server benchmarks/apps/blazor-server/BenchBoard.BlazorServer.csproj
pub blazor-webassembly benchmarks/apps/blazor-webassembly/BenchBoard.BlazorWebAssembly/BenchBoard.BlazorWebAssembly.csproj
pub proxy benchmarks/infra/BenchBoard.Proxy
pub stall ../proof/stall/Stall.csproj
"$A"/stall/.playwright/node/*/node "$A/stall/.playwright/package/cli.js" install --with-deps chromium > "$O/browser.txt" 2>&1
dotnet build-server shutdown > /dev/null 2>&1
